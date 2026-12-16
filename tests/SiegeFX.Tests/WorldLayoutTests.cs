using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class WorldLayoutTests
{
    static RegionGraph EmptyGraph() => RegionGraph.Load(Encoding.UTF8.GetBytes(
        "[t:terrain_nodes,n:siege_node_list]\n{\n  x targetnode = 0x00000001;\n}\n"));

    static RegionLayout EmptyLayout() =>
        RegionLayout.FromTransforms(0, new Dictionary<uint, System.Numerics.Matrix4x4>());

    static RegionStitchHelper Stitch(params (string Dest, uint Pair, uint Snode, int Door)[] entries)
    {
        var sb = new StringBuilder();
        sb.Append("[stitch_helper_data]\n{\n  source_region_guid = 0x00000001;\n");
        foreach (var group in entries.GroupBy(e => e.Dest))
        {
            sb.Append("  [t:stitch_editor,n:").Append(group.Key).Append("]\n  {\n");
            sb.Append("    dest_region = ").Append(group.Key).Append(";\n    [node_ids]\n    {\n");
            foreach (var (_, pair, snode, door) in group)
                sb.Append($"      0x{pair:X8} = 0x{snode:X8},{door};\n");
            sb.Append("    }\n  }\n");
        }
        sb.Append("}\n");
        return RegionStitchHelper.Load(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    static WorldLayout.RegionEntry Entry(string region, RegionStitchHelper? stitches = null)
    {
        var path = "/world/maps/ds2_world/regions/" + region;
        return new WorldLayout.RegionEntry(path, EmptyGraph(), EmptyLayout(), stitches);
    }

    [Fact]
    public void PartialBuildSeparatesExternalDestinationsFromDanglingStitches()
    {
        // r_a stitches to r_b with pair 1, but r_b declares only pair 9 back (asymmetric):
        // that is a real dangling stitch. r_a also stitches to r_c, which is not in this
        // partial entry set (like a first-ring preload's next ring): external, not dangling.
        var a = Entry("r_a", Stitch(("r_b", 1, 0xAAA, 1), ("r_c", 2, 0xBBB, 2)));
        var b = Entry("r_b", Stitch(("r_a", 9, 0xCCC, 3)));

        var world = WorldLayout.Build([a, b], _ => null, rootHint: a.Path);

        Assert.Equal(1, world.DanglingStitchCount);
        Assert.Equal(1, world.ExternalStitchCount);
        Assert.Equal(0, world.UnresolvedStitchCount);
        Assert.Equal(1, world.PlacedRegionCount);
        Assert.Equal(1, world.UnreachableRegionCount);
    }

    [Fact]
    public void CompleteBuildWithAllDestinationsHasNoExternalOrDanglingStitches()
    {
        var a = Entry("r_a", Stitch(("r_b", 1, 0xAAA, 1)));
        var b = Entry("r_b", Stitch(("r_a", 2, 0xBBB, 2)));

        var world = WorldLayout.Build([a, b], _ => null, rootHint: a.Path);

        Assert.Equal(1, world.DanglingStitchCount);
        Assert.Equal(0, world.ExternalStitchCount);
    }
}
