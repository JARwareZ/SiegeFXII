using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2PartyInventoryTests
{
    const string Multi = """
        [t:interface,n:multi_inventories]
        {
            [t:button,n:button_close_1] { rect = 315,21,347,53; texture = b_close; group = multi_1; index = 0; }
            [t:button,n:button_sort_1] { rect = 328,81,352,104; texture = b_sort; group = multi_1; index = 0; }
            [t:itemslot,n:itemslot_portrait_1] { rect = 205,25,230,50; slot_type = picture; group = multi_1; }
            [t:text,n:text_name_1] { rect = 197,61,350,76; text = "Name goes here"; group = multi_1; }
            [t:window,n:window_cover_1] { rect = 191,16,360,528; group = multi_1; }
            [t:window,n:window_grid_space_1] { rect = 194,108,354,524; group = multi_1; }
            [t:window,n:window_inv_bg_1_1] { rect = 191,16,358,272; texture = b_bg; group = multi_1; }
        }
        """;
    const string Mini = """
        [t:interface,n:mini_inventories]
        {
            [t:button,n:button_close_1] { rect = 260,35,279,55; texture = b_close; group = multi_1; index = 0; }
            [t:window,n:window_grid_space_1] { rect = 187,77,283,326; group = multi_1; }
            [t:window,n:window_inv_bg_1_1] { rect = 185,32,289,288; texture = b_bg; group = multi_1; }
        }
        """;

    [Fact]
    public void ParsesMemberGroupsLayoutsAndHitTargets()
    {
        var lib = Ds2PanelLibrary.FromSources(new[] { Multi, Mini });
        string? Load(string p) => p == Ds2InventoryParty.MultiPath ? Multi
            : p == Ds2InventoryParty.MiniPath ? Mini : null;
        var party = new Ds2InventoryParty(lib, Load);
        Assert.Equal(7, party.MultiWidgetCount);
        Assert.Equal(3, party.MiniWidgetCount);
        Assert.Equal(1, party.MultiMemberCount);
        Assert.Equal(1, party.MiniMemberCount);
        var multi = party.Layout(false, 0);
        Assert.Equal("multi_1", multi.Group);
        Assert.Equal(new SiegeFX.Core.Assets.Ds2UiRect(194, 108, 354, 524), multi.GridRect);
        Assert.Equal("button_close_1", multi.CloseWidget);
        Assert.Equal("button_sort_1", multi.SortWidget);
        Assert.Equal("text_name_1", multi.NameWidget);
        var multiSpec = party.GridSpec(false, 0);
        Assert.Equal(5, multiSpec.Columns);
        Assert.Equal(13, multiSpec.Rows);
        Assert.Equal(32f, multiSpec.CellWidth, 3);
        var miniSpec = party.GridSpec(true, 0);
        Assert.Equal(19.2f, miniSpec.CellWidth, 3);
        Assert.Equal(249f / 13f, miniSpec.CellHeight, 3);
        Assert.Same(party.MemberGrid(false, 0), party.MemberGrid(false, 0));

        var xf = Ds2UiTransform.Fit(1280, 720);
        var close = xf.Map(new SiegeFX.Core.Assets.Ds2UiRect(330, 36, 331, 37));
        var hit = party.Hit(false, 0, 1280, 720, close.X0 + 1, close.Y0 + 1);
        Assert.Equal(Ds2PartyInventoryHitKind.Close, hit.Kind);
        var sort = xf.Map(new SiegeFX.Core.Assets.Ds2UiRect(340, 90, 341, 91));
        Assert.Equal(Ds2PartyInventoryHitKind.Sort,
            party.Hit(false, 0, 1280, 720, sort.X0 + 1, sort.Y0 + 1).Kind);
        var grid = xf.Map(new SiegeFX.Core.Assets.Ds2UiRect(250, 200, 251, 201));
        Assert.Equal(Ds2PartyInventoryHitKind.Grid,
            party.Hit(false, 0, 1280, 720, grid.X0 + 1, grid.Y0 + 1,
                Array.Empty<LootEntry>(), _ => (1, 1)).Kind);
    }
}
