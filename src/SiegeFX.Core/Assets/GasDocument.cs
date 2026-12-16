namespace SiegeFX.Core.Assets;

/// <summary>
/// Parsed Dungeon Siege GAS (Gas Attribute Script) document. GAS is the engine's
/// lingua franca for templates, config, and level data: a nested tree of
/// <c>[header]</c> blocks carrying <c>key = value;</c> attribute lines.
///
/// The parser keeps block headers and attribute values as raw text (trimmed of
/// surrounding whitespace). GAS value syntax is permissive — comma tuples, pipe
/// flag lists, hex literals, bare identifiers, quoted strings — so splitting
/// values into structured types is the caller's job. Type tags (<c>b</c>, <c>i</c>,
/// <c>f</c>, <c>s</c>) appearing before an attribute name are extracted into
/// <see cref="GasAttribute.TypeTag"/>.
/// </summary>
public sealed class GasDocument
{
    public IReadOnlyList<GasNode> Roots { get; }

    private GasDocument(IReadOnlyList<GasNode> roots) { Roots = roots; }

    public static GasDocument Load(byte[] bytes)
    {
        var s = (ReadOnlySpan<byte>)bytes;
        if (s.Length >= 2)
        {
            if (s[0] == 0xFF && s[1] == 0xFE)
                throw new InvalidDataException("GAS file has UTF-16 LE BOM; DS1 ships ASCII/UTF-8 only");
            if (s[0] == 0xFE && s[1] == 0xFF)
                throw new InvalidDataException("GAS file has UTF-16 BE BOM; DS1 ships ASCII/UTF-8 only");
        }
        if (s.Length >= 3 && s[0] == 0xEF && s[1] == 0xBB && s[2] == 0xBF) s = s[3..];
        return Parse(DecodeText(s));
    }

    static readonly System.Text.Encoding StrictUtf8 =
        new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Decodes DS1 text (GAS, skrit). Valid UTF-8 reads as UTF-8; anything
    /// else is a code-page file (cp1252 retail, cp1250 Czech/Polish translations)
    /// and reads byte for byte as Latin-1, so each char keeps its byte value: DS1's
    /// bitmap fonts index glyphs 32..255 by that byte, in the font's own code page.</summary>
    public static string DecodeText(ReadOnlySpan<byte> bytes)
    {
        try { return StrictUtf8.GetString(bytes); }
        catch (System.Text.DecoderFallbackException) { return System.Text.Encoding.Latin1.GetString(bytes); }
    }

    public static GasDocument Parse(string text)
    {
        var parser = new Parser(text);
        var roots = parser.ParseContents(closing: '\0');
        return new GasDocument(roots.Children);
    }

    private sealed class Parser
    {
        // Block-nesting depth cap. Real DS1 data tops out around 8 levels; 512 leaves
        // plenty of headroom while making a hostile input that recurses into SO infeasible.
        private const int MaxBlockDepth = 512;

        private readonly string _src;
        private readonly bool _allowEofClose;
        private int _pos;
        private int _line = 1;
        private int _depth;

        public Parser(string src)
        {
            _src = src;
            // DS2 ships multi-line files with a missing final '}'. Keep rejecting a
            // single-line fragment like "[a] { x = 1; " as malformed (DS1 contract).
            _allowEofClose = src.IndexOf('\n') >= 0;
        }

        public BlockContents ParseContents(char closing)
        {
            var children = new List<GasNode>();
            var attrs = new List<GasAttribute>();
            var sawMissingSemicolon = false;

            while (true)
            {
                SkipTrivia();
                if (_pos >= _src.Length)
                {
                    // DS2 ships several files whose final block brace is missing
                    // (mp_background_01.gas ends after its last attribute, emotes.gas and
                    // door_triggered.gas close their last child but not the parent). The
                    // retail engine accepts EOF as an implicit close.
                    if (closing != '\0' && !_allowEofClose)
                        throw Err($"unexpected EOF, expected '{closing}'");
                    break;
                }
                var c = _src[_pos];
                if (c == closing) break;
                // DS2 ships files with stray top-level '}' (often a doubled `}}` after a
                // template); the retail engine ignores them. Only tolerate at top level so
                // a missing ';' inside a block still fails like DS1 expects.
                if (c == '}' && closing == '\0') { _pos++; continue; }

                if (c == '[')
                {
                    var headerLine = _line;
                    var header = ReadBracketedHeader();
                    SkipTrivia();
                    // DS2 repeats a block header before its '{' (`[textures]\n[textures]\n{`).
                    // Consume repeated identical headers but stop on a different one.
                    while (_pos < _src.Length && _src[_pos] == '[')
                    {
                        var savePos = _pos;
                        var saveLine = _line;
                        var next = ReadBracketedHeader();
                        if (next != header)
                        {
                            _pos = savePos;
                            _line = saveLine;
                            break;
                        }
                        SkipTrivia();
                    }
                    // DS1 ships with asset typos between ']' and the body's '{': stray
                    // alphanumerics (`[anim_files]d`) or entire misplaced attribute lines
                    // (`[physics]\n gib_gore_good = true; \n {...}`). The retail game loads
                    // these, so mimic that tolerance: skip any content up to the next '{',
                    // bailing if we'd swallow a sibling '[' or the parent's '}'.
                    var contentStart = _pos;
                    var contentLine = _line;
                    while (_pos < _src.Length && _src[_pos] != '{' && _src[_pos] != '[' && _src[_pos] != '}')
                    {
                        if (_src[_pos] == '\n') _line++;
                        _pos++;
                    }
                    var implicitBrace = false;
                    if (_pos < _src.Length && _src[_pos] == '}')
                    {
                        // DS2's set_definitions.gas drops the '{' after a [*] header but keeps
                        // its attributes and closing '}'; parse them as the block body.
                        implicitBrace = _src[contentStart.._pos].Contains('=');
                    }
                    if (implicitBrace)
                    {
                        _pos = contentStart;
                        _line = contentLine;
                    }
                    else
                    {
                        if (_pos >= _src.Length || _src[_pos] != '{')
                            throw Err($"expected '{{' to open block [{header}] (opened at line {headerLine}, saw '{PeekChar()}')");
                        _pos++;
                    }
                    if (++_depth > MaxBlockDepth)
                        throw Err($"GAS nesting exceeds {MaxBlockDepth} (header [{header}] at line {headerLine})");
                    var body = ParseContents('}');
                    _depth--;
                    if (_pos < _src.Length)
                    {
                        Expect('}', "to close block");
                        if (body.MissingSemicolonBeforeClose && _pos < _src.Length && _src[_pos] == ';')
                            _pos++;
                    }
                    children.Add(new GasNode(header, body.Children, body.Attributes));
                    continue;
                }

                // Attribute line: read the left side up to '=' (no quotes permitted here).
                var leftStart = _pos;
                while (_pos < _src.Length && _src[_pos] != '=' && _src[_pos] != ';'
                       && _src[_pos] != '{' && _src[_pos] != '}' && _src[_pos] != '[' && _src[_pos] != ']')
                {
                    if (_src[_pos] == '\n') _line++;
                    _pos++;
                }
                if (_pos >= _src.Length || _src[_pos] != '=')
                    throw Err($"expected '=' after attribute name (saw '{PeekChar()}')");

                var leftText = _src[leftStart.._pos].Trim();
                _pos++; // consume '='

                var value = ReadValueUntilSemicolon();
                var missingSemicolon = false;
                if (_pos < _src.Length && _src[_pos] == ';')
                {
                    _pos++;
                }
                else if (closing == '}' && _pos < _src.Length && _src[_pos] == '}'
                         && value.TrimEnd().EndsWith("]]", StringComparison.Ordinal))
                {
                    // DS2's effect scripts write `skrit=[[...]]` then `};`: the attribute's
                    // semicolon follows the block's closing brace. Accept it there.
                    missingSemicolon = true;
                }
                else
                {
                    Expect(';', "to terminate attribute");
                }
                if (missingSemicolon) sawMissingSemicolon = true;

                attrs.Add(BuildAttribute(leftText, value));
            }

            return new BlockContents(children, attrs, sawMissingSemicolon);
        }

        private GasAttribute BuildAttribute(string leftText, string value)
        {
            // Type tag is a single lowercase letter followed by whitespace, then the key.
            // DS1 uses b/i/f/s (bool/int/float/string) + x (hex uint) + d (double); being
            // permissive costs nothing since real attribute names never start with a single
            // lowercase letter + whitespace.
            string? tag = null;
            var name = leftText;
            if (leftText.Length >= 3)
            {
                var t = leftText[0];
                if (t >= 'a' && t <= 'z' && char.IsWhiteSpace(leftText[1]))
                {
                    tag = t.ToString();
                    name = leftText[1..].TrimStart();
                }
            }
            return new GasAttribute(name, tag, value.Trim());
        }

        private string ReadBracketedHeader()
        {
            _pos++; // consume '['
            var start = _pos;
            while (_pos < _src.Length && _src[_pos] != ']')
            {
                if (_src[_pos] == '\n') _line++;
                _pos++;
            }
            if (_pos >= _src.Length) throw Err("unterminated block header (missing ']')");
            var header = _src[start.._pos].Trim();
            _pos++; // consume ']'
            return header;
        }

        /// <summary>
        /// Reads an attribute value up to (but not including) a ';' that is outside a quoted
        /// string or a <c>[[ ... ]]</c> script literal. Backslashes are NOT escape sequences in GAS
        /// — they're literal path separators — so quoted strings are strictly delimited by
        /// the next '"'. The <c>[[ ... ]]</c> form is used for effect scripts (see
        /// /world/global/effects/*.gas) and carries its own mini-DSL with its own semicolons
        /// and braces that must not terminate the outer attribute.
        /// </summary>
        private string ReadValueUntilSemicolon()
        {
            var start = _pos;
            var startLine = _line;
            var value = ReadValueUntilSemicolon(strayQuotes: false);
            if (value is not null) return value;
            // A stray quote (the Czech translation's `"...na obrazovce"";`) leaves
            // a string open to EOF. DS1 reads past it; retry with a quote after a
            // closed string read as a plain character until the line ends, which
            // only changes values that failed above.
            _pos = start;
            _line = startLine;
            return ReadValueUntilSemicolon(strayQuotes: true)
                ?? throw Err("unterminated attribute value (missing ';')");
        }

        private string? ReadValueUntilSemicolon(bool strayQuotes)
        {
            var start = _pos;
            var inQuote = false;
            var closedOnLine = false;
            while (_pos < _src.Length)
            {
                var c = _src[_pos];
                if (c == '"' && !(strayQuotes && closedOnLine))
                {
                    inQuote = !inQuote;
                    closedOnLine = !inQuote;
                    _pos++;
                    continue;
                }
                if (c == '\n') closedOnLine = false;
                if (!inQuote && c == '[' && _pos + 1 < _src.Length && _src[_pos + 1] == '[')
                {
                    _pos += 2;
                    // Scan to the next `]]` literally — no quote tracking. DS1's
                    // character_select.gas authors `excluded_chars = [["<>:/\|?*.%;]];`
                    // where the leading `"` opens a quote that never closes inside the
                    // script literal; tracking quotes inside [[...]] would let that lone
                    // `"` swallow the rest of the file. Shipped effect-script bodies in
                    // /world/global/effects/ never put `]]` inside a quoted string, so
                    // a literal scan is both correct and the simplest model.
                    while (_pos + 1 < _src.Length && !(_src[_pos] == ']' && _src[_pos + 1] == ']'))
                    {
                        if (_src[_pos] == '\n') _line++;
                        _pos++;
                    }
                    if (_pos + 1 >= _src.Length) throw Err("unterminated [[...]] script literal");
                    _pos += 2;
                    // DS2 ends script-literal attributes with `]]\n};` (semicolon after the
                    // block close). Stop the value at the literal so the block can close.
                    var p = _pos;
                    while (p < _src.Length && (_src[p] == ' ' || _src[p] == '\t'
                           || _src[p] == '\r' || _src[p] == '\n')) p++;
                    if (p < _src.Length && _src[p] == '}')
                    {
                        while (_pos < p)
                        {
                            if (_src[_pos] == '\n') _line++;
                            _pos++;
                        }
                        return _src[start.._pos];
                    }
                    continue;
                }
                if (!inQuote && c == ';') break;
                if (c == '\n') _line++;
                _pos++;
            }
            if (_pos >= _src.Length) return null;
            return _src[start.._pos];
        }

        private void SkipTrivia()
        {
            while (_pos < _src.Length)
            {
                var c = _src[_pos];
                if (c == ' ' || c == '\t' || c == '\r') { _pos++; continue; }
                if (c == '\n') { _line++; _pos++; continue; }
                if (c == '/' && _pos + 1 < _src.Length)
                {
                    if (_src[_pos + 1] == '/')
                    {
                        _pos += 2;
                        while (_pos < _src.Length && _src[_pos] != '\n') _pos++;
                        continue;
                    }
                    if (_src[_pos + 1] == '*')
                    {
                        _pos += 2;
                        while (_pos + 1 < _src.Length && !(_src[_pos] == '*' && _src[_pos + 1] == '/'))
                        {
                            if (_src[_pos] == '\n') _line++;
                            _pos++;
                        }
                        if (_pos + 1 >= _src.Length) throw Err("unterminated block comment");
                        _pos += 2;
                        continue;
                    }
                }
                break;
            }
        }

        private void Expect(char c, string ctx)
        {
            if (_pos >= _src.Length || _src[_pos] != c)
                throw Err($"expected '{c}' {ctx} (saw '{PeekChar()}')");
            _pos++;
        }

        private string PeekChar() =>
            _pos < _src.Length ? _src[_pos].ToString() : "<EOF>";

        private InvalidDataException Err(string msg) =>
            new($"GAS parse error at line {_line} (pos {_pos}): {msg}");
    }

    private readonly record struct BlockContents(
        List<GasNode> Children, List<GasAttribute> Attributes, bool MissingSemicolonBeforeClose);
}

/// <summary>A parsed block: header text, ordered child blocks, ordered attributes.</summary>
public sealed class GasNode
{
    public string Header { get; }
    public IReadOnlyList<GasNode> Children { get; }
    public IReadOnlyList<GasAttribute> Attributes { get; }

    internal GasNode(string header, IReadOnlyList<GasNode> children, IReadOnlyList<GasAttribute> attributes)
    {
        Header = header;
        Children = children;
        Attributes = attributes;
    }
}

/// <summary>An attribute line. <paramref name="Value"/> is the raw text between '=' and ';',
/// trimmed. Commas, pipes, quoted strings are preserved verbatim for the caller to split.</summary>
public readonly record struct GasAttribute(string Name, string? TypeTag, string Value);
