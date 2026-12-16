using SiegeFX.Core.IO;

namespace SiegeFX.Tests;

public class DsInstallLocatorTests
{
    [Fact]
    public void FindTanksFindsDs1AndDs2Tanks()
    {
        var root = Path.Combine(Path.GetTempPath(), $"siegefx-install-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Resources"));
            Directory.CreateDirectory(Path.Combine(root, "Maps"));
            var ds2Logic = Path.Combine(root, "Resources", "Logic.ds2res");
            var ds2Map = Path.Combine(root, "Maps", "World.ds2map");
            var ds1Logic = Path.Combine(root, "Resources", "Logic.dsres");
            File.WriteAllBytes(ds2Logic, [0]);
            File.WriteAllBytes(ds2Map, [0]);
            File.WriteAllBytes(ds1Logic, [0]);

            Assert.True(DsInstallLocator.IsInstall(root));
            var tanks = DsInstallLocator.FindTanks(root);
            Assert.Contains(ds2Logic, tanks);
            Assert.Contains(ds2Map, tanks);
            Assert.Contains(ds1Logic, tanks);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
