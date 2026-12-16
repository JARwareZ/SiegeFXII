namespace SiegeFX.Core.Assets;

/// <summary>One <c>[name] { ... }</c> block in a flick script.</summary>
public sealed class FlickSection
{
    public string Name { get; }
    public int Line { get; }
    public IReadOnlyList<FlickDeclaration> Declarations { get; }
    public IReadOnlyList<FlickThread> Threads { get; }
    public string? Entry { get; }
    public IEnumerable<string> RoleNames => Declarations
        .Where(d => d.Type == "role").SelectMany(d => d.Names);
    public FlickSection(string name, int line, IReadOnlyList<FlickDeclaration> declarations,
        IReadOnlyList<FlickThread> threads, string? entry)
    {
        Name = name;
        Line = line;
        Declarations = declarations;
        Threads = threads;
        Entry = entry;
    }
    public FlickThread? FindThread(string name) =>
        Threads.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A decoded DS2 <c>.flick</c> sequence script; shipped authoring
/// slips (such as extra closing braces) are listed in Diagnostics.</summary>
public sealed class FlickDocument
{
    public string Source { get; }
    public IReadOnlyList<FlickSection> Sections { get; }
    public IReadOnlyList<FlickDiagnostic> Diagnostics { get; }
    public bool HasDiagnostics => Diagnostics.Count > 0;
    internal FlickDocument(string source, IReadOnlyList<FlickSection> sections,
        IReadOnlyList<FlickDiagnostic> diagnostics)
    {
        Source = source;
        Sections = sections;
        Diagnostics = diagnostics;
    }

    public FlickSection? FindSection(string name) =>
        Sections.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    public static FlickDocument Load(byte[] data) => Parse(FlickLexer.Decode(data));
    public static FlickDocument Parse(string source) => FlickParser.ParseDocument(source);
}
