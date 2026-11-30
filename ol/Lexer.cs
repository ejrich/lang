using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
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
        uint column = 0;

        for (var i = 0; i < fileText.Length; i++)
        {
            var character = fileText[i];
            column++;

            switch (character)
            {
                case '\n':
                    line++;
                    column = 0;
                    break;
                case ' ':
                case '\r':
                case '\t':
                    break;
                // Handle possible comments
                case '/':
                {
                    character = fileText[i+1];
                    if (character == '/')
                    {
                        i++;
                        line++;
                        column = 0;
                        while (fileText[++i] != '\n');
                    }
                    else if (character == '*')
                    {
                        i += 2;
                        column += 2;
                        while (i < fileText.Length)
                        {
                            character = fileText[i++];
                            if (character == '*')
                            {
                                character = fileText[i];
                                if (character == '/')
                                {
                                    column++;
                                    break;
                                }
                                else if (character == '\n')
                                {
                                    line++;
                                    column = 1;
                                }
                                else
                                {
                                    column++;
                                }
                                i++;
                            }
                            else if (character == '\n')
                            {
                                line++;
                                column = 1;
                            }
                            else
                            {
                                column++;
                            }
                        }
                    }
                    else
                    {
                        token = new Token
                        {
                            Type = TokenType.ForwardSlash,
                            Value = "/",
                            Line = line,
                            Column = column
                        };
                        tokens.Add(token);
                    }
                    break;
                }
                // Handle literals
                case '"':
                {
                    var error = false;
                    var literalClosed = false;
                    token = new Token
                    {
                        Type = TokenType.Literal,
                        Line = line,
                        Column = column
                    };

                    // Handle multi-line literals
                    if (i + 2 < fileText.Length && fileText[i + 1] == '"' && fileText[i + 2] == '"')
                    {
                        i += 2;
                        var startIndex = i + 1;
                        while (i < fileText.Length - 1)
                        {
                            character = fileText[++i];
                            column++;

                            if (character == '\n')
                            {
                                line++;
                                column = 0;
                            }

                            if (character == '"' && i + 2 < fileText.Length && fileText[i + 1] == '"' && fileText[i + 2] == '"')
                            {
                                token.Value = fileText.Slice(startIndex, i - startIndex).ToString();
                                i += 2;
                                tokens.Add(token);
                                literalClosed = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        var startIndex = i + 1;
                        var chunkStart = startIndex;
                        var hasEscapes = false;

                        while (i < fileText.Length - 1)
                        {
                            character = fileText[++i];
                            column++;

                            if (character == '"')
                            {
                                if (!hasEscapes)
                                {
                                    token.Value = i == startIndex ? string.Empty : fileText.Slice(startIndex, i - startIndex).ToString();
                                }
                                else
                                {
                                    if (i > chunkStart)
                                    {
                                        stringBuilder.Append(fileText.Slice(chunkStart, i - chunkStart));
                                    }
                                    token.Value = stringBuilder.ToString();
                                }

                                if (error)
                                {
                                    ErrorReporter.Report($"Unexpected token '{token.Value}'", fileIndex, token);
                                }

                                tokens.Add(token);
                                literalClosed = true;
                                break;
                            }
                            else if (character is '\\' or '\n')
                            {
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

                                if (i > chunkStart)
                                {
                                    stringBuilder.Append(fileText.Slice(chunkStart, i - chunkStart));
                                }

                                if (character == '\n')
                                {
                                    line++;
                                    column = 0;
                                }
                                else if (i < fileText.Length - 1)
                                {
                                    character = fileText[++i];
                                    column++;

                                    if (character == '\n')
                                    {
                                        line++;
                                        column = 0;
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

                                chunkStart = i + 1;
                            }
                        }
                    }
                    if (!literalClosed)
                    {
                        ErrorReporter.Report($"String literal not closed by '\"'", fileIndex, token);
                    }
                    break;
                }
                // Handle characters
                case '\'':
                {
                    character = fileText[++i];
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
                                Column = column
                            };
                            tokens.Add(token);
                        }
                        else
                        {
                            ErrorReporter.Report($"Unknown escaped character '\\{character}'", fileIndex, line, column);
                        }
                        column += 2;
                    }
                    else
                    {
                        column++;
                        if (!_characterStrings.TryGetValue(character, out var characterString))
                        {
                            characterString = _characterStrings[character] = character.ToString();
                        }
                        token = new Token
                        {
                            Type = TokenType.Character,
                            Value = characterString,
                            Line = line,
                            Column = column
                        };
                        tokens.Add(token);
                    }

                    character = fileText[i+1];
                    if (character == '\'')
                    {
                        i++;
                        column++;
                    }
                    else
                    {
                        ErrorReporter.Report("Expected a single digit character", fileIndex, line, column);
                    }
                    break;
                }
                // Handle ranges and varargs
                case '.':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '.')
                    {
                        if (fileText[i+2] == '.')
                        {
                            token.Type = TokenType.VarArgs;
                            token.Value = "...";
                            i += 2;
                            column += 2;
                        }
                        else
                        {
                            token.Type = TokenType.Range;
                            token.Value = "..";
                            i++;
                            column++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.Period;
                        token.Value = ".";
                    }

                    tokens.Add(token);
                    break;
                }
                case '!':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '=')
                    {
                        token.Type = TokenType.NotEqual;
                        token.Value = "!=";
                        i++;
                        column++;
                    }
                    else
                    {
                        token.Type = TokenType.Not;
                        token.Value = "!";
                    }

                    tokens.Add(token);
                    break;
                }
                case '&':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '&')
                    {
                        token.Type = TokenType.And;
                        token.Value = "&&";
                        i++;
                        column++;
                    }
                    else
                    {
                        token.Type = TokenType.Ampersand;
                        token.Value = "&";
                    }

                    tokens.Add(token);
                    break;
                }
                case '|':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '|')
                    {
                        token.Type = TokenType.Or;
                        token.Value = "||";
                        i++;
                        column++;
                    }
                    else
                    {
                        token.Type = TokenType.Pipe;
                        token.Value = "|";
                    }

                    tokens.Add(token);
                    break;
                }
                case '+':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '+')
                    {
                        token.Type = TokenType.Increment;
                        token.Value = "++";
                        i++;
                        column++;
                    }
                    else
                    {
                        token.Type = TokenType.Plus;
                        token.Value = "+";
                    }

                    tokens.Add(token);
                    break;
                }
                case '-':
                {
                    token = new Token {Line = line, Column = column};

                    character = fileText[i+1];
                    if (character == '-')
                    {
                        token.Type = TokenType.Decrement;
                        token.Value = "--";
                        i++;
                        column++;
                    }
                    else if (char.IsDigit(character))
                    {
                        token.Type = TokenType.Number;
                        var startIndex = i++;
                        var offset = 1;

                        while (i < fileText.Length - 1)
                        {
                            character = fileText[i+1];

                            if (!char.IsDigit(character))
                            {
                                if (character == '.')
                                {
                                    if (token.Flags.HasFlag(TokenFlags.Float) || fileText[i+2] == '.')
                                    {
                                        break;
                                    }
                                    else
                                    {
                                        token.Flags |= TokenFlags.Float;
                                    }
                                }
                                else
                                {
                                    if (character == '\n')
                                    {
                                        i++;
                                        line++;
                                        column = 0;
                                        offset = 0;
                                    }
                                    else if (character == ' ' || character == '\r' || character == '\t')
                                    {
                                        i++;
                                        column++;
                                        offset = 0;
                                    }
                                    break;
                                }
                            }

                            i++;
                            column++;
                        }

                        token.Value = fileText.Slice(startIndex, i - startIndex + offset).ToString();
                    }
                    else
                    {
                        token.Type = TokenType.Minus;
                        token.Value = "-";
                    }

                    tokens.Add(token);
                    break;
                }
                case '=':
                {
                    token = new Token {Line = line, Column = column};

                    if (fileText[i+1] == '=')
                    {
                        token.Type = TokenType.Equality;
                        token.Value = "==";
                        i++;
                        column++;
                    }
                    else
                    {
                        token.Type = TokenType.Equals;
                        token.Value = "=";
                    }

                    tokens.Add(token);
                    break;
                }
                case '<':
                {
                    token = new Token {Line = line, Column = column};

                    character = fileText[i+1];
                    if (character == '=')
                    {
                        token.Type = TokenType.LessThanEqual;
                        token.Value = "<=";
                        i++;
                        column++;
                    }
                    else if (character == '<')
                    {
                        if (fileText[i+2] == '<')
                        {
                            token.Type = TokenType.RotateLeft;
                            token.Value = "<<<";
                            i += 2;
                            column += 2;
                        }
                        else
                        {
                            token.Type = TokenType.ShiftLeft;
                            token.Value = "<<";
                            i++;
                            column++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.LessThan;
                        token.Value = "<";
                    }

                    tokens.Add(token);
                    break;
                }
                case '>':
                {
                    token = new Token {Line = line, Column = column};

                    character = fileText[i+1];
                    if (character == '=')
                    {
                        token.Type = TokenType.GreaterThanEqual;
                        token.Value = ">=";
                        i++;
                        column++;
                    }
                    else if (character == '>')
                    {
                        if (fileText[i+2] == '>')
                        {
                            token.Type = TokenType.RotateRight;
                            token.Value = ">>>";
                            i += 2;
                            column += 2;
                        }
                        else
                        {
                            token.Type = TokenType.ShiftRight;
                            token.Value = ">>";
                            i++;
                            column++;
                        }
                    }
                    else
                    {
                        token.Type = TokenType.GreaterThan;
                        token.Value = ">";
                    }

                    tokens.Add(token);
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
                        Column = column
                    };
                    tokens.Add(token);
                    break;
                }
                // Handle numbers
                case >= '0' and <= '9':
                {
                    var startIndex = i;
                    var offset = 1;
                    token = new Token
                    {
                        Type = TokenType.Number,
                        Line = line,
                        Column = column
                    };

                    while (i < fileText.Length - 1)
                    {
                        var nextCharacter = fileText[i+1];

                        if (!char.IsDigit(nextCharacter))
                        {
                            if (nextCharacter == '.')
                            {
                                if (token.Flags.HasFlag(TokenFlags.Float) || fileText[i+2] == '.')
                                {
                                    break;
                                }
                                else
                                {
                                    token.Flags |= TokenFlags.Float;
                                }
                            }
                            else if (nextCharacter == 'x')
                            {
                                if (i == startIndex && character == '0')
                                {
                                    token.Flags |= TokenFlags.HexNumber;
                                }
                                else
                                {
                                    break;
                                }
                            }
                            else if (nextCharacter == '\n')
                            {
                                i++;
                                line++;
                                column = 0;
                                offset = 0;
                                break;
                            }
                            else if (nextCharacter == ' ' || nextCharacter == '\r' || nextCharacter == '\t')
                            {
                                i++;
                                column++;
                                offset = 0;
                                break;
                            }
                            else if (!token.Flags.HasFlag(TokenFlags.HexNumber) || !IsHexLetter(nextCharacter))
                            {
                                break;
                            }
                        }

                        i++;
                        column++;
                    }

                    token.Value = fileText.Slice(startIndex, i - startIndex + offset).ToString();
                    tokens.Add(token);
                    break;
                }
                // Handle other characters
                default:
                {
                    var startIndex = i;
                    var offset = 1;
                    token = new Token {Line = line, Column = column};

                    while (i < fileText.Length - 1)
                    {
                        character = fileText[i+1];
                        if (character == '\n')
                        {
                            i++;
                            line++;
                            column = 0;
                            offset = 0;
                            break;
                        }
                        else if (character == ' ' || character == '\r' || character == '\t')
                        {
                            i++;
                            column++;
                            offset = 0;
                            break;
                        }
                        else if (IsNotIdentifierCharacter(character))
                        {
                            break;
                        }

                        i++;
                        column++;
                    }

                    var value = fileText.Slice(startIndex, i - startIndex + offset);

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

                    tokens.Add(token);
                    break;
                }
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

    private static bool IsHexLetter(char character)
    {
        return (character >= 'A' && character <= 'F') || (character >= 'a' && character <= 'f');
    }

    private static bool IsNotIdentifierCharacter(char character)
    {
        return character switch
        {
            '(' => true,
            ')' => true,
            '[' => true,
            ']' => true,
            '{' => true,
            '}' => true,
            '!' => true,
            '&' => true,
            '|' => true,
            '^' => true,
            '+' => true,
            '-' => true,
            '*' => true,
            '/' => true,
            '\\' => true,
            '%' => true,
            '=' => true,
            ':' => true,
            ';' => true,
            '"' => true,
            '\'' => true,
            '<' => true,
            '>' => true,
            ',' => true,
            '.' => true,
            '#' => true,
            _ => false
        };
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
