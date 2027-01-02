namespace MTLang.Compiler.LexicalAnalysis;

class Lexer
{
    private static readonly Dictionary<string, TokenKind> Keywords = new(StringComparer.Ordinal)
    {
        ["package"] = TokenKind.PACKAGE,
        ["import"] = TokenKind.IMPORT,
        ["class"] = TokenKind.CLASS,
        ["interface"] = TokenKind.INTERFACE,
        ["enum"] = TokenKind.ENUM,
        ["public"] = TokenKind.PUBLIC,
        ["private"] = TokenKind.PRIVATE,
        ["static"] = TokenKind.STATIC,
        ["instance"] = TokenKind.INSTANCE,
        ["abstract"] = TokenKind.ABSTRACT,
        ["sealed"] = TokenKind.SEALED,
        ["virtual"] = TokenKind.VIRTUAL,
        ["override"] = TokenKind.OVERRIDE,
        ["constructor"] = TokenKind.CONSTRUCTOR,
        ["this"] = TokenKind.THIS,
        ["base"] = TokenKind.BASE,
        ["new"] = TokenKind.NEW,
        ["block"] = TokenKind.BLOCK,
        ["void"] = TokenKind.VOID,
        ["cast"] = TokenKind.CAST,
        ["is"] = TokenKind.IS,
        ["if"] = TokenKind.IF,
        ["elif"] = TokenKind.ELIF,
        ["else"] = TokenKind.ELSE,
        ["while"] = TokenKind.WHILE,
        ["for"] = TokenKind.FOR,
        ["foreach"] = TokenKind.FOREACH,
        ["in"] = TokenKind.IN,
        ["break"] = TokenKind.BREAK,
        ["continue"] = TokenKind.CONTINUE,
        ["return"] = TokenKind.RETURN,
        ["try"] = TokenKind.TRY,
        ["catch"] = TokenKind.CATCH,
        ["finally"] = TokenKind.FINALLY,
        ["throw"] = TokenKind.THROW,
        ["indexer"] = TokenKind.INDEXER,
        ["get"] = TokenKind.GET,
        ["set"] = TokenKind.SET,
        ["true"] = TokenKind.TRUE,
        ["false"] = TokenKind.FALSE,
        ["null"] = TokenKind.NULL,
    };

    private static readonly Dictionary<int, TokenKind> SingleSymbols = new()
    {
        ['+'] = TokenKind.PLUS,
        ['-'] = TokenKind.MINUS,
        ['*'] = TokenKind.MULTIPLY,
        [Constants.SLASH] = TokenKind.DIVIDE,
        ['%'] = TokenKind.MODULO,
        ['='] = TokenKind.ASSIGN,
        ['<'] = TokenKind.LESS,
        ['>'] = TokenKind.GREATER,
        ['!'] = TokenKind.LOGICAL_NOT,
        ['('] = TokenKind.LEFT_PARENTHESIS,
        [')'] = TokenKind.RIGHT_PARENTHESIS,
        ['{'] = TokenKind.LEFT_BRACE,
        ['}'] = TokenKind.RIGHT_BRACE,
        ['['] = TokenKind.LEFT_BRACKET,
        [']'] = TokenKind.RIGHT_BRACKET,
        [','] = TokenKind.COMMA,
        ['.'] = TokenKind.DOT,
        [':'] = TokenKind.COLON,
        [';'] = TokenKind.SEMICOLON,
        ['?'] = TokenKind.QUESTION_MARK,
    };

    private static readonly Dictionary<(int First, int Second), TokenKind> CompoundSymbols = new()
    {
        [('+', '=')] = TokenKind.PLUS_ASSIGN,
        [('-', '=')] = TokenKind.MINUS_ASSIGN,
        [('*', '=')] = TokenKind.MULTIPLY_ASSIGN,
        [(Constants.SLASH, '=')] = TokenKind.DIVIDE_ASSIGN,
        [('%', '=')] = TokenKind.MODULO_ASSIGN,
        [('=', '=')] = TokenKind.EQUAL,
        [('!', '=')] = TokenKind.NOT_EQUAL,
        [('<', '=')] = TokenKind.LESS_EQUAL,
        [('>', '=')] = TokenKind.GREATER_EQUAL,
        [('&', '&')] = TokenKind.LOGICAL_AND,
        [('|', '|')] = TokenKind.LOGICAL_OR,
        [(':', ':')] = TokenKind.DOUBLE_COLON,
        [('-', '>')] = TokenKind.ARROW,
    };

    private readonly SourceReader reader;
    private readonly Stack<InterpolatedString> interpolatedStrings = new();

    private sealed class InterpolatedString
    {
        public bool InExpression { get; set; }
        public int BraceDepth { get; set; }
    }

    public Lexer(string source)
    {
        this.reader = new SourceReader(source);
    }

    public Token NextToken()
    {
        if (interpolatedStrings.Count == 0)
        {
            return ReadCodeToken();
        }

        InterpolatedString literal = interpolatedStrings.Peek();
        if (!literal.InExpression)
        {
            return ReadInterpolatedText(literal);
        }

        Token token = ReadCodeToken();
        if (token.Kind == TokenKind.LEFT_BRACE)
        {
            literal.BraceDepth++;
        }
        else if (token.Kind == TokenKind.RIGHT_BRACE)
        {
            if (literal.BraceDepth == 0)
            {
                literal.InExpression = false;
                return new Token(TokenKind.INTERPOLATION_END, token.Lexeme, token.Line, token.Column, token.Offset);
            }

            literal.BraceDepth--;
        }
        else if (token.Kind == TokenKind.END_OF_FILE)
        {
            throw new FormatException($"Se esperaba cerrar la interpolación antes del fin del archivo en la línea {token.Line}, columna {token.Column}.");
        }

        return token;
    }

    private Token ReadCodeToken()
    {
        SkipTrivia();

        int? current = reader.Current?.Value;
        if (!current.HasValue)
        {
            return new Token(
                TokenKind.END_OF_FILE,
                string.Empty,
                reader.Line,
                reader.Column,
                reader.Offset
            );
        }
        if (current == 'f' && reader.Peek(1)?.Value == Constants.DOUBLE_QUOTE)
        {
            interpolatedStrings.Push(new InterpolatedString());
            return ReadInterpolationMarker(TokenKind.INTERPOLATED_STRING_START, 2);
        }

        if (IsIdentifierStart(current.Value))
        {
            return ReadWord();
        }
        if (IsAsciiDigit(current))
        {
            return ReadNumber();
        }

        if (current.Value == Constants.SINGLE_QUOTE)
        {
            return ReadCharLiteral();
        }

        if (current.Value == Constants.DOUBLE_QUOTE)
        {
            return ReadStringLiteral();
        }

        return ReadSymbol(current.Value);
    }

    private Token ReadInterpolatedText(InterpolatedString literal)
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;
        int? current = reader.Current?.Value;

        if (current == Constants.DOUBLE_QUOTE)
        {
            interpolatedStrings.Pop();
            return ReadInterpolationMarker(TokenKind.INTERPOLATED_STRING_END, 1);
        }

        if (current == '{' && reader.Peek(1)?.Value != '{')
        {
            literal.InExpression = true;
            return ReadInterpolationMarker(TokenKind.INTERPOLATION_START, 1);
        }

        while (current.HasValue && current != Constants.DOUBLE_QUOTE && !IsLineBreak(current))
        {
            if (current == '{' || current == '}')
            {
                if (reader.Peek(1)?.Value != current)
                {
                    if (current == '{')
                    {
                        break;
                    }

                    throw new FormatException($"Llave de cierre sin pareja en la línea {reader.Line}, columna {reader.Column}.");
                }

                reader.Advance();
                reader.Advance();
            }
            else
            {
                ReadLiteralCharacter(current.Value, line, column);
            }

            current = reader.Current?.Value;
        }

        if (!current.HasValue || IsLineBreak(current))
        {
            throw new FormatException($"Se esperaba cerrar la cadena interpolada en la línea {reader.Line}, columna {reader.Column}.");
        }

        return new Token(TokenKind.INTERPOLATED_STRING_TEXT, reader.GetLexeme(offset), line, column, offset);
    }

    private Token ReadInterpolationMarker(TokenKind kind, int length)
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;

        for (int index = 0; index < length; index++)
        {
            reader.Advance();
        }

        return new Token(kind, reader.GetLexeme(offset), line, column, offset);
    }

    private Token ReadCharLiteral()
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;

        reader.Advance();
        int? current = reader.Current?.Value;
        if (!current.HasValue || current == Constants.SINGLE_QUOTE || IsLineBreak(current))
        {
            throw new FormatException($"Se esperaba un carácter en el literal de la línea {line}, columna {column}.");
        }

        ReadLiteralCharacter(current.Value, line, column);
        if (reader.Current?.Value != Constants.SINGLE_QUOTE)
        {
            throw new FormatException($"Se esperaba la comilla de cierre del literal de la línea {line}, columna {column}.");
        }

        reader.Advance();
        return new Token(TokenKind.CHAR_LITERAL, reader.GetLexeme(offset), line, column, offset);
    }

    private Token ReadStringLiteral()
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;

        reader.Advance();
        int? current = reader.Current?.Value;
        while (current.HasValue && current != Constants.DOUBLE_QUOTE && !IsLineBreak(current))
        {
            ReadLiteralCharacter(current.Value, line, column);
            current = reader.Current?.Value;
        }

        if (current != Constants.DOUBLE_QUOTE)
        {
            throw new FormatException($"Se esperaba la comilla de cierre de la cadena de la línea {line}, columna {column}.");
        }

        reader.Advance();
        return new Token(TokenKind.STRING_LITERAL, reader.GetLexeme(offset), line, column, offset);
    }

    private void ReadLiteralCharacter(int current, int line, int column)
    {
        if (current == Constants.BACKSLASH)
        {
            reader.Advance();
            if (!IsEscapeCode(reader.Current?.Value))
            {
                throw new FormatException($"Escape inválido en el literal de la línea {line}, columna {column}.");
            }
        }

        reader.Advance();
    }

    private static bool IsEscapeCode(int? value) =>
        value == 'n' || value == 't' || value == 'a' || value == 'r' ||
        value == Constants.BACKSLASH || value == Constants.SINGLE_QUOTE ||
        value == Constants.DOUBLE_QUOTE;

    private Token ReadSymbol(int current)
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;
        int? next = reader.Peek(1)?.Value;
        TokenKind kind;

        if (next.HasValue && CompoundSymbols.TryGetValue((current, next.Value), out kind))
        {
            reader.Advance();
            reader.Advance();
        }
        else if (SingleSymbols.TryGetValue(current, out kind))
        {
            reader.Advance();
        }
        else
        {
            throw new NotImplementedException(
                "El reconocimiento de este tipo de token todavía está pendiente.");
        }

        return new Token(kind, reader.GetLexeme(offset), line, column, offset);
    }

    private Token ReadNumber()
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;

        if (reader.Current?.Value == '0')
        {
            reader.Advance();
        }
        else
        {
            ReadDigits();
        }

        if (reader.Current?.Value == '.' && IsAsciiDigit(reader.Peek(1)?.Value))
        {
            reader.Advance();
            ReadDigits();
        }

        int? current = reader.Current?.Value;
        if (current == 'e' || current == 'E')
        {
            int? next = reader.Peek(1)?.Value;
            bool hasSign = next == '+' || next == '-';
            int digitDistance = hasSign ? 2 : 1;
            if (IsAsciiDigit(reader.Peek(digitDistance)?.Value))
            {
                reader.Advance();
                if (hasSign)
                {
                    reader.Advance();
                }

                ReadDigits();
            }
        }

        return new Token(TokenKind.NUMBER_LITERAL, reader.GetLexeme(offset), line, column, offset);
    }

    private void ReadDigits()
    {
        while (IsAsciiDigit(reader.Current?.Value))
        {
            reader.Advance();
        }
    }

    private Token ReadWord()
    {
        int line = reader.Line;
        int column = reader.Column;
        int offset = reader.Offset;

        reader.Advance();
        int? current = reader.Current?.Value;
        while (current.HasValue && (IsIdentifierStart(current.Value) || IsAsciiDigit(current)))
        {
            reader.Advance();
            current = reader.Current?.Value;
        }

        string lexeme = reader.GetLexeme(offset);

        TokenKind kind;
        bool isKeyword = Keywords.TryGetValue(lexeme, out kind);

        if (!isKeyword)
        {
            kind = TokenKind.IDENTIFIER;
        }

        return new Token(kind, lexeme, line, column, offset);
    }

    private static bool IsIdentifierStart(int value) =>
        value == Constants.UNDERSCORE || (value >= 'a' && value <= 'z') || (value >= 'A' && value <= 'Z');

    private static bool IsAsciiDigit(int? value) =>
        value.HasValue && value.Value >= '0' && value.Value <= '9';

    private static bool IsLineBreak(int? value) =>
        value == Constants.CARRIAGE_RETURN || value == Constants.LINE_FEED;

    private void SkipTrivia()
    {
        while (!reader.IsAtEnd)
        {
            int? current = reader.Current?.Value;
            if (current == Constants.SPACE || current == Constants.TAB || IsLineBreak(current))
            {
                reader.Advance();
                continue;
            }

            if (current == Constants.SLASH && reader.Peek(1)?.Value == Constants.SLASH)
            {
                reader.Advance();
                reader.Advance();

                int? character = reader.Current?.Value;
                while (character.HasValue && !IsLineBreak(character))
                {
                    reader.Advance();
                    character = reader.Current?.Value;
                }

                continue;
            }

            break;
        }
    }
}
