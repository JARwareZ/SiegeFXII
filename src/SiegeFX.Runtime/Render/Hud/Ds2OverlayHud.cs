using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// DS2 always-on feedback layer driven by the shipped interface GAS files:
/// rollover_help.gas (hover cards/help), generic_text.gas and
/// world_location_message.gas (notifications/save toast), member_labels.gas
/// (overhead names), chapter_message.gas (chapter cards) and
/// radar_overlay.gas (map chrome). All chrome, fonts and UVs are DS2-authored.
/// </summary>
internal sealed partial class Ds2OverlayHud
{
    internal const string BodyFont = "b_gui_fnt_12p_ringbearer-gold";
    internal const string RolloverFont = "b_gui_fnt_16p_ringbearer-gold";
    internal const string MessageFont = "b_gui_fnt_22p_ringbearer-gold";
    internal const string ChapterFont = "b_gui_fnt_32p_ringbearer-gold";
    internal const string ActFont = "b_gui_fnt_42p_ringbearer-gold";
    internal const string TitleFont = "b_gui_fnt_22p_ringbearer-gold";
    internal const string RolloverPlate = "ui_c_dialog_4pxtrimlight";

    readonly Ds2PanelRenderer _r;
    readonly Ds2PanelDocument _rollover, _generic, _worldLocation, _chapter;
    readonly Ds2PanelDocument _boss, _memberLabels, _radarOverlay, _enemyStatus, _quickSave;

    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _rollover;
            yield return _generic;
            yield return _worldLocation;
            yield return _chapter;
            yield return _boss;
            yield return _memberLabels;
            yield return _radarOverlay;
            yield return _enemyStatus;
            yield return _quickSave;
        }
    }

    public int RolloverWidgetCount => _rollover.Widgets.Count;
    public int ChapterWidgetCount => _chapter.Widgets.Count;
    public int RadarWidgetCount => _radarOverlay.Widgets.Count;
    public int MemberLabelWidgetCount => _memberLabels.Widgets.Count;
    public int EnemyStatusWidgetCount => _enemyStatus.Widgets.Count;
    public string MemberLabelFontType =>
        _memberLabels.Find("member_1")?.FontType ?? BodyFont;
    public string MessageFontType =>
        _generic.Find("textbox_default")?.FontType ?? MessageFont;
    public string EnemyNameFontType =>
        _enemyStatus.Find("text_enemy_data")?.FontType ?? BodyFont;
    public bool HasRolloverPlate => _r.Library.Grid(RolloverPlate) is not null;

    public Ds2OverlayHud(Ds2PanelRenderer renderer)
    {
        _r = renderer;
        _rollover = Load("/ui/interfaces/backend/rollover_help/rollover_help.gas", 640, 480);
        _generic = Load("/ui/interfaces/backend/generic_text/generic_text.gas");
        _worldLocation = Load("/ui/interfaces/backend/world_location_message/world_location_message.gas");
        _chapter = Load("/ui/interfaces/backend/chapter_message/chapter_message.gas");
        _boss = Load("/ui/interfaces/backend/boss_message/boss_message.gas");
        _memberLabels = Load("/ui/interfaces/backend/member_labels/member_labels.gas");
        _radarOverlay = Load("/ui/interfaces/backend/radar_overlay/radar_overlay.gas");
        _enemyStatus = Load("/ui/interfaces/backend/enemy_status/enemy_status.gas");
        _quickSave = Load("/ui/interfaces/backend/quick_save/quick_save.gas");
        Console.WriteLine($"[ds2-overlay] docs: rollover={_rollover.Widgets.Count} " +
            $"chapter={_chapter.Widgets.Count} radar={_radarOverlay.Widgets.Count} " +
            $"labels={_memberLabels.Widgets.Count} enemy={_enemyStatus.Widgets.Count} " +
            $"plate={HasRolloverPlate}");
    }

    Ds2PanelDocument Load(string path, float aw = 800f, float ah = 600f) =>
        _r.Load(path) ?? new Ds2PanelDocument { AuthoredWidth = aw, AuthoredHeight = ah };

    public void PrepareText(TextRenderer text) => _r.PrepareText(text, Documents);

    static void DrawTextLine(TextRenderer text, int vw, int vh, string font,
        string s, int x, int y, Vector4 color, int ts)
    {
        if (text.HasFontVariant(font))
            text.DrawString(font, vw, vh, s, x, y, color, ts);
        else
            text.DrawString(vw, vh, s, x, y, color, ts);
    }

    static int MeasureText(TextRenderer text, string font, string s, int ts) =>
        (text.HasFontVariant(font) ? text.MeasureWidth(font, s) : text.MeasureWidth(s)) * ts;

    static int LineHeightOf(TextRenderer text, string font, int ts) =>
        (text.HasFontVariant(font) ? text.LineHeightOf(font) : text.LineHeight) * ts;
}
