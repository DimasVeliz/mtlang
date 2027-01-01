using System.Text;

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

    public Rune? Current
    {
        get
        {
            if (IsAtEnd)
            {
                return null;
            }
            return Rune.GetRuneAt(source,this.Offset);
        }
    }
   public Rune? Peek(int distance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distance);

        int index = Offset;
        for (int skipped = 0; skipped < distance && index < source.Length; skipped++)
        {
            Rune rune = Rune.GetRuneAt(source, index);
            index += rune.Utf16SequenceLength;
        }

        return index == source.Length ? null : Rune.GetRuneAt(source, index);
    }

    public void Advance()
    {
        Rune? current = Current;
        if (!current.HasValue)
        {
            return;
        }

        Rune rune = current.Value;
        Offset += rune.Utf16SequenceLength;

        if (rune.Value == Constants.LINE_FEED)
        {
            Line++;
            Column = 1;
        }
        else if (rune.Value != Constants.CARRIAGE_RETURN || Current?.Value != Constants.LINE_FEED)
        {
            Column++;
        }
    }
    public string GetLexeme(int startOffset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startOffset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startOffset, Offset);

        return source.Substring(startOffset, Offset - startOffset);
    }

}
