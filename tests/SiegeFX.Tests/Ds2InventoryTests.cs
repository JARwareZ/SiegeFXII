using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2InventoryTests
{
    const int Vw = 1280, Vh = 720;
    static (float X, float Y) P(float ax, float ay)
    {
        var xf = Ds2UiTransform.Fit(Vw, Vh);
        return (xf.OffsetX + ax * xf.Scale, xf.OffsetY + ay * xf.Scale);
    }

    [Fact]
    public void ParsesDs2FiveByThirteenGridSpec()
    {
        var spec = Ds2InventoryGridSpec.Parse(Ds2CharacterFixtures.Grids);
        Assert.Equal(5, spec.Columns);
        Assert.Equal(13, spec.Rows);
        Assert.Equal(32f, spec.CellWidth);
        Assert.Equal(32f, spec.CellHeight);
        Assert.Equal(new Ds2UiRect(366, 132, 526, 548), spec.Rect);
        var c0 = spec.CellRect(Vw, Vh, 0, 0);
        var c4 = spec.CellRect(Vw, Vh, 4, 12);
        Assert.Equal(P(366, 132).X, c0.X0, 2);
        Assert.Equal(P(526, 548).X, c4.X1, 2);
        Assert.True(spec.TryCellAt(Ds2UiTransform.Fit(Vw, Vh), c0.X0 + 2, c0.Y0 + 2,
            out int col, out int row));
        Assert.Equal(0, col);
        Assert.Equal(0, row);
    }

    [Fact]
    public void PacksDragsDropsAndArrangesUsingDs2GridGeometry()
    {
        var spec = Ds2InventoryGridSpec.Parse(Ds2CharacterFixtures.Grids);
        var items = new[] { new LootEntry("", "small"), new LootEntry("", "tall"),
            new LootEntry("", "wide") };
        var sizes = new Dictionary<string, (int W, int H)>
            { ["small"] = (1, 1), ["tall"] = (1, 2), ["wide"] = (2, 1) };
        (int, int) Size(string r) => sizes[r];
        var grid = new Ds2InventoryGrid(spec);
        grid.NotifyItemAdded(); grid.NotifyItemAdded(); grid.NotifyItemAdded();
        Assert.Equal(3, grid.PlacementCount);
        var p0 = P(382, 148);
        Assert.Equal(0, grid.TryHitTestItem(Vw, Vh, p0.X, p0.Y, items, Size));

        // Move "small" from (0,0) to empty (1,2).
        Assert.True(grid.OnMouseDown(Vw, Vh, p0.X, p0.Y, items, Size));
        var p1 = P(382, 180);
        grid.OnMouseMove((int)p1.X, (int)p1.Y);
        var moved = grid.OnMouseUp(Vw, Vh, p1.X, p1.Y, items, Size);
        Assert.Equal(Ds2InventoryActionKind.Moved, moved.Kind);
        Assert.Equal(0, moved.ItemIndex);
        Assert.Equal((1, 0), grid.PlacementAt(0));

        // Next frame Pack honors the saved placement; drag it out of the panel.
        Assert.True(grid.OnMouseDown(Vw, Vh, p1.X, p1.Y, items, Size));
        var outside = P(10, 10);
        var drop = grid.OnMouseUp(Vw, Vh, outside.X, outside.Y, items, Size);
        Assert.Equal(Ds2InventoryActionKind.DropToWorld, drop.Kind);
        Assert.Equal(0, drop.ItemIndex);

        grid.Arrange(items, Size);
        Assert.Equal((0, 0), grid.PlacementAt(1)); // tall 1x2 first
        Assert.Equal((0, 1), grid.PlacementAt(2)); // wide 2x1 beside it
        Assert.Equal((0, 3), grid.PlacementAt(0)); // small in the next free cell
        Assert.True(grid.CanFitAll(items, Size));

        grid.NotifyItemRemoved(1);
        Assert.Equal(2, grid.PlacementCount);
        grid.Reset();
        Assert.Equal(0, grid.PlacementCount);
        Assert.False(grid.IsDragging);
    }

    [Fact]
    public void PanelForwardsGridInputAndTracksPanelBounds()
    {
        var doc = Ds2CharacterFixtures.CreateLibrary()
            .LoadText(Ds2CharacterFixtures.Inventory, "character_inventory.gas");
        var spec = Ds2InventoryGridSpec.Parse(Ds2CharacterFixtures.Grids);
        var panel = new Ds2InventoryPanel(doc, spec);
        Assert.Equal(2, panel.BackgroundWidgetCount);
        var inside = P(400, 140);
        Assert.True(panel.IsPointInPanel(Vw, Vh, inside.X, inside.Y));
        var far = P(10, 10);
        Assert.False(panel.IsPointInPanel(Vw, Vh, far.X, far.Y));
        var items = new[] { new LootEntry("", "a") };
        panel.NotifyItemAdded();
        var p0 = P(382, 148);
        Assert.True(panel.OnMouseDown(Vw, Vh, p0.X, p0.Y, items, _ => (1, 1)));
        Assert.True(panel.IsDragging);
        var p1 = P(382, 180);
        var act = panel.OnMouseUp(Vw, Vh, p1.X, p1.Y, items, _ => (1, 1));
        Assert.Equal(Ds2InventoryActionKind.Moved, act.Kind);
        Assert.Equal(1, panel.Grid.PlacementAt(0).Row);
    }

    [Fact]
    public void ParsesPaperdollPositionsAndGasMetadata()
    {
        var positions = Ds2PaperdollPositions.Parse(Ds2CharacterFixtures.Positions);
        Assert.Equal(2, positions.Entries.Count);
        var exact = positions.ForViewport(800, 600);
        Assert.NotNull(exact);
        Assert.Equal(-0.575f, exact!.Value.X, 4);
        Assert.Equal(-0.397f, exact.Value.Y, 4);
        Assert.Equal(7.1f, exact.Value.Distance, 4);
        Assert.Equal(800, positions.ForViewport(1280, 720)!.Value.Width);

        var meta = Ds2GasMeta.Parse("""
            [t:interface,n:test]
            {
                [t:window,n:bg]
                {
                    f rotate_angle = 4.712389;
                    rect = 1,2,3,4;
                }
                [t:itemslot,n:itemslot_helm]
                {
                    slot_type = helmet;
                    b is_equip_slot = true;
                    i draw_order = 201;
                    rect = 1,2,3,4;
                }
                [t:status_bar,n:bar]
                {
                    dynamic_edge = right;
                    rect = 1,2,3,4;
                }
            }
            """);
        Assert.Equal(4, meta.Count);
        Assert.Equal(4.712389f, meta.RotationOf("bg"), 4);
        Assert.Equal("helmet", meta.Find("itemslot_helm")!.Value.SlotType);
        Assert.True(meta.Find("itemslot_helm")!.Value.IsEquipSlot);
        Assert.Equal("right", meta.Find("bar")!.Value.DynamicEdge);
        Assert.True(meta.IsRotated(new Ds2PanelWidget { Name = "bg" }));
    }
}
