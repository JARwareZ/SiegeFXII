using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2InventoryParty
{
    public void DrawMember(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, bool mini, int member, string memberName, GlTexture? portrait = null,
        IReadOnlyList<LootEntry>? items = null, Func<string, GlTexture?>? itemIcon = null,
        Func<string, (int W, int H)>? gridSize = null, string? hoverWidget = null,
        string? pressedWidget = null)
    {
        if (icons is null) return;
        var doc = mini ? _mini : _multi;
        var layout = Layout(mini, member);
        string group = layout.Group;
        var state = new Ds2PanelState
        {
            HoverName = hoverWidget,
            PressedName = pressedWidget,
            Visible = w => w.HasGroup(group) && w.Visible,
            Text = w => w.Name == layout.NameWidget ? memberName : null,
        };
        r.DrawDocument(icons, text, null, doc, vw, vh, state);
        var xf = Ds2UiTransform.Fit(vw, vh);
        if (portrait is not null)
        {
            var pr = xf.Map(layout.PortraitRect);
            var uv = portrait.ContentUv;
            int inset = Math.Max(1, (int)MathF.Round(pr.Width * 0.05f));
            icons.DrawIcon(vw, vh, portrait,
                (int)MathF.Round(pr.X0) + inset, (int)MathF.Round(pr.Y0) + inset,
                Math.Max(1, (int)MathF.Round(pr.Width) - inset * 2),
                Math.Max(1, (int)MathF.Round(pr.Height) - inset * 2),
                Vector4.One, uv.X, uv.Y, uv.Z, uv.W);
        }
        if (items is not null)
        {
            var grid = MemberGrid(mini, member);
            Ds2InventoryPanel.DrawGridItems(r, icons, text, vw, vh, grid,
                grid.Spec, items, itemIcon, gridSize);
        }
    }

    public IEnumerable<Ds2PanelDocument> Documents
    {
        get { yield return _multi; yield return _mini; }
    }
}
