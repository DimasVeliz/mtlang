namespace MTLang.Compiler.LexicalAnalysis;

public class SourceReader
{
    private readonly string source;
    private int line;
    private int column;
    private int offset;
    public SourceReader(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        this.source = source;     
        this.line = 1;
        this.column = 1;
        this.offset = 0;   
    }

    public int Line { get => line; private set => line = value; }
    public int Column { get => column; private set => column = value; }
    public int Offset { get => offset; private set => offset = value; }

    public bool IsAtEnd => Offset == source.Length;
}
