using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2FrontendScreen
{
    MainMenu, About, SinglePlayer, CreateParty, Difficulty, Options, Multiplayer
}

internal enum Ds2FrontendModal { None, SelectName, Notice }
internal enum Ds2FrontendAction { None, LaunchRegion }

/// <summary>
/// Data-driven controller for the DS2 frontend flow: About, Choose Hero,
/// Create Party, Difficulty, Options and Multiplayer provider screens. Holds
/// the parsed GAS documents and routes hits/text/disabled state for rendering;
/// the menu scene supplies only input and GL drawing.
/// </summary>
internal sealed partial class Ds2FrontendFlow
{
    public const string AboutPath = "/ui/interfaces/frontend/about_dialog/about_dialog.gas";
    public const string SinglePlayerPath = "/ui/interfaces/frontend/single_player/single_player.gas";
    public const string CreatePartyPath = "/ui/interfaces/frontend/create_party/create_party.gas";
    public const string DifficultyPath = "/ui/interfaces/frontend/difficulty_menu/difficulty_menu.gas";
    public const string MultiplayerProviderPath =
        "/ui/interfaces/frontend/multiplayer_provider/multiplayer_provider.gas";
    public const string SelectNamePath = "/ui/interfaces/frontend/select_name_dialog/select_name_dialog.gas";
    public const string FrontendDialogPath = "/ui/interfaces/frontend/frontend_dialog/frontend_dialog.gas";
    public const string RaceDescriptionsPath = "/world/global/ui/race_descriptions.gas";

    readonly Ds2PanelDocument _about, _singlePlayer, _createParty, _difficulty;
    readonly Ds2PanelDocument _multiplayer, _selectName, _frontendDialog;
    readonly IReadOnlyList<Ds2FrontendRace> _races;
    Ds2FrontendModal _modal = Ds2FrontendModal.None;
    int _raceIndex = 0;
    bool _female = false;
    string _heroName = "";
    const int MaxHeroNameLength = 24;

    public bool HasSavedHeroes { get; }
    public Ds2FrontendScreen Screen { get; private set; } = Ds2FrontendScreen.MainMenu;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public Ds2FrontendAction PendingAction { get; private set; }
    public GameDifficulty SelectedDifficulty { get; private set; } = GameDifficulty.Normal;
    public IReadOnlyList<Ds2FrontendRace> Races => _races;
    public Ds2FrontendRace? SelectedRace =>
        _races.Count == 0 ? null : _races[((_raceIndex % _races.Count) + _races.Count) % _races.Count];
    public string SelectedHeroTemplate => SelectedRace?.TemplateFor(_female) ?? "hero_human_male";
    public string HeroName => _heroName;
    public bool Female => _female;
    public int RaceIndex => _raceIndex;
    public string? ModalText => _modal == Ds2FrontendModal.Notice ? "Multiplayer is not available in this build." : null;

    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _about; yield return _singlePlayer; yield return _createParty;
            yield return _difficulty; yield return _multiplayer; yield return _selectName;
            yield return _frontendDialog;
        }
    }

    public Ds2FrontendFlow(Ds2PanelLibrary library, Func<string, byte[]?>? pathLoader,
        bool hasSavedHeroes = false)
    {
        HasSavedHeroes = hasSavedHeroes;
        byte[]? Bytes(string path) => pathLoader?.Invoke(path);
        static Ds2PanelDocument Parse(Ds2PanelLibrary lib, byte[]? bytes, string path)
        {
            if (bytes is not { Length: > 0 }) return new Ds2PanelDocument { Name = path };
            try { return lib.LoadText(GasDocument.DecodeText(bytes), path); }
            catch { return new Ds2PanelDocument { Name = path }; }
        }
        _about = Parse(library, Bytes(AboutPath), AboutPath);
        _singlePlayer = Parse(library, Bytes(SinglePlayerPath), SinglePlayerPath);
        _createParty = Parse(library, Bytes(CreatePartyPath), CreatePartyPath);
        _difficulty = Parse(library, Bytes(DifficultyPath), DifficultyPath);
        _multiplayer = Parse(library, Bytes(MultiplayerProviderPath), MultiplayerProviderPath);
        _selectName = Parse(library, Bytes(SelectNamePath), SelectNamePath);
        _frontendDialog = Parse(library, Bytes(FrontendDialogPath), FrontendDialogPath);
        var raceBytes = Bytes(RaceDescriptionsPath);
        var raceText = raceBytes is { Length: > 0 } ? GasDocument.DecodeText(raceBytes) : null;
        _races = Ds2FrontendRace.ParseRaceDescriptions(raceText);
        Console.WriteLine($"[ds2-frontend] parsed: about={_about.Widgets.Count} " +
            $"single_player={_singlePlayer.Widgets.Count} create_party={_createParty.Widgets.Count} " +
            $"difficulty={_difficulty.Widgets.Count} multiplayer={_multiplayer.Widgets.Count} " +
            $"races={_races.Count}");
    }
}
