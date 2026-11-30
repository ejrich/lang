using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace ol;

public static class Lexer
{
    private static readonly FrozenDictionary<string, (TokenType type, string keyword)>.AlternateLookup<ReadOnlySpan<char>> _reservedTokens = new Dictionary<string, (TokenType type, string keyword)>
    {
        {"return", (TokenType.Return, "return")},
        {"true", (TokenType.Boolean, "true")},
        {"false", (TokenType.Boolean, "false")},
        {"if", (TokenType.If, "if")},
        {"else", (TokenType.Else, "else")},
        {"while", (TokenType.While, "while")},
        {"each", (TokenType.Each, "each")},
        {"in", (TokenType.In, "in")},
        {"out", (TokenType.Out, "out")},
        {"struct", (TokenType.Struct, "struct")},
        {"enum", (TokenType.Enum, "enum")},
        {"union", (TokenType.Union, "union")},
        {"interface", (TokenType.Interface, "interface")},
        {"null", (TokenType.Null, "null")},
        {"cast", (TokenType.Cast, "cast")},
        {"operator", (TokenType.Operator, "operator")},
        {"break", (TokenType.Break, "break")},
        {"continue", (TokenType.Continue, "continue")},
        {"asm", (TokenType.Asm, "asm")},
        {"switch", (TokenType.Switch, "switch")},
        {"case", (TokenType.Case, "case")},
        {"default", (TokenType.Default, "default")},
        {"defer", (TokenType.Defer, "defer")},
    }.ToFrozenDictionary().GetAlternateLookup<ReadOnlySpan<char>>();

    private static readonly ConcurrentDictionary<char, string> _characterStrings = new();

    private static readonly SearchValues<char> _whitespaceChars = SearchValues.Create(" \t\r");
    private static readonly SearchValues<char> _stringChars = SearchValues.Create("\"\\\n");
    private static readonly SearchValues<char> _identifierTerminators = SearchValues.Create(" \t\r\n()[]{}!&|^+-*/\\%=:;\"'<>,.#");
    private static readonly SearchValues<char> _asciiDigits = SearchValues.Create("0123456789");
    private static readonly SearchValues<char> _asciiHexDigits = SearchValues.Create("0123456789ABCDEFabcdef");

    public static List<Token> LoadFileTokens(string filePath, int fileIndex)
    {
        var fileText = File.ReadAllText(filePath);

        var tokens = new List<Token>(fileText.Length / 5);
        ParseTokens(fileText, fileIndex, tokens);

        return tokens;
    }

    public static void ParseTokens(ReadOnlySpan<char> fileText, int fileIndex, List<Token> tokens, uint line = 1)
    {
        var stringCache = new HashSet<string>().GetAlternateLookup<ReadOnlySpan<char>>();
        StringBuilder stringBuilder = null;

        Token token;
        var lineStart = 0;

        for (var i = 0; i < fileText.Length; i++)
        {
            var character = fileText[i];

            switch (character)
            {
                case '\n':
                    line++;
                    lineStart = i + 1;
                    continue;
                case ' ':
                case '\r':
                case '\t':
                {
                    if (i + 1 < fileText.Length && fileText[i + 1] is ' ' or '\t' or '\r')
                    {
                        var nonWhitespace = fileText.Slice(i + 2).IndexOfAnyExcept(_whitespaceChars);
                        i = nonWhitespace >= 0 ? i + 1 + nonWhitespace : fileText.Length - 1;
                    }
                    continue;
                }
                // Handle possible comments
                case '/':
                {
                    character = fileText[i+1];
                    if (character == '/')
                    {
                        var newlineIndex = fileText.Slice(i + 2).IndexOf('\n');
                        if (newlineIndex >= 0)
                        {
                            i += 2 + newlineIndex;
                            line++;
                            lineStart = i + 1;
                        }
                        else
                        {
                            i = fileText.Length;
                        }
                        continue;
                    }
                    else if (character == '*')
                    {
                        SkipBlockComment(fileText, ref i, ref line, ref lineStart);
                        continue;
                    }

                    token = new Token
                    {
                        Type = TokenType.ForwardSlash,
                        Value = "/",
                        Line = line,
                        Column = (uint)(i - lineStart + 1)
                    };
                    break;
                }
                // Handle literals
                case '"':
                {
                    if (!ParseStringLiteral(fileText, fileIndex, ref i, ref line, ref lineStart, ref stringBuilder, out token))
                    {
                        continue;
                    }
                    break;
                }
                // Handle characters
                case '\'':
                {
                    if (!ParseCharacterLiteral(fileText, fileIndex, ref i, line, lineStart, out token))
                    {
                        continue;
                    }
                    break;
                }
                // Handle ranges and varargs
                case '.':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '.')
                    {
                        if (fileText[i+2] == '.')
                        {
                            token.Type = TokenType.VarArgs;
                            token.Value = "...";
                            i += 2;
                        }
                        else
                        {
                            token.Type = TokenType.Range;
                            token.Value = "..";
                            i++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.Period;
                        token.Value = ".";
                    }
                    break;
                }
                case '!':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '=')
                    {
                        token.Type = TokenType.NotEqual;
                        token.Value = "!=";
                        i++;
                    }
                    else
                    {
                        token.Type = TokenType.Not;
                        token.Value = "!";
                    }
                    break;
                }
                case '&':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '&')
                    {
                        token.Type = TokenType.And;
                        token.Value = "&&";
                        i++;
                    }
                    else
                    {
                        token.Type = TokenType.Ampersand;
                        token.Value = "&";
                    }
                    break;
                }
                case '|':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '|')
                    {
                        token.Type = TokenType.Or;
                        token.Value = "||";
                        i++;
                    }
                    else
                    {
                        token.Type = TokenType.Pipe;
                        token.Value = "|";
                    }
                    break;
                }
                case '+':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '+')
                    {
                        token.Type = TokenType.Increment;
                        token.Value = "++";
                        i++;
                    }
                    else
                    {
                        token.Type = TokenType.Plus;
                        token.Value = "+";
                    }
                    break;
                }
                case '-':
                {
                    character = fileText[i+1];
                    if (character == '-')
                    {
                        token = new Token
                        {
                            Type = TokenType.Decrement,
                            Value = "--",
                            Line = line,
                            Column = (uint)(i - lineStart + 1)
                        };
                        i++;
                    }
                    else if (char.IsAsciiDigit(character))
                    {
                        token = ParseNumber(fileText, ref i, ref line, ref lineStart, isNegative: true);
                    }
                    else
                    {
                        token = new Token
                        {
                            Type = TokenType.Minus,
                            Value = "-",
                            Line = line,
                            Column = (uint)(i - lineStart + 1)
                        };
                    }
                    break;
                }
                case '=':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    if (fileText[i+1] == '=')
                    {
                        token.Type = TokenType.Equality;
                        token.Value = "==";
                        i++;
                    }
                    else
                    {
                        token.Type = TokenType.Equals;
                        token.Value = "=";
                    }
                    break;
                }
                case '<':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    character = fileText[i+1];
                    if (character == '=')
                    {
                        token.Type = TokenType.LessThanEqual;
                        token.Value = "<=";
                        i++;
                    }
                    else if (character == '<')
                    {
                        if (fileText[i+2] == '<')
                        {
                            token.Type = TokenType.RotateLeft;
                            token.Value = "<<<";
                            i += 2;
                        }
                        else
                        {
                            token.Type = TokenType.ShiftLeft;
                            token.Value = "<<";
                            i++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.LessThan;
                        token.Value = "<";
                    }
                    break;
                }
                case '>':
                {
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    character = fileText[i+1];
                    if (character == '=')
                    {
                        token.Type = TokenType.GreaterThanEqual;
                        token.Value = ">=";
                        i++;
                    }
                    else if (character == '>')
                    {
                        if (fileText[i+2] == '>')
                        {
                            token.Type = TokenType.RotateRight;
                            token.Value = ">>>";
                            i += 2;
                        }
                        else
                        {
                            token.Type = TokenType.ShiftRight;
                            token.Value = ">>";
                            i++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.GreaterThan;
                        token.Value = ">";
                    }
                    break;
                }
                case '(':
                case ')':
                case '[':
                case ']':
                case '{':
                case '}':
                case '^':
                case '*':
                case '%':
                case ':':
                case ';':
                case ',':
                case '#':
                {
                    token = new Token
                    {
                        Type = (TokenType)character,
                        Value = character switch
                        {
                            '(' => "(",
                            ')' => ")",
                            '[' => "[",
                            ']' => "]",
                            '{' => "{",
                            '}' => "}",
                            '^' => "^",
                            '*' => "*",
                            '%' => "%",
                            ':' => ":",
                            ';' => ";",
                            ',' => ",",
                            '#' => "#",
                            _   => null
                        },
                        Line = line,
                        Column = (uint)(i - lineStart + 1)
                    };
                    break;
                }
                // Handle numbers
                case >= '0' and <= '9':
                {
                    token = ParseNumber(fileText, ref i, ref line, ref lineStart, isNegative: false);
                    break;
                }
                // Handle other characters
                default:
                {
                    var startIndex = i;
                    token = new Token {Line = line, Column = (uint)(i - lineStart + 1)};

                    var end = fileText.Slice(i + 1).IndexOfAny(_identifierTerminators);
                    ReadOnlySpan<char> value;
                    if (end < 0)
                    {
                        value = fileText.Slice(startIndex);
                        i = fileText.Length - 1;
                    }
                    else
                    {
                        value = fileText.Slice(startIndex, end + 1);
                        var termIndex = startIndex + end + 1;
                        var termChar = fileText[termIndex];
                        if (termChar == '\n')
                        {
                            i = termIndex;
                            line++;
                            lineStart = i + 1;
                        }
                        else if (termChar == ' ' || termChar == '\r' || termChar == '\t')
                        {
                            i = termIndex;
                        }
                        else
                        {
                            i = startIndex + end;
                        }
                    }

                    if (_reservedTokens.TryGetValue(value, out var reservedToken))
                    {
                        token.Type = reservedToken.type;
                        token.Value = reservedToken.keyword;
                    }
                    else if (stringCache.TryGetValue(value, out var cachedString))
                    {
                        token.Value = cachedString;
                    }
                    else
                    {
                        token.Value = value.ToString();
                        stringCache.Set.Add(token.Value);
                    }
                    break;
                }
            }

            tokens.Add(token);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SkipBlockComment(ReadOnlySpan<char> fileText, ref int i, ref uint line, ref int lineStart)
    {
        var start = i + 2;
        var end = fileText.Slice(start).IndexOf("*/");
        if (end < 0)
        {
            i = fileText.Length;
            return;
        }

        var commentBody = fileText.Slice(start, end);
        var newlines = commentBody.Count('\n');
        if (newlines > 0)
        {
            line += (uint)newlines;
            lineStart = start + commentBody.LastIndexOf('\n') + 1;
        }

        i = start + end + 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ParseStringLiteral(
        ReadOnlySpan<char> fileText,
        int fileIndex,
        ref int i,
        ref uint line,
        ref int lineStart,
        ref StringBuilder stringBuilder,
        out Token token)
    {
        token = new Token
        {
            Type = TokenType.Literal,
            Line = line,
            Column = (uint)(i - lineStart + 1)
        };

        // Handle multi-line literals
        if (i + 2 < fileText.Length && fileText[i + 1] == '"' && fileText[i + 2] == '"')
        {
            return ParseMultiLineStringLiteral(fileText, fileIndex, ref i, ref line, ref lineStart, ref token);
        }

        var error = false;
        var startIndex = i + 1;
        var chunkStart = startIndex;
        var hasEscapes = false;
        var pos = startIndex;

        while (pos < fileText.Length)
        {
            var next = fileText.Slice(pos).IndexOfAny(_stringChars);
            if (next < 0)
            {
                break;
            }

            pos += next;
            var character = fileText[pos];

            if (character == '"')
            {
                if (!hasEscapes)
                {
                    token.Value = pos == startIndex ? string.Empty : fileText.Slice(startIndex, pos - startIndex).ToString();
                }
                else
                {
                    if (pos > chunkStart)
                    {
                        stringBuilder.Append(fileText.Slice(chunkStart, pos - chunkStart));
                    }
                    token.Value = stringBuilder.ToString();
                }

                if (error)
                {
                    ErrorReporter.Report($"Unexpected token '{token.Value}'", fileIndex, token);
                }

                i = pos;
                return true;
            }

            if (!hasEscapes)
            {
                hasEscapes = true;
                if (stringBuilder == null)
                {
                    stringBuilder = new StringBuilder();
                }
                else
                {
                    stringBuilder.Clear();
                }
            }

            if (pos > chunkStart)
            {
                stringBuilder.Append(fileText.Slice(chunkStart, pos - chunkStart));
            }

            if (character == '\n')
            {
                line++;
                lineStart = pos + 1;
                pos++;
            }
            else
            {
                pos++;
                if (pos < fileText.Length)
                {
                    character = fileText[pos];
                    pos++;

                    if (character == '\n')
                    {
                        line++;
                        lineStart = pos;
                        error = true;
                    }
                    else if (IsEscapableCharacter(character, out var escapedCharacter))
                    {
                        stringBuilder.Append(escapedCharacter);
                    }
                    else
                    {
                        error = true;
                        stringBuilder.Append(character);
                    }
                }
            }

            chunkStart = pos;
        }

        i = fileText.Length - 1;
        ErrorReporter.Report($"String literal not closed by '\"'", fileIndex, token);
        return false;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ParseMultiLineStringLiteral(
        ReadOnlySpan<char> fileText,
        int fileIndex,
        ref int i,
        ref uint line,
        ref int lineStart,
        ref Token token)
    {
        var startIndex = i + 3;
        var end = fileText.Slice(startIndex).IndexOf("\"\"\"");
        if (end < 0)
        {
            i = fileText.Length - 1;
            ErrorReporter.Report($"Multi-line string literal not closed by '\"\"\"'", fileIndex, token);
            return false;
        }

        var content = fileText.Slice(startIndex, end);
        var newlines = content.Count('\n');
        if (newlines > 0)
        {
            line += (uint)newlines;
            lineStart = startIndex + content.LastIndexOf('\n') + 1;
        }

        token.Value = content.Length == 0 ? string.Empty : content.ToString();
        i = startIndex + end + 2;
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ParseCharacterLiteral(
        ReadOnlySpan<char> fileText,
        int fileIndex,
        ref int i,
        uint line,
        int lineStart,
        out Token token)
    {
        var startColumn = (uint)(i - lineStart + 1);
        var character = fileText[++i];
        var hasToken = false;
        token = default;

        if (character == '\\')
        {
            character = fileText[++i];
            if (IsEscapableCharacter(character, out var escapedCharacter))
            {
                token = new Token
                {
                    Type = TokenType.Character,
                    Value = escapedCharacter,
                    Line = line,
                    Column = startColumn
                };
                hasToken = true;
            }
            else
            {
                ErrorReporter.Report($"Unknown escaped character '\\{character}'", fileIndex, line, startColumn);
            }
        }
        else
        {
            if (!_characterStrings.TryGetValue(character, out var characterString))
            {
                characterString = _characterStrings[character] = character.ToString();
            }
            token = new Token
            {
                Type = TokenType.Character,
                Value = characterString,
                Line = line,
                Column = (uint)(i - lineStart + 1)
            };
            hasToken = true;
        }

        character = fileText[i+1];
        if (character == '\'')
        {
            i++;
        }
        else
        {
            ErrorReporter.Report("Expected a single digit character", fileIndex, line, (uint)(i - lineStart + 1));
        }

        return hasToken;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Token ParseNumber(
        ReadOnlySpan<char> fileText,
        ref int i,
        ref uint line,
        ref int lineStart,
        bool isNegative)
    {
        var startIndex = i;
        var token = new Token
        {
            Type = TokenType.Number,
            Line = line,
            Column = (uint)(i - lineStart + 1)
        };

        if (isNegative)
        {
            i++;
        }
        else if (fileText[i] == '0' && i + 1 < fileText.Length && fileText[i + 1] == 'x')
        {
            token.Flags = TokenFlags.HexNumber;
            var hexStart = i + 2;
            var nonHex = fileText.Slice(hexStart).IndexOfAnyExcept(_asciiHexDigits);
            i = nonHex >= 0 ? hexStart + nonHex - 1 : fileText.Length - 1;

            token.Value = fileText.Slice(startIndex, i - startIndex + 1).ToString();
            ConsumeTrailingWhitespace(fileText, ref i, ref line, ref lineStart);
            return token;
        }

        if (i + 1 < fileText.Length && char.IsAsciiDigit(fileText[i + 1]))
        {
            var nonDigit = fileText.Slice(i + 2).IndexOfAnyExcept(_asciiDigits);
            i = nonDigit >= 0 ? i + 1 + nonDigit : fileText.Length - 1;
        }

        if (i + 1 < fileText.Length && fileText[i + 1] == '.' && (i + 2 >= fileText.Length || fileText[i + 2] != '.'))
        {
            token.Flags = TokenFlags.Float;
            i++;
            if (i + 1 < fileText.Length && char.IsAsciiDigit(fileText[i + 1]))
            {
                var nonDigit = fileText.Slice(i + 2).IndexOfAnyExcept(_asciiDigits);
                i = nonDigit >= 0 ? i + 1 + nonDigit : fileText.Length - 1;
            }
        }

        token.Value = fileText.Slice(startIndex, i - startIndex + 1).ToString();
        ConsumeTrailingWhitespace(fileText, ref i, ref line, ref lineStart);
        return token;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ConsumeTrailingWhitespace(ReadOnlySpan<char> fileText, ref int i, ref uint line, ref int lineStart)
    {
        if (i + 1 < fileText.Length)
        {
            var next = fileText[i + 1];
            if (next is ' ' or '\r' or '\t')
            {
                i++;
                if (i + 1 < fileText.Length && fileText[i + 1] is ' ' or '\t' or '\r')
                {
                    var nonWhitespace = fileText.Slice(i + 2).IndexOfAnyExcept(_whitespaceChars);
                    i = nonWhitespace >= 0 ? i + 1 + nonWhitespace : fileText.Length - 1;
                }
            }
            else if (next == '\n')
            {
                i++;
                line++;
                lineStart = i + 1;
            }
        }
    }

    private static bool IsEscapableCharacter(char character, out string value)
    {
        value = character switch
        {
            '\'' => "\'",
            '"'  => "\"",
            '\\' => "\\",
            'a'  => "\a",
            'b'  => "\b",
            'f'  => "\f",
            'n'  => "\n",
            'r'  => "\r",
            't'  => "\t",
            'v'  => "\v",
            '0'  => "\0",
            _    => null
        };

        return value != null;
    }
}

public struct Token
{
    public TokenType Type;
    public string Value;
    public TokenFlags Flags;
    public uint Line;
    public uint Column;
}

public enum TokenType
{
    Identifier,
    Number,
    Boolean,
    Literal,
    Character,
    Struct,
    Enum,
    Union,
    Return,
    If,
    Else,
    While,
    Each,
    And,
    Or,
    Equality,
    NotEqual,
    Increment,
    Decrement,
    GreaterThanEqual,
    LessThanEqual,
    In,
    Range,
    Null,
    Cast,
    ShiftLeft,
    ShiftRight,
    RotateLeft,
    RotateRight,
    Operator,
    Break,
    Continue,           // 32
    Not = '!',          // 33
    Pound = '#',        // 35
    Percent = '%',      // 37
    Ampersand = '&',    // 38
    OpenParen = '(',    // 40
    CloseParen = ')',   // 41
    Asterisk = '*',     // 42
    Plus = '+',         // 43
    Comma = ',',        // 44
    Minus = '-',        // 45
    Period = '.',       // 46
    ForwardSlash = '/', // 47
    Colon = ':',        // 58
    SemiColon = ';',    // 59
    LessThan = '<',     // 60
    Equals = '=',       // 61
    GreaterThan = '>',  // 62
    OpenBracket = '[',  // 91
    CloseBracket = ']', // 93
    Caret = '^',        // 94
    OpenBrace = '{',    // 123
    Pipe = '|',         // 124
    CloseBrace = '}',   // 125
    VarArgs = 256,
    Interface,
    Out,
    Asm,
    Switch,
    Case,
    Default,
    Defer
}

[Flags]
public enum TokenFlags : byte
{
    None = 0,
    Float = 1,
    HexNumber = 2
}
