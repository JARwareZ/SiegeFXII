using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2WorldTipResult { None, Close, ToggledDisable }

/// <summary>
/// Authentic DS2 tutorial tip / handbook popup from world_tip.gas: dialog
/// plates, four bullet rows, body text, close/X buttons, disable checkbox and
/// DS2 fonts around the existing WorldTip data.
/// </summary>
internal sealed class Ds2WorldTipPanel
{
    readonly Ds2PanelDocument _tip;
    readonly Ds2PanelDocument? _handbook;
    readonly Ds2PanelDocument? _handbookPage;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _tip;
            if (_handbook is not null) yield return _handbook;
            if (_handbookPage is not null) yield return _handbookPage;
        }
    }

    public Ds2WorldTipPanel(Ds2PanelRenderer renderer)
    {
        _tip = renderer.Load("/ui/interfaces/backend/world_tip/world_tip.gas") ?? new Ds2PanelDocument();
        _handbook = renderer.Load("/ui/interfaces/backend/journal/books/handbook/handbook.gas");
        _handbookPage = renderer.Load("/ui/interfaces/backend/journal/pages/page_handbook_1/page_handbook_1.gas");
        Console.WriteLine($"[ds2-ui] world_tip.gas: {_tip.Widgets.Count} widgets; " +
                          $"handbook.gas: {_handbook?.Widgets.Count ?? 0}; " +
                          $"page_handbook_1.gas: {_handbookPage?.Widgets.Count ?? 0}");
    }

    static bool IsTipAction(Ds2PanelWidget w) =>
        w.Name is "button_tip_close" or "button_x" or "checkbox_tip_toggle" or "text_tip_disable";

    Ds2PanelWidget? Hit(Ds2PanelRenderer r, int vw, int vh, float px, float py) =>
        r.Hit(_tip, vw, vh, px, py, IsTipAction);

    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py) =>
        HoverName = Hit(r, vw, vh, px, py)?.Name;

    public void OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py) =>
        PressedName = Hit(r, vw, vh, px, py)?.Name;

    public Ds2WorldTipResult OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py)
    {
        var hit = Hit(r, vw, vh, px, py)?.Name;
        var pressed = PressedName;
        PressedName = null;
        if (hit is null || hit != pressed) return Ds2WorldTipResult.None;
        return hit is "button_tip_close" or "button_x"
            ? Ds2WorldTipResult.Close : Ds2WorldTipResult.ToggledDisable;
    }

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        WorldTip? tip, int index, int count, bool browseMode, bool oneOff, bool disabled)
    {
        if (icons is null) return;
        var bullets = tip?.Bullets ?? Array.Empty<WorldTipBullet>();
        int n = Math.Min(4, bullets.Count);
        var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < n; i++)
            texts[$"text_box_bullet_{i + 1}"] = StripMarkup(bullets[i].Text);
        if (n == 0 && tip is not null)
            texts["text_box_tip"] = string.Join("\n", bullets.Select(b => StripMarkup(b.Text)));
        if (n == 0 && tip is not null && tip.Bullets.Count == 0)
            texts["text_box_tip"] = "";
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => w.Name == "checkbox_tip_toggle" && disabled,
            Visible = w =>
            {
                for (int i = 1; i <= 4; i++)
                {
                    bool on = i <= n;
                    if (w.HasGroup("tip_bullet_" + i) || w.Name == "text_box_bullet_" + i) return on;
                }
                if (w.Name == "text_box_tip") return n == 0 && tip is not null;
                return w.Visible;
            },
            Text = w => texts.TryGetValue(w.Name, out var t) ? t : null,
        };
        r.DrawDocument(icons, text, null, _tip, vw, vh, state);
        _ = browseMode; _ = oneOff; _ = index; _ = count;
    }

    static string StripMarkup(string s)
    {
        if (s.IndexOf('<') < 0) return s;
        var sb = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '<')
            {
                int end = s.IndexOf('>', i + 1);
                if (end > i) { i = end; continue; }
            }
            sb.Append(s[i]);
        }
        return sb.ToString();
    }
}
