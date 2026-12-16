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
        var closed = false;
        while (!p.AtEnd)
        {
            var tok = p.Current;
            if (tok.IsSymbol(";")) { p.Next(); continue; }
            if (tok.IsSymbol("}")) { p.Next(); closed = true; break; }
            if (tok.IsWord("thread") && p.Peek(1)?.Kind == FlickTokenKind.Identifier
                && p.Peek(2)?.IsSymbol("{") == true) { threads.Add(ParseThread(p)); continue; }
            var decl = ParseDeclaration(p);
            if (decl is not null)
            {
                declarations.Add(decl);
                if (decl.Type == "entry" && decl.Declarators.Count > 0) entry = decl.Declarators[0].Name;
            }
        }
        if (!closed) p.Diag(open.Line, "unterminated section");
        return new FlickSection(name.ToString(), open.Line, declarations, threads, entry);
    }

    private static FlickSection EmptySection(string name, int line) =>
        new(name, line, Array.Empty<FlickDeclaration>(), Array.Empty<FlickThread>(), null);

    private static FlickDeclaration? ParseDeclaration(State p)
    {
        var line = p.Current.Line;
        var raw = new List<FlickToken>();
        var depth = 0;
        while (!p.AtEnd)
        {
            var t = p.Current;
            if (t.IsSymbol("(") || t.IsSymbol("[")) depth++;
            else if (t.IsSymbol(")") || t.IsSymbol("]")) depth = Math.Max(0, depth - 1);
            if (depth == 0 && t.IsSymbol(";")) { p.Next(); break; }
            if (depth == 0 && t.IsSymbol("}")) { p.Diag(line, "declaration missing ';'"); break; }
            raw.Add(t);
            p.Next();
        }
        if (raw.Count == 0) return null;

        var k = 0;
        var modifiers = new List<string>();
        while (k < raw.Count && raw[k].Kind == FlickTokenKind.Identifier &&
               (raw[k].Text.Equals("critical", StringComparison.OrdinalIgnoreCase) ||
                raw[k].Text.Equals("external", StringComparison.OrdinalIgnoreCase)))
            modifiers.Add(raw[k++].Text.ToLowerInvariant());
        if (k >= raw.Count || raw[k].Kind != FlickTokenKind.Identifier)
        {
            p.Diag(line, "declaration is missing a type name");
            return null;
        }
        var type = raw[k++].Text.ToLowerInvariant();
        string? typeParam = null;
        if (k + 2 < raw.Count && raw[k].IsSymbol("(") &&
            raw[k + 1].Kind == FlickTokenKind.Identifier && raw[k + 2].IsSymbol(")"))
        {
            typeParam = raw[k + 1].Text.ToLowerInvariant();
            k += 3;
        }
        var declarators = new List<FlickDeclarator>();
        var part = new List<FlickToken>();
        var parts = new List<List<FlickToken>>();
        depth = 0;
        for (; k < raw.Count; k++)
        {
            var t = raw[k];
            if (t.IsSymbol("(") || t.IsSymbol("[")) depth++;
            else if (t.IsSymbol(")") || t.IsSymbol("]")) depth = Math.Max(0, depth - 1);
            if (depth == 0 && t.IsSymbol(",")) { parts.Add(part); part = new List<FlickToken>(); }
            else part.Add(t);
        }
        if (part.Count > 0 || parts.Count > 0) parts.Add(part);
        foreach (var item in parts)
        {
            if (item.Count == 0 || item[0].Kind != FlickTokenKind.Identifier)
            {
                p.Diag(line, "declaration has a malformed declarator");
                continue;
            }
            string? init = null;
            if (item.Count > 1 && item[1].IsSymbol("=") && item.Count > 2)
                init = string.Join(" ", item.Skip(2).Select(RenderToken));
            declarators.Add(new FlickDeclarator(item[0].Text, init));
        }
        if (declarators.Count == 0) p.Diag(line, $"declaration '{type}' has no names");
        return new FlickDeclaration(line, modifiers, type, typeParam, declarators);
    }

    private static string RenderToken(FlickToken token) =>
        token.Kind == FlickTokenKind.String
            ? "\"" + token.Text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""
            : token.Text;

    private static FlickThread ParseThread(State p)
    {
        var line = p.Current.Line;
        p.Next(); // thread
        var name = p.Current.Text;
        p.Next(); // name
        p.Next(); // {
        var body = ParseBlock(p, line);
        return new FlickThread(name, line, body);
    }

    private static FlickBlock ParseBlock(State p, int openLine)
    {
        var stmts = new List<FlickStatement>();
        while (!p.AtEnd)
        {
            var tok = p.Current;
            if (tok.IsSymbol(";")) { p.Next(); continue; }
            if (tok.IsSymbol("}")) { p.Next(); return new FlickBlock(stmts); }
            if (tok.IsSymbol("{"))
            {
                p.Next();
                stmts.Add(new FlickStatement(FlickStatementKind.Block, tok.Line,
                    body: ParseBlock(p, tok.Line)));
                continue;
            }
            if (tok.IsSymbol("<<"))
            {
                p.Next();
                var label = new System.Text.StringBuilder();
                while (!p.AtEnd && !p.Current.IsSymbol(">>")) { label.Append(p.Current.Text); p.Next(); }
                if (!p.MatchSymbol(">>")) p.Diag(tok.Line, "unterminated <<label>>");
                stmts.Add(new FlickStatement(FlickStatementKind.Label, tok.Line, label.ToString()));
                continue;
            }
            if (tok.Kind == FlickTokenKind.Identifier && p.Peek(1)?.IsSymbol(":") == true)
            {
                p.Next(); p.Next();
                stmts.Add(new FlickStatement(FlickStatementKind.Label, tok.Line, tok.Text));
                continue;
            }
            if (tok.IsSymbol("\\") || tok.IsSymbol("`"))
            {
                p.Diag(tok.Line, $"stray punctuation '{tok.Text}'");
                p.Next();
                continue;
            }
            if (tok.IsWord("if")) { p.Next(); stmts.Add(ParseIf(p, tok.Line)); continue; }
            if (tok.IsWord("branch")) { p.Next(); stmts.Add(ParseBranch(p, tok.Line)); continue; }
            if (tok.IsWord("else")) { p.Diag(tok.Line, "stray else"); p.Next(); continue; }
            stmts.Add(ParseCommand(p));
        }
        p.Diag(openLine, "unterminated block");
        return new FlickBlock(stmts);
    }

    private static FlickStatement ParseIf(State p, int line)
    {
        var condition = ParseCondition(p, line);
        FlickBlock body;
        if (p.MatchSymbol("{")) body = ParseBlock(p, line);
        else body = ParseSingleBlock(p, line);
        FlickBlock? elseBody = null;
        if (!p.AtEnd && p.Current.IsWord("else"))
        {
            var elseLine = p.Current.Line;
            p.Next();
            if (p.MatchWord("if"))
                elseBody = new FlickBlock(new[] { ParseIf(p, elseLine) });
            else if (p.MatchSymbol("{")) elseBody = ParseBlock(p, elseLine);
            else elseBody = ParseSingleBlock(p, elseLine);
        }
        return new FlickStatement(FlickStatementKind.If, line, operands: condition,
            body: body, elseBody: elseBody);
    }

    private static List<FlickToken> ParseCondition(State p, int line)
    {
        var cond = new List<FlickToken>();
        var depth = 0;
        var justClosed = false;
        while (!p.AtEnd)
        {
            var t = p.Current;
            if (depth == 0)
            {
                if (t.IsSymbol("{")) break;
                if (t.IsWord("then")) { p.Next(); break; }
                if (t.IsSymbol("}")) { p.Diag(line, "if condition hit '}' before body"); break; }
                if (t.Kind == FlickTokenKind.Identifier && p.Peek(1)?.IsSymbol(":") == true) break;
                var continues = t.IsWord("and") || t.IsWord("or") || t.IsSymbol("&&") ||
                    t.IsSymbol("||") || t.IsSymbol(")") || t.IsSymbol("==") || t.IsSymbol("!=") ||
                    t.IsSymbol("<") || t.IsSymbol(">") || t.IsSymbol("<=") || t.IsSymbol(">=") ||
                    t.IsSymbol("+") || t.IsSymbol("-") || t.IsSymbol("*") || t.IsSymbol("/");
                if (justClosed && !continues) break;
            }
            if (t.IsSymbol("(") || t.IsSymbol("[")) depth++;
            else if (t.IsSymbol(")") || t.IsSymbol("]")) depth = Math.Max(0, depth - 1);
            justClosed = depth == 0 && t.IsSymbol(")");
            cond.Add(t);
            p.Next();
        }
        if (cond.Count == 0) p.Diag(line, "if statement is missing a condition");
        return cond;
    }

    private static FlickBlock ParseSingleBlock(State p, int line)
    {
        var stmts = new List<FlickStatement>();
        if (p.AtEnd || p.Current.IsSymbol("}"))
        {
            p.Diag(line, "if statement is missing a body");
            return new FlickBlock(stmts);
        }
        var tok = p.Current;
        if (tok.Kind == FlickTokenKind.Identifier && p.Peek(1)?.IsSymbol(":") == true)
        {
            p.Next(); p.Next();
            stmts.Add(new FlickStatement(FlickStatementKind.Label, tok.Line, tok.Text));
            stmts.Add(ParseOneStatement(p));
            return new FlickBlock(stmts);
        }
        stmts.Add(ParseOneStatement(p));
        return new FlickBlock(stmts);
    }

    private static FlickStatement ParseOneStatement(State p)
    {
        var tok = p.Current;
        if (tok.IsSymbol("{"))
        {
            p.Next();
            return new FlickStatement(FlickStatementKind.Block, tok.Line, body: ParseBlock(p, tok.Line));
        }
        if (tok.IsWord("if")) { p.Next(); return ParseIf(p, tok.Line); }
        if (tok.IsWord("branch")) { p.Next(); return ParseBranch(p, tok.Line); }
        return ParseCommand(p);
    }

    private static FlickStatement ParseBranch(State p, int line)
    {
        string? name = null;
        if (!p.AtEnd && p.Current.Kind == FlickTokenKind.Identifier) { name = p.Current.Text; p.Next(); }
        else p.Diag(line, "branch is missing a name");
        FlickBlock? body = null;
        if (p.MatchSymbol("{")) body = ParseBlock(p, line);
        else if (!p.MatchSymbol(";")) p.Diag(p.AtEnd ? line : p.Current.Line, "branch expects '{' or ';'");
        return new FlickStatement(FlickStatementKind.Branch, line, name, body: body);
    }

    private static FlickStatement ParseCommand(State p)
    {
        var start = p.Current;
        var verb = p.Current.Kind == FlickTokenKind.Identifier ? p.Current.Text : null;
        if (verb is null) p.Diag(start.Line, $"expected command verb, found '{start.Text}'");
        p.Next();
        var operands = new List<FlickToken>();
        FlickBlock? body = null;
        var depth = 0;
        var terminated = false;
        while (!p.AtEnd)
        {
            var t = p.Current;
            if (t.IsSymbol("(") || t.IsSymbol("[")) depth++;
            else if (t.IsSymbol(")") || t.IsSymbol("]")) depth = Math.Max(0, depth - 1);
            if (depth == 0 && t.IsSymbol(";")) { p.Next(); terminated = true; break; }
            if (depth == 0 && t.IsSymbol("}")) break;
            if (depth == 0 && t.IsSymbol("{"))
            {
                p.Next();
                body = ParseBlock(p, t.Line);
                p.MatchSymbol(";");
                terminated = true;
                break;
            }
            operands.Add(t);
            p.Next();
        }
        if (!terminated) p.Diag(start.Line, $"command '{verb ?? start.Text}' is missing ';'");
        return new FlickStatement(FlickStatementKind.Command, start.Line, verb, operands, body);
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
        public bool MatchWord(string word)
        {
            if (AtEnd || !Current.IsWord(word)) return false;
            Next();
            return true;
        }
        public bool MatchSymbol(string symbol)
        {
            if (AtEnd || !Current.IsSymbol(symbol)) return false;
            Next();
            return true;
        }
        public void Diag(int line, string message) => Diagnostics.Add(new FlickDiagnostic(line, message));
    }
}
