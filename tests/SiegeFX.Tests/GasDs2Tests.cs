using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class GasDs2Tests
{
    [Fact]
    public void IgnoresStrayTopLevelClosingBraces()
    {
        // DS2 ships doubled `}}` / extra top-level `}` between templates.
        var doc = GasDocument.Parse("""
            [a]
            {
                x = 1;
            }
            }}
            [b]
            {
                y = 2;
            }
            """);

        Assert.Equal(["a", "b"], doc.Roots.Select(r => r.Header));
        Assert.Equal("1", Assert.Single(doc.Roots[0].Attributes).Value);
        Assert.Equal("2", Assert.Single(doc.Roots[1].Attributes).Value);
    }

    [Fact]
    public void ToleratesDuplicatedHeaderBeforeOpeningBrace()
    {
        // obj_usable.gas repeats `[textures]` twice before the block's `{`.
        var doc = GasDocument.Parse("""
            [aspect]
            {
                [textures]
                [textures]
                {
                    0 = b_i_tex;
                }
            }
            """);

        var aspect = Assert.Single(doc.Roots);
        var textures = Assert.Single(aspect.Children);
        Assert.Equal("textures", textures.Header);
        Assert.Equal(new GasAttribute("0", null, "b_i_tex"),
            Assert.Single(textures.Attributes));
    }

    [Fact]
    public void ParsesBlockWhoseOpeningBraceIsMissing()
    {
        // set_definitions.gas drops the `{` after one `[*]` header but keeps its attributes.
        var doc = GasDocument.Parse("""
            [set]
            {
                [*]
                {
                    value = 1;
                }
                [*]

                    value = 2;
                }
                [*]
                {
                    value = 3;
                }
            }
            """);

        var set = Assert.Single(doc.Roots);
        Assert.Equal(3, set.Children.Count);
        Assert.All(set.Children, c => Assert.Equal("*", c.Header));
        Assert.Equal(["1", "2", "3"],
            set.Children.Select(c => Assert.Single(c.Attributes).Value));
    }

    [Fact]
    public void ScriptLiteralMayEndBeforeClosingBraceWithSemicolonAfterIt()
    {
        // DS2 effect scripts write `skrit=[[...]]` then `};` instead of `]];`.
        var doc = GasDocument.Parse("""
            [efct]
            {
                skrit=[[
                    run();
                ]]
            };
            [next]
            {
                x = 1;
            }
            """);

        Assert.Equal(["efct", "next"], doc.Roots.Select(r => r.Header));
        var skrit = Assert.Single(doc.Roots[0].Attributes);
        Assert.Equal("skrit", skrit.Name);
        Assert.StartsWith("[[", skrit.Value);
        Assert.EndsWith("]]", skrit.Value);
        Assert.Contains("run();", skrit.Value);
        Assert.Equal("1", Assert.Single(doc.Roots[1].Attributes).Value);
    }

    [Fact]
    public void MissingFinalClosingBraceClosesBlockAtEof()
    {
        // frontend_lights.gas, emotes.gas, door_triggered.gas and mp_background_01.gas
        // end with an unclosed block; the retail engine treats EOF as the close.
        var doc = GasDocument.Parse("""
            [root]
            {
                x = 1;
                [child]
                {
                    y = 2;
                }
            """);

        var root = Assert.Single(doc.Roots);
        Assert.Equal("1", Assert.Single(root.Attributes).Value);
        var child = Assert.Single(root.Children);
        Assert.Equal("child", child.Header);
        Assert.Equal("2", Assert.Single(child.Attributes).Value);
    }

    [Fact]
    public void DifferentSiblingHeaderStillFailsWithoutOpeningBrace()
    {
        Assert.Throws<InvalidDataException>(() =>
            GasDocument.Parse("[a]\n[b]\n{ x = 1; }"));
    }
}
