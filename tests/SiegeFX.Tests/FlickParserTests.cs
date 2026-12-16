using System.Text;
using SiegeFX.Core.Assets;
namespace SiegeFX.Tests;
public class FlickParserTests
{
    [Fact]
    public void ParsesSectionDeclarationsRolesAndEntry()
    {
        var doc = FlickDocument.Parse("""
            // comment
            [ffx_demo]
            {
                critical role Owner;
                external role (prop) Spot = 0x208004C3, Target;
                effect EffectScript = "efct_demo";
                float height = 1.5;
                event ready;
                entry main;
                thread main { Owner: PlaySound "hit"; }
            }
            """);
        Assert.False(doc.HasDiagnostics);
        var section = Assert.Single(doc.Sections);
        Assert.Equal("ffx_demo", section.Name);
        Assert.Equal("main", section.Entry);
        Assert.Equal(new[] { "Owner", "Spot", "Target" }, section.RoleNames);
        var prop = section.Declarations[1];
        Assert.True(prop.IsExternal);
        Assert.Equal("role", prop.Type);
        Assert.Equal("prop", prop.TypeParameter);
        Assert.Equal("0x208004C3", prop.Declarators[0].Initializer);
        Assert.Equal("\"efct_demo\"", section.Declarations[2].Declarators[0].Initializer);
        Assert.Equal("1.5", section.Declarations[3].Declarators[0].Initializer);
        Assert.Single(section.Threads);
        Assert.Equal("Owner", section.Threads[0].Body.Statements[0].Name);
    }
    [Fact]
    public void ParsesCommandsOperandsAndInlineBlock()
    {
        var doc = FlickDocument.Parse("""
            [demo] {
                thread main {
                    Catalyst:
                        CreateLight [inPoint]LightPos [inRed]0.9 [inDuration]600;
                        Run helper { listener: Face speaker, wait; }
                        <<loop>>
                        PlaySound "a//b";
                }
            }
            """);
        var stmts = doc.Sections[0].Threads[0].Body.Statements;
        Assert.Equal(FlickStatementKind.Label, stmts[0].Kind);
        Assert.Equal("Catalyst", stmts[0].Name);
        Assert.Equal(FlickStatementKind.Command, stmts[1].Kind);
        Assert.Equal("CreateLight", stmts[1].Name);
        Assert.Contains(stmts[1].Operands, t => t.Text == "inPoint");
        Assert.Equal("Run", stmts[2].Name);
        var inline = Assert.IsType<FlickBlock>(stmts[2].Body);
        Assert.Equal("listener", inline.Statements[0].Name);
        Assert.Equal("Face", inline.Statements[1].Name);
        Assert.Equal(FlickStatementKind.Label, stmts[3].Kind);
        Assert.Equal("loop", stmts[3].Name);
        Assert.Equal(FlickTokenKind.String, stmts[4].Operands[0].Kind);
        Assert.Equal("a//b", stmts[4].Operands[0].Text);
    }
    [Fact]
    public void ParsesIfElseChainsAndSingleStatementForms()
    {
        var doc = FlickDocument.Parse("""
            [demo] {
                thread main {
                    if WhenRoleAlive (guard) then { goto wait; }
                    else if WhenQuestBool(q, done) { Release; }
                    else { if WhenRandomChance (50) then Sleep, duration 1; }
                    if WhenConversationChoice(speaker, go) speaker: StartConversation go, wait;
                    if WhenRandomChance 25
                    {
                        JumpTo spot_01, wait;
                    }
                }
            }
            """);
        Assert.False(doc.HasDiagnostics);
        var s = doc.Sections[0].Threads[0].Body.Statements;
        Assert.Equal(FlickStatementKind.If, s[0].Kind);
        Assert.Equal("WhenRoleAlive", s[0].Operands[0].Text);
        Assert.Equal("wait", s[0].Body!.Statements[0].Operands[0].Text);
        Assert.NotNull(s[0].ElseBody);
        var elseIf = Assert.Single(s[0].ElseBody!.Statements);
        Assert.Equal(FlickStatementKind.If, elseIf.Kind);
        Assert.Equal("WhenQuestBool", elseIf.Operands[0].Text);
        Assert.NotNull(elseIf.ElseBody);
        var nested = Assert.Single(elseIf.ElseBody!.Statements);
        Assert.Equal(FlickStatementKind.If, nested.Kind);
        Assert.Equal("Sleep", nested.Body!.Statements[0].Name);
        // Compact if without then/braces: condition ends before role label.
        var labeled = s[1];
        Assert.Equal(FlickStatementKind.If, labeled.Kind);
        Assert.Equal("WhenConversationChoice", labeled.Operands[0].Text);
        Assert.Equal("speaker", labeled.Body!.Statements[0].Name);
        Assert.Equal("StartConversation", labeled.Body.Statements[1].Name);
        // Multi-line braced body without then.
        Assert.Equal(FlickStatementKind.If, s[2].Kind);
        Assert.Equal("JumpTo", s[2].Body!.Statements[0].Name);
    }
    [Fact]
    public void ParsesBranchFormsAndCaseInsensitiveKeywords()
    {
        var doc = FlickDocument.Parse("""
            [demo] {
                Thread Main {
                    Branch spawn;
                    branch body { IF WhenRoleValid (a) AND WhenNotCue (x) { Cue y; } }
                }
            }
            """);
        Assert.False(doc.HasDiagnostics);
        var section = doc.Sections[0];
        Assert.Equal("Main", section.FindThread("MAIN")!.Name);
        var stmts = section.Threads[0].Body.Statements;
        Assert.Equal(FlickStatementKind.Branch, stmts[0].Kind);
        Assert.Equal("spawn", stmts[0].Name);
        Assert.Null(stmts[0].Body);
        Assert.Equal(FlickStatementKind.Branch, stmts[1].Kind);
        Assert.Equal("body", stmts[1].Name);
        Assert.Equal(FlickStatementKind.If, stmts[1].Body!.Statements[0].Kind);
    }
    [Fact]
    public void RecoversShippedAuthoringSlipsAsDiagnostics()
    {
        var doc = FlickDocument.Parse("""
            [demo] {
                thread main { ` PlaySound "x"; }
            }
            }
            """);
        Assert.Single(doc.Sections);
        var command = Assert.Single(doc.Sections[0].Threads[0].Body.Statements);
        Assert.Equal("PlaySound", command.Name);
        Assert.Equal(2, doc.Diagnostics.Count);
        Assert.Contains(doc.Diagnostics, d => d.Message.Contains("stray punctuation"));
        Assert.Contains(doc.Diagnostics, d => d.Message.Contains("stray closing brace"));
    }
}
