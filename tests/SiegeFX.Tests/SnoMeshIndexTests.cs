using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class SnoMeshIndexTests
{
    [Fact]
    public void Ds2NodeMeshIndexMapsHexGuidToSnoBasename()
    {
        var writer = new TankWriter();
        writer.Add("/art/terrain/0test/t_ds2_tile-a.sno", [1]);
        writer.Add("/world/maps/ds2_world/regions/r1/index/node_mesh_index.gas",
            "[node_mesh_index]\r\n{\r\n\t0xff00030a = t_ds2_tile-a;\r\n}\r\n"u8.ToArray());

        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-mesh-{Guid.NewGuid():N}.ds2map");
        try
        {
            writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            using var tank = TankFile.Open(tmp);
            var index = SnoMeshIndex.Build(new TankReader(tank));

            Assert.True(index.TryResolve(0xFF00030A, out var path));
            Assert.Equal("/art/terrain/0test/t_ds2_tile-a.sno", path);
            Assert.False(index.TryResolve(0xFF00030B, out _));
        }
        finally
        {
            File.Delete(tmp);
        }
    }
}
