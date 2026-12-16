using SiegeFX.Core.IO;

namespace SiegeFX.Tests;

public class DsInstallLocatorTests
{
    [Fact]
    public void LocatorDistinguishesDs1AndDs2Installs()
    {
        var root = Path.Combine(Path.GetTempPath(), $"siegefx-ds2-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Resources"));
            File.WriteAllBytes(Path.Combine(root, "Resources", "Logic.ds2res"), [0]);
            Assert.True(DsInstallLocator.IsDs2Install(root));
            Assert.True(DsInstallLocator.IsInstall(root));
            Assert.EndsWith("ds2path.txt", DsInstallLocator.UserDs2PathFile);

            var ds1Only = Path.Combine(root, "ds1");
            Directory.CreateDirectory(Path.Combine(ds1Only, "Resources"));
            File.WriteAllBytes(Path.Combine(ds1Only, "Resources", "Logic.dsres"), [0]);
            Assert.False(DsInstallLocator.IsDs2Install(ds1Only));
            Assert.True(DsInstallLocator.IsInstall(ds1Only));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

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
