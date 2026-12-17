using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Per-frame interaction/state overrides passed to the DS2 panel renderer.</summary>
internal sealed partial class Ds2PanelRenderer
{

    internal static Ds2UiTransform Transform(Ds2PanelDocument doc, int vw, int vh) =>
        Ds2UiTransform.Fit(vw, vh, doc.AuthoredWidth, doc.AuthoredHeight);

    public Ds2PanelWidget? Hit(Ds2PanelDocument doc, int vw, int vh, float px, float py,
        Func<Ds2PanelWidget, bool>? filter = null) =>
        HitDocument(doc, vw, vh, px, py, filter);

    public static Ds2PanelWidget? HitDocument(Ds2PanelDocument doc, int vw, int vh, float px, float py,
        Func<Ds2PanelWidget, bool>? filter = null)
    {
        var xf = Transform(doc, vw, vh);
        for (int i = doc.Widgets.Count - 1; i >= 0; i--)
        {
            var w = doc.Widgets[i];
            if (!w.Visible || !w.IsActionable) continue;
            if (filter is not null && !filter(w)) continue;
            if (xf.Map(w.Rect).Contains(px, py)) return w;
        }
        return null;
    }

    public void DrawDocument(IconRenderer? icons, TextRenderer? text, BarRenderer? bars,
        Ds2PanelDocument doc, int vw, int vh, Ds2PanelState state)
    {
        var xf = Transform(doc, vw, vh);
        foreach (var w in doc.Widgets)
        {
            bool? stateVisible = state.Visible?.Invoke(w);
            if (!(stateVisible ?? w.Visible)) continue;
            bool disabled = state.Disabled?.Invoke(w) ?? !w.Enabled;
            bool checkedNow = state.Checked?.Invoke(w) ?? w.Active;
            bool hover = state.HoverName is not null
                && string.Equals(state.HoverName, w.Name, StringComparison.Ordinal);
            bool pressed = state.PressedName is not null
                && string.Equals(state.PressedName, w.Name, StringComparison.Ordinal);
            float alpha = Math.Clamp(w.Alpha, 0f, 1f);
            var tint = (disabled ? DisabledTint : White) * Vector4.One;
            tint.W = alpha;
            var r = xf.Map(w.Rect);

            switch (w.Kind)
            {
                case Ds2PanelKind.Text:
                    DrawTextWidget(w, text, xf, vw, vh, tint, state, disabled);
                    break;
                case Ds2PanelKind.TextBox:
                    DrawFrame(w, icons, vw, vh, xf, r, tint, disabled, state);
                    DrawTextWidget(w, text, xf, vw, vh, tint, state, disabled);
                    break;
                case Ds2PanelKind.Button:
                case Ds2PanelKind.Tab:
                case Ds2PanelKind.RadioButton:
                    DrawButton(w, icons, vw, vh, xf, r, tint, hover, pressed, checkedNow,
                        disabled, state);
                    break;
                case Ds2PanelKind.Checkbox:
                    DrawCheckbox(w, icons, vw, vh, xf, tint, checkedNow, disabled, state);
                    break;
                case Ds2PanelKind.ComboBox:
                    DrawCombo(w, icons, text, vw, vh, xf, r, tint, state);
                    break;
                case Ds2PanelKind.Slider:
                    DrawSlider(w, icons, vw, vh, xf, r, tint, disabled, state);
                    break;
                case Ds2PanelKind.EditBox:
                case Ds2PanelKind.ListBox:
                    DrawFrame(w, icons, vw, vh, xf, r, tint, disabled, state);
                    if (w.Kind == Ds2PanelKind.EditBox)
                        DrawEditText(w, text, xf, r, vw, vh, tint, state);
                    break;
                default:
                    DrawFrame(w, icons, vw, vh, xf, r, tint, disabled, state);
                    break;
            }
        }
    }
}
