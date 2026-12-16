using System.Text;

namespace SiegeFX.Core.Assets;

/// <summary>Text decoding and tokenizer for DS2 <c>.flick</c> scripts.
/// Files are ASCII/UTF-8 except 29 CP1252 scripts, so strict UTF-8 is tried
/// first and falls back to CP1252. Comments are <c>//</c> and
/// <c>/* ... */</c>; strings are double-quoted with backslash escapes.</summary>
public static class FlickLexer
{
    public static string Decode(byte[] data)
    {
        try { return new UTF8Encoding(false, true).GetString(data); }
        catch (DecoderFallbackException) { return DecodeCp1252(data); }
    }

    private static string DecodeCp1252(byte[] data)
    {
        var chars = new char[data.Length];
        for (var i = 0; i < data.Length; i++) chars[i] = MapCp1252(data[i]);
        return new string(chars);
    }

    private static char MapCp1252(byte b) => b switch
    {
        0x80 => '\u20AC', 0x82 => '\u201A', 0x83 => '\u0192', 0x84 => '\u201E',
        0x85 => '\u2026', 0x86 => '\u2020', 0x87 => '\u2021', 0x88 => '\u02C6',
        0x89 => '\u2030', 0x8A => '\u0160', 0x8B => '\u2039', 0x8C => '\u0152',
        0x8E => '\u017D', 0x91 => '\u2018', 0x92 => '\u2019', 0x93 => '\u201C',
        0x94 => '\u201D', 0x95 => '\u2022', 0x96 => '\u2013', 0x97 => '\u2014',
        0x98 => '\u02DC', 0x99 => '\u2122', 0x9A => '\u0161', 0x9B => '\u203A',
        0x9C => '\u0153', 0x9E => '\u017E', 0x9F => '\u0178',
        _ => (char)b,
    };

    public static List<FlickToken> Lex(string source)
    {
        var tokens = new List<FlickToken>();
        var i = 0;
        var line = 1;
        var n = source.Length;
        while (i < n)
        {
            var c = source[i];
            if (c == '\n') { line++; i++; continue; }
            if (c is ' ' or '\t' or '\r') { i++; continue; }
            if (c == '/' && i + 1 < n && source[i + 1] == '/')
            {
                i += 2;
                while (i < n && source[i] != '\n') i++;
                continue;
            }
            if (c == '/' && i + 1 < n && source[i + 1] == '*')
            {
                var startLine = line;
                i += 2;
                var closed = false;
                while (i < n)
                {
                    if (source[i] == '\n') line++;
                    if (source[i] == '*' && i + 1 < n && source[i + 1] == '/')
                    {
                        i += 2;
                        closed = true;
                        break;
                    }
                    i++;
                }
                if (!closed)
                    throw new InvalidDataException($"flick: unterminated block comment at line {startLine}");
                continue;
            }

            if (c == '"')
            {
                var startLine = line;
                i++;
                var text = new StringBuilder();
                while (i < n && source[i] != '"')
                {
                    if (source[i] == '\n')
                        throw new InvalidDataException($"flick: newline in string at line {startLine}");
                    if (source[i] == '\\' && i + 1 < n) { text.Append(source[i + 1]); i += 2; }
                    else text.Append(source[i++]);
                }
                if (i >= n)
                    throw new InvalidDataException($"flick: unterminated string at line {startLine}");
                i++;
                tokens.Add(new FlickToken(FlickTokenKind.String, text.ToString(), startLine));
                continue;
            }

            if (char.IsAsciiLetter(c) || c == '_')
            {
                var start = i++;
                while (i < n && (char.IsAsciiLetterOrDigit(source[i]) || source[i] is '_' or '@' or '$' or '`')) i++;
                tokens.Add(new FlickToken(FlickTokenKind.Identifier, source[start..i], line));
                continue;
            }

            if (char.IsAsciiDigit(c) || ((c == '-' || c == '.') && i + 1 < n && char.IsAsciiDigit(source[i + 1])))
            {
                var start = i;
                if (source[i] == '0' && i + 1 < n && source[i + 1] is 'x' or 'X')
                {
                    i += 2;
                    while (i < n && Uri.IsHexDigit(source[i])) i++;
                }
                else {
                    if (source[i] is '-' or '.') i++;
                    while (i < n && char.IsAsciiDigit(source[i])) i++;
                    if (i < n && source[i] == '.')
                    {
                        i++;
                        while (i < n && char.IsAsciiDigit(source[i])) i++;
                    }
                    if (i < n && source[i] is 'e' or 'E')
                    {
                        var save = i++;
                        if (i < n && source[i] is '+' or '-') i++;
                        var digits = i;
                        while (i < n && char.IsAsciiDigit(source[i])) i++;
                        if (i == digits) i = save;
                    }
                }
                tokens.Add(new FlickToken(FlickTokenKind.Number, source[start..i], line));
                continue;
            }

            if (i + 1 < n)
            {
                var pair = source.Substring(i, 2);
                if (pair is "<<" or ">>" or "<=" or ">=" or "==" or "!=" or "&&" or "||")
                {
                    tokens.Add(new FlickToken(FlickTokenKind.Symbol, pair, line));
                    i += 2;
                    continue;
                }
            }
            tokens.Add(new FlickToken(FlickTokenKind.Symbol, c.ToString(), line));
            i++;
        }
        return tokens;
    }
}
