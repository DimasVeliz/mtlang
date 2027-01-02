namespace MTLang.Compiler.LexicalAnalysis;

public sealed class LexicalException : FormatException
{
    public LexicalException(string message, int line, int column, int offset)
        : base($"{message} (línea {line}, columna {column}, offset {offset}).")
    {
        Line = line;
        Column = column;
        Offset = offset;
    }

    public int Line { get; }
    public int Column { get; }
    public int Offset { get; }
}
