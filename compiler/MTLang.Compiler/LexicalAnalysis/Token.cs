namespace MTLang.Compiler.LexicalAnalysis;

public sealed class Token
{
    public TokenKind Kind { get; }
    public string Lexeme { get; }
    public int Line { get; }
    public int Column { get; }
    public int Offset { get; }

    public int Length => Lexeme.Length;

    public Token(
        TokenKind kind,
        string lexeme,
        int line,
        int column,
        int offset)
    {
        ArgumentNullException.ThrowIfNull(lexeme);

        ArgumentOutOfRangeException.ThrowIfLessThan(line, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        Kind = kind;
        Lexeme = lexeme;
        Line = line;
        Column = column;
        Offset = offset;
    }
}