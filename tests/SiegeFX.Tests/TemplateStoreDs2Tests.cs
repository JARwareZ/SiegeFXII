using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class TemplateStoreDs2Tests
{
    const string NestedGas = """
        [t:template,n:base_light]
        {
            [aspect] { model = m_base_light; }
        }
        [t:template,n:base_fire]
        {
            [aspect] { model = m_base_fire; }
        [t:template,n:base_brazier]
        {
            specializes = base_light;
            [aspect] { model = m_brazier; }
        }
        }
        [t:template,n:leaf_brazier]
        {
            specializes = base_brazier;
            [aspect] { [textures] { 0 = b_tex; } }
        }
        """;

    static string WriteTank(Dictionary<string, byte[]> files)
    {
        var writer = new TankWriter { Title = "template test" };
        foreach (var (path, bytes) in files) writer.Add(path, bytes);
        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-tpl-{Guid.NewGuid():N}.dsres");
        writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        return tmp;
    }

    [Fact]
    public void CatalogsTemplatesNestedByAMissingClosingBrace()
    {
        var tmp = WriteTank(new()
        {
            ["/world/contentdb/templates/lights.gas"] = System.Text.Encoding.UTF8.GetBytes(NestedGas),
        });
        try
        {
            using var tank = TankFile.Open(tmp);
            var (store, diags) = TemplateStore.LoadFromTank(new TankReader(tank));

            Assert.Empty(diags);
            Assert.Equal(4, store.Count);
            Assert.True(store.TryGet("base_brazier", out var brazier));
            Assert.Equal("base_light", brazier.SpecializesName);
            Assert.NotNull(brazier.Specializes);
            Assert.True(store.TryGet("leaf_brazier", out var leaf));
            Assert.Equal("m_brazier", store.GetAttribute(leaf, "aspect", "model"));
        }
        finally
        {
            File.Delete(tmp);
        }
    }

    [Fact]
    public void RegisterFromGasTextAlsoFindsNestedTemplates()
    {
        var store = new TemplateStore();
        var added = store.RegisterFromGasText(NestedGas);

        Assert.Equal(4, added);
        Assert.True(store.TryGet("leaf_brazier", out var leaf));
        Assert.NotNull(leaf.Specializes);
        Assert.Equal("base_brazier", leaf.Specializes!.Name);
    }
}
