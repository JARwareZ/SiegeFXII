namespace SiegeFX.Core.Assets;

/// <summary>Lexical kind of a token inside a DS2 <c>.flick</c> text sequence script.</summary>
public enum FlickTokenKind { Identifier, Number, String, Symbol }

/// <summary>One lexed token with its 1-based source line. For strings,
/// <see cref="Text"/> is the unquoted body (DS2 flick files use no escapes).</summary>
public readonly record struct FlickToken(FlickTokenKind Kind, string Text, int Line)
{
    public bool IsWord(string word) =>
        Kind == FlickTokenKind.Identifier && Text.Equals(word, StringComparison.OrdinalIgnoreCase);

    public bool IsSymbol(string symbol) =>
        Kind == FlickTokenKind.Symbol && Text == symbol;
}

/// <summary>Recoverable parser finding. Shipped DS2 flick files contain a few
/// authoring slips (notably extra <c>}</c> after a section close) that the
/// original loader tolerates; the parser records them here instead of failing.</summary>
public sealed record FlickDiagnostic(int Line, string Message);

/// <summary>A single comma-separated name in a section declaration. Role
/// declarators may carry a hex SCID/entity binding initializer
/// (<c>name = 0x208004C3</c>); effect/string/float declarators carry their
/// default literal. <see cref="Initializer"/> is rendered back to source form.</summary>
public sealed record FlickDeclarator(string Name, string? Initializer);

/// <summary>One section-level declaration: optional <c>critical</c>/<c>external</c>
/// modifier, a type (<c>role</c>, <c>point</c>, <c>effect</c>, <c>event</c>,
/// <c>string</c>, <c>float</c>, <c>int</c>, <c>entry</c>), an optional role
/// category in parentheses (<c>actor</c>/<c>prop</c>/<c>camera</c>), and the
/// declarator list. <see cref="Type"/> and <see cref="Modifiers"/> are lowercase.</summary>
public sealed class FlickDeclaration
{
    public int Line { get; }
    public IReadOnlyList<string> Modifiers { get; }
    public string Type { get; }
    public string? TypeParameter { get; }
    public IReadOnlyList<FlickDeclarator> Declarators { get; }

    public bool IsCritical => Modifiers.Contains("critical");
    public bool IsExternal => Modifiers.Contains("external");
    public IEnumerable<string> Names => Declarators.Select(d => d.Name);

    public FlickDeclaration(int line, IReadOnlyList<string> modifiers, string type,
        string? typeParameter, IReadOnlyList<FlickDeclarator> declarators)
    {
        Line = line;
        Modifiers = modifiers;
        Type = type;
        TypeParameter = typeParameter;
        Declarators = declarators;
    }
}

/// <summary>Statement shapes in a flick thread. Commands are generic
/// <c>Verb arg...;</c> statements (verb kept as written, operands include the
/// comma/bracket/paren tokens so a future interpreter can bind named
/// arguments such as <c>[inPoint]</c>). <see cref="Command"/> may carry a
/// trailing inline block (<c>Run thread { ... }</c>). <see cref="If"/> stores
/// its condition tokens in <see cref="Operands"/>, then-block in
/// <see cref="Body"/> and optional else-block in <see cref="ElseBody"/>.</summary>
public enum FlickStatementKind { Label, Command, Branch, If, Block }

public sealed class FlickBlock
{
    public IReadOnlyList<FlickStatement> Statements { get; }
    public FlickBlock(IReadOnlyList<FlickStatement> statements) => Statements = statements;
}

public sealed class FlickStatement
{
    public FlickStatementKind Kind { get; }
    public int Line { get; }
    /// <summary>Label or branch name, or the command verb as written.</summary>
    public string? Name { get; }
    public IReadOnlyList<FlickToken> Operands { get; }
    public FlickBlock? Body { get; }
    public FlickBlock? ElseBody { get; }

    public FlickStatement(FlickStatementKind kind, int line, string? name = null,
        IReadOnlyList<FlickToken>? operands = null, FlickBlock? body = null,
        FlickBlock? elseBody = null)
    {
        Kind = kind;
        Line = line;
        Name = name;
        Operands = operands ?? Array.Empty<FlickToken>();
        Body = body;
        ElseBody = elseBody;
    }
}

public sealed class FlickThread
{
    public string Name { get; }
    public int Line { get; }
    public FlickBlock Body { get; }

    public FlickThread(string name, int line, FlickBlock body)
    {
        Name = name;
        Line = line;
        Body = body;
    }
}
