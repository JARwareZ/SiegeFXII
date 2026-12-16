using SiegeFX.Core.Tank;

namespace SiegeFX.Runtime.Render;

/// <summary>Opened audio tanks (DS1 <c>Sound.dsres</c>, or DS2
/// <c>Sound1.ds2res</c> + <c>Sound2.ds2res</c>). Indexes every tank once and
/// resolves a clip by exact tank path first, then by basename: DS2 puts wavs
/// under /sound/gui, /sound/monster/... instead of DS1's /sound/effects, so
/// callers that only know the basename still find them.</summary>
internal sealed class SoundTankSet : IDisposable
{
    readonly List<TankFile> _files = new();
    readonly List<TankReader> _readers = new();
    readonly Dictionary<string, (TankReader Reader, string Path)> _byBasename =
        new(StringComparer.OrdinalIgnoreCase);
    // Extension-agnostic index: DS1 cue names and DS2 music can differ only by
    // extension (.wav request vs .mp3 file).
    readonly Dictionary<string, (TankReader Reader, string Path)> _byStem =
        new(StringComparer.OrdinalIgnoreCase);

    // DS1 cue basenames whose DS2 counterpart was renamed. Keys are the
    // requested DS1 basename, values the DS2 tank path.
    static readonly Dictionary<string, string> Ds2Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["s_e_door_standard_open.wav"] = "/sound/environmental/object/s_en_obj_standarddoor_open.wav",
        ["s_e_frontend_tiny_button.wav"] = "/sound/gui/s_ui_2d_frontend_tiny_button.wav",
        ["s_e_gui_inventory_full.wav"] = "/sound/gui/s_ui_2d_inventory_full.wav",
        ["s_e_gui_inventory_not_equippable.wav"] = "/sound/gui/s_ui_2d_inventory_not_equippable.wav",
        ["s_e_gui_inventory_sheet.wav"] = "/sound/gui/s_ui_2d_inventory_sheet.wav",
        ["s_e_gui_order_attack.wav"] = "/sound/gui/s_ui_2d_order_attack.wav",
        ["s_e_gui_order_cant_move.wav"] = "/sound/gui/s_ui_2d_order_cant_move.wav",
        ["s_e_gui_order_cast.wav"] = "/sound/gui/s_ui_2d_order_cast.wav",
        ["s_e_gui_order_move.wav"] = "/sound/gui/s_ui_2d_order_move.wav",
        ["s_e_gui_out_of_mana.wav"] = "/sound/gui/s_ui_2d_order_mana_outof.wav",
        ["s_e_gui_pick_up.wav"] = "/sound/gui/s_ui_2d_order_pickup.wav",
        ["s_e_gui_prompt.wav"] = "/sound/gui/s_ui_2d_frontend_small_button.wav",
        ["s_e_gui_put_down_scroll.wav"] = "/sound/gui/s_ui_2d_scroll_putdown.wav",
        ["s_e_gui_spell_book.wav"] = "/sound/gui/s_ui_2d_spellbook.wav",
        ["s_e_level_up_melee.wav"] = "/sound/gui/s_ui_ig_skill_levelup.wav",
        ["s_e_level_up_quest.wav"] = "/sound/gui/s_ui_3d_quest_levelup.wav",
        ["s_e_miss_melee.wav"] = "/sound/environmental/object/s_en_obj_camwhoosh3_wind.wav",
        ["s_e_spell_zap_cast.wav"] = "/sound/spells/s_sp_cm_lightningblast_fire.wav",
        ["s_e_spell_healing_wind_cast.wav"] = "/sound/spells/s_sp_nh_healing_cascade_cast.wav",
        ["s_e_swing_01.wav"] = "/sound/material/s_ma_swing_sm_wpn.wav",
        ["s_e_swing_02.wav"] = "/sound/material/s_ma_swing_lg_wpn.wav",
        ["s_e_swing_03.wav"] = "/sound/material/s_ma_swing_st.wav",
        ["s_e_swing_04.wav"] = "/sound/material/s_ma_swing_bow.wav",
        ["s_en_amb_wind_lpb.wav"] = "/sound/environmental/ambient/s_en_amb_wind_lp.wav",
        ["s_mu_darkforest_03.wav"] = "/sound/music/s_mu_forest_03.mp3",
        ["s_mu_lavacaverns_01.wav"] = "/sound/music/s_mu_lavacaverns_02.mp3",
    };

    public IReadOnlyList<TankReader> Readers => _readers;
    public string Label { get; }
    public int TankCount => _readers.Count;

    SoundTankSet(string label) { Label = label; }

    public static SoundTankSet? Open(string label, IEnumerable<string> paths)
    {
        var set = new SoundTankSet(label);
        foreach (var path in paths)
        {
            if (!File.Exists(path)) continue;
            var tank = TankFile.Open(path);
            set._files.Add(tank);
            var reader = new TankReader(tank);
            set._readers.Add(reader);
            foreach (var file in reader.ListFiles())
            {
                var slash = file.LastIndexOf('/');
                var basename = slash < 0 ? file : file[(slash + 1)..];
                set._byBasename[basename] = (reader, file);
                var stem = Path.GetFileNameWithoutExtension(basename);
                set._byStem.TryAdd(stem, (reader, file));
            }
        }
        if (set._readers.Count == 0)
        {
            set.Dispose();
            return null;
        }
        return set;
    }

    bool TryResolve(string requestedPath, out TankReader reader, out string actualPath)
    {
        foreach (var r in _readers)
        {
            if (r.TryGetFile(requestedPath, out _))
            {
                reader = r;
                actualPath = requestedPath;
                return true;
            }
        }
        var name = requestedPath[(requestedPath.LastIndexOf('/') + 1)..];
        if (TryBasename(name, out reader, out actualPath)) return true;
        if (Ds2Aliases.TryGetValue(name, out var alias))
        {
            var aliasName = alias[(alias.LastIndexOf('/') + 1)..];
            if (TryBasename(aliasName, out reader, out actualPath)) return true;
        }
        var stem = Path.GetFileNameWithoutExtension(name);
        if (_byStem.TryGetValue(stem, out var stemHit))
        {
            reader = stemHit.Reader;
            actualPath = stemHit.Path;
            return true;
        }
        reader = null!;
        actualPath = "";
        return false;
    }


    bool TryBasename(string name, out TankReader reader, out string actualPath)
    {
        if (_byBasename.TryGetValue(name, out var hit))
        {
            reader = hit.Reader;
            actualPath = hit.Path;
            return true;
        }
        reader = null!;
        actualPath = "";
        return false;
    }

    public bool TryGetFile(string requestedPath, out string actualPath) =>
        TryResolve(requestedPath, out _, out actualPath);

    public bool TryExtract(string requestedPath, out string actualPath, out byte[] bytes)
    {
        if (!TryResolve(requestedPath, out var reader, out actualPath))
        {
            bytes = Array.Empty<byte>();
            return false;
        }
        bytes = reader.ExtractToMemory(actualPath);
        return true;
    }

    public void Dispose()
    {
        foreach (var file in _files) file.Dispose();
        _files.Clear();
        _readers.Clear();
        _byBasename.Clear();
    }
}
