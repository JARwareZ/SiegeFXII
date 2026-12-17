using System.Globalization;
using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    static readonly string[] SkillTabTexts =
        { "text_melee", "text_ranged", "text_nature_magic", "text_combat_magic" };
    static readonly string[] SkillLevelTexts =
        { "text_level_1", "text_level_5", "text_level_12", "text_level_24", "text_level_36" };

    static bool TabChecked(string name, Ds2SkillPage page) => name switch
    {
        "tab_melee" => page == Ds2SkillPage.Melee,
        "tab_ranged" => page == Ds2SkillPage.Ranged,
        "tab_nmagic" => page == Ds2SkillPage.NatureMagic,
        "tab_cmagic" => page == Ds2SkillPage.CombatMagic,
        _ => false,
    };

    static bool IsSkillPageWidget(string name, Ds2SkillPage page)
    {
        string suffix = page switch
        {
            Ds2SkillPage.Ranged => "ranged",
            Ds2SkillPage.NatureMagic => "n_magic",
            Ds2SkillPage.CombatMagic => "cmagic",
            _ => "melee",
        };
        if (name.StartsWith("text_powers_", StringComparison.Ordinal))
            return name.EndsWith(suffix == "n_magic" ? "nmagic" : suffix, StringComparison.Ordinal);
        if (name.StartsWith("text_skills_", StringComparison.Ordinal))
            return name.EndsWith(suffix == "n_magic" ? "nmagic" : suffix, StringComparison.Ordinal);
        return true;
    }

    void DrawSkillsTab(Ds2PanelRenderer r, IconRenderer icons, TextRenderer? text,
        int vw, int vh, Ds2CharacterContext ctx)
    {
        var xf = Transform(vw, vh);
        var state = ctx.State;
        var page = state.SkillPage;
        var docState = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => TabChecked(w.Name, page),
            Visible = w => IsSkillWidgetVisible(w, state),
            Text = w => w.Name == "text_points"
                ? state.SkillPoints.ToString(CultureInfo.InvariantCulture) : null,
            Texture = w => w.Name.StartsWith("tab_", StringComparison.Ordinal)
                && !TabChecked(w.Name, page)
                && !string.Equals(HoverName, w.Name, StringComparison.Ordinal)
                && !string.Equals(PressedName, w.Name, StringComparison.Ordinal)
                ? "b_gui_ig_m_spec_skillbtn-down" : null,
        };
        r.DrawDocument(icons, text, null, _skills, vw, vh, docState);
        if (text is null) return;
        foreach (var name in SkillTabTexts)
        {
            var w = _skills.Find(name);
            if (w is null) continue;
            var tabPage = name switch
            {
                "text_ranged" => Ds2SkillPage.Ranged,
                "text_nature_magic" => Ds2SkillPage.NatureMagic,
                "text_combat_magic" => Ds2SkillPage.CombatMagic,
                _ => Ds2SkillPage.Melee,
            };
            Ds2CharacterDraw.DrawText(text, vw, vh, w, xf.Map(w.Rect), w.Text,
                tabPage == page ? Ds2CharacterDraw.SelectedInk : Ds2CharacterDraw.White,
                xf.Scale);
        }
        foreach (var name in SkillLevelTexts)
        {
            var w = _skills.Find(name);
            if (w is null) continue;
            int threshold = int.Parse(name["text_level_".Length..], CultureInfo.InvariantCulture);
            var ink = state.SelectedSkillLevel >= threshold
                ? Ds2CharacterDraw.White : Ds2CharacterDraw.DisabledInk;
            Ds2CharacterDraw.DrawText(text, vw, vh, w, xf.Map(w.Rect), w.Text, ink, xf.Scale);
        }
        if (ctx.TechIcons is not null)
        {
            for (int i = 0; i < ctx.TechIcons.Count && i < 7; i++)
            {
                var tex = ctx.TechIcons[i];
                var btn = _skills.Find($"button_tech_{i + 1}");
                if (tex is null || btn is null) continue;
                Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, tex, xf.Map(btn.Rect),
                    MathF.Max(1f, MathF.Round(2f * xf.Scale)));
            }
        }
    }

    bool IsSkillWidgetVisible(Ds2PanelWidget w, Ds2CharacterState state)
    {
        string n = w.Name;
        if (Array.IndexOf(SkillTabTexts, n) >= 0
            || Array.IndexOf(SkillLevelTexts, n) >= 0) return false;
        if (n.StartsWith("text_powers_", StringComparison.Ordinal)
            || n.StartsWith("text_skills_", StringComparison.Ordinal))
            return IsSkillPageWidget(n, state.SkillPage);
        if (n.StartsWith("window_level_", StringComparison.Ordinal))
        {
            if (n.EndsWith("_bg", StringComparison.Ordinal)) return true;
            string tail = n["window_level_".Length..];
            if (int.TryParse(tail, NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out int threshold))
                return state.SelectedSkillLevel >= threshold;
        }
        return w.Visible;
    }
}
