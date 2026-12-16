using System.Numerics;
using System.Text;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class ActorSpawnerDs2Tests
{
    static byte[] Chunk(string id, Action<BinaryWriter> body)
    {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes(id)); w.Write(5u); body(w);
        return ms.ToArray();
    }

    static byte[] Text(params string[] names)
    {
        var ms = new MemoryStream();
        foreach (var name in names)
        {
            ms.Write(Encoding.ASCII.GetBytes(name)); ms.WriteByte(0);
            while (ms.Length % 4 != 0) ms.WriteByte(0);
        }
        return ms.ToArray();
    }

    static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    static byte[] EmptyAsp()
    {
        var text = Text("tex", "root");
        return Concat(
            Chunk("BMSH", w => { w.Write((uint)text.Length); w.Write(1u); w.Write(1u); w.Write(0u); w.Write(1u); w.Write(1u); w.Write(text); }),
            Chunk("BONH", w => { w.Write(0u); w.Write(uint.MaxValue); w.Write(28u); }),
            Chunk("BSMM", w => w.Write(0u)), Chunk("BVTX", w => w.Write(0u)),
            Chunk("WCRN", w => w.Write(0u)), Chunk("BVMP", w => w.Write(0u)),
            Chunk("BTRI", w => w.Write(0u)));
    }

    static byte[] MinimalPrs()
    {
        var names = new MemoryStream();
        names.Write(Encoding.ASCII.GetBytes("Root")); names.WriteByte(0);
        while (names.Length % 4 != 0) names.WriteByte(0);
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write(0x4D494E41u); w.Write(4u); w.Write((uint)names.Length); w.Write(1u); w.Write(1.5f);
        for (int i = 0; i < 12; i++) w.Write(0f);
        w.Write(names.ToArray());
        w.Write(0x444E4541u); w.Write(0x4F464E49u); w.Write(1u);
        w.Write(Encoding.ASCII.GetBytes("SiegeMax")); w.Write((byte)0);
        return ms.ToArray();
    }

    static (ActorSpawner Spawner, IReadOnlyList<Actor> Actors) Spawn(
        string gas, string templateName, params (string Path, byte[] Bytes)[] extraFiles)
    {
        var writer = new TankWriter { Title = "spawner test" };
        writer.Add("/art/models/m_test_mesh.asp", EmptyAsp());
        writer.Add("/art/animations/skrits/select_fidget.skrit", Array.Empty<byte>());
        writer.Add("/art/animations/skrits/infinite_loop.skrit", Array.Empty<byte>());
        foreach (var (path, bytes) in extraFiles) writer.Add(path, bytes);
        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-spawn-{Guid.NewGuid():N}.dsres");
        writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        try
        {
            using var tank = TankFile.Open(tmp);
            var resolver = new AssetResolver();
            resolver.Add(new TankReader(tank), "Logic.dsres");
            var store = new TemplateStore();
            Assert.Equal(1, store.RegisterFromGasText(gas));
            var spawner = new ActorSpawner(store, resolver);
            var inst = ActorInstance.CreateSynthetic(templateName, 0x100, Vector3.Zero, Quaternion.Identity);
            return (spawner, spawner.Spawn(new[] { inst }));
        }
        finally { File.Delete(tmp); }
    }

    const string FallbackGas = """
        [t:template,n:ambient_dog]
        {
            [aspect] { model = m_test_mesh; }
            [body] { initial_chore = chore_fidget;
                [chore_dictionary] { chore_prefix = a_c_na_002_fs;
                    [chore_fidget] { chore_stances = 0; skrit = select_fidget; [anim_files] { 00 = dsf; } }
                    [chore_walk] { chore_stances = 0; skrit = select_fidget; [anim_files] { 00 = dsf; } }
                }
            }
        }
        """;

    [Fact]
    public void FallsBackToInitialChoreWhenChoreDefaultIsAbsent()
    {
        var (spawner, actors) = Spawn(FallbackGas, "ambient_dog",
            ("/art/animations/a_c_na_002_fs0_dsf.prs", MinimalPrs()));
        Assert.Empty(spawner.Diagnostics);
        var actor = Assert.Single(actors);
        Assert.Equal(2, actor.Clips.Length);
        Assert.Equal(0, actor.GetClipIndex("chore_default"));
        Assert.Equal(0, actor.GetClipIndex("chore_fidget"));
        Assert.Equal(1, actor.GetClipIndex("chore_walk"));
        Assert.Equal(1, actor.WalkClipIndex);
        Assert.Equal(0, actor.IdleClipIndex);
    }

    const string DefaultGas = """
        [t:template,n:default_actor]
        {
            [aspect] { model = m_test_mesh; }
            [body] { [chore_dictionary] { chore_prefix = a_c_na_002_fs;
                [chore_default] { chore_stances = 0; skrit = infinite_loop; [anim_files] { 00 = dsf; } }
            } }
        }
        """;

    [Fact]
    public void SuccessfulClipLoadsAreNotDiagnostics()
    {
        var (spawner, actors) = Spawn(DefaultGas, "default_actor",
            ("/art/animations/a_c_na_002_fs0_dsf.prs", MinimalPrs()));
        Assert.Empty(spawner.Diagnostics);
        var actor = Assert.Single(actors);
        Assert.Single(actor.Clips);
        Assert.Equal(0, actor.GetClipIndex("chore_default"));
    }

    const string StaticGas = """
        [t:template,n:statue_talking]
        {
            [aspect] { model = m_test_mesh; }
            [body] { initial_chore = chore_none; }
        }
        """;

    [Fact]
    public void ChoreLessStaticTemplateSpawnsWithNoopSkrit()
    {
        var (spawner, actors) = Spawn(StaticGas, "statue_talking");
        Assert.Empty(spawner.Diagnostics);
        var actor = Assert.Single(actors);
        Assert.Empty(actor.Clips);
        Assert.Null(actor.Skrit.CurrentState);
        Assert.False(actor.Skrit.Dispatch("OnStartChore$"));
    }

    const string HiddenGas = """
        [t:template,n:invisible_marker]
        {
            [aspect] { model = m_test_mesh; force_no_render = true; }
            [body] { initial_chore = chore_none; }
        }
        """;

    [Fact]
    public void ForceNoRenderChoreLessTemplateIsSkippedQuietly()
    {
        var (spawner, actors) = Spawn(HiddenGas, "invisible_marker");
        Assert.Empty(spawner.Diagnostics);
        Assert.Empty(actors);
    }

    const string BrokenGas = """
        [t:template,n:broken_actor]
        {
            [aspect] { model = m_test_mesh; }
            [body] { initial_chore = chore_missing;
                [chore_dictionary] { chore_prefix = a_c_na_002_fs;
                    [chore_idle] { chore_stances = 0; skrit = select_fidget; [anim_files] { 00 = dsf; } }
                }
            }
        }
        """;

    [Fact]
    public void MissingAuthoredInitialChoreStillDiagnoses()
    {
        var (spawner, actors) = Spawn(BrokenGas, "broken_actor");
        Assert.Empty(actors);
        Assert.Contains(spawner.Diagnostics, d => d.Contains("chore_default section missing"));
    }
}
