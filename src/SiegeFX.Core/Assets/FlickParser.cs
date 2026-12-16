namespace SiegeFX.Core.Assets;

/// <summary>Recursive-descent structural parser for DS2 flick scripts.
/// Keywords are case-insensitive (shipped data mixes <c>thread</c>/<c>Thread</c>,
/// <c>if</c>/<c>If</c>, <c>and</c>/<c>AND</c>); commands keep their original
/// spelling. Tolerated authoring slips become <see cref="FlickDiagnostic"/>s.</summary>
public static partial class FlickParser
{
    public static FlickDocument ParseDocument(string source)
    {
        var p = new State(FlickLexer.Lex(source));
        var sections = new List<FlickSection>();
        while (!p.AtEnd)
        {
            var tok = p.Current;
            if (tok.IsSymbol(";")) { p.Next(); continue; }
            if (tok.IsSymbol("}"))
            {
                p.Diag(tok.Line, "stray closing brace at top level");
                p.Next();
                continue;
            }
            if (!tok.IsSymbol("[")) { p.Diag(tok.Line, $"unexpected top-level token '{tok.Text}'"); p.Next(); continue; }
            sections.Add(ParseSection(p));
        }
        return new FlickDocument(source, sections, p.Diagnostics);
    }

    private static FlickSection ParseSection(State p)
    {
        var open = p.Current;
        p.Next(); // [
        var name = new System.Text.StringBuilder();
        while (!p.AtEnd && !p.Current.IsSymbol("]")) { name.Append(p.Current.Text); p.Next(); }
        if (p.AtEnd) { p.Diag(open.Line, "unclosed section header"); return EmptySection(name.ToString(), open.Line); }
        p.Next(); // ]
        if (p.AtEnd || !p.Current.IsSymbol("{")) { p.Diag(open.Line, "section header not followed by '{'"); return EmptySection(name.ToString(), open.Line); }
        p.Next(); // {
        var declarations = new List<FlickDeclaration>();
        var threads = new List<FlickThread>();
        string? entry = null;
        while (!p.AtEnd)
        {
            var tok = p.Current;
            if (tok.IsSymbol(";")) { p.Next(); continue; }
            if (tok.IsSymbol("}")) { p.Next(); break; }
            if (tok.IsWord("thread") && p.Peek(1)?.Kind == FlickTokenKind.Identifier
                && p.Peek(2)?.IsSymbol("{") == true) { threads.Add(ParseThread(p)); continue; }
            while (!p.AtEnd && !p.Current.IsSymbol(";") && !p.Current.IsSymbol("}")) p.Next();
            if (!p.AtEnd && p.Current.IsSymbol(";")) p.Next();
        }
        if (p.AtEnd) p.Diag(open.Line, "unterminated section");
        return new FlickSection(name.ToString(), open.Line, declarations, threads, entry);
    }

    private static FlickSection EmptySection(string name, int line) =>
        new(name, line, Array.Empty<FlickDeclaration>(), Array.Empty<FlickThread>(), null);

    private static FlickThread ParseThread(State p)
    {
        var line = p.Current.Line;
        p.Next(); p.Next(); p.Next(); // thread name {
        var body = ParseBlock(p, line);
        return new FlickThread(p.Tokens[p.Index - 1].Text, line, body);
    }

    private static FlickBlock ParseBlock(State p, int openLine)
    {
        var depth = 1;
        while (!p.AtEnd && depth > 0)
        {
            if (p.Current.IsSymbol("{")) depth++;
            else if (p.Current.IsSymbol("}")) depth--;
            p.Next();
        }
        return new FlickBlock(Array.Empty<FlickStatement>());
    }

    internal sealed class State
    {
        public List<FlickToken> Tokens { get; }
        public List<FlickDiagnostic> Diagnostics { get; } = new();
        public int Index;
        public State(List<FlickToken> tokens) => Tokens = tokens;
        public bool AtEnd => Index >= Tokens.Count;
        public FlickToken Current => Tokens[Index];
        public FlickToken? Peek(int offset) => Index + offset < Tokens.Count ? Tokens[Index + offset] : null;
        public void Next() => Index++;
        public void Diag(int line, string message) => Diagnostics.Add(new FlickDiagnostic(line, message));
    }
}
