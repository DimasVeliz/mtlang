using System.Text;
using MTLang.Compiler.LexicalAnalysis;

internal class Program
{
    private static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
        if (args.Length != 1)
        {
            Console.WriteLine("Usage: playground <source-file>");
        }

        byte[] bytes = File.ReadAllBytes(args[0]);

        int start = bytes.Length >= 3
            && bytes[0] == 0xEF
            && bytes[1] == 0xBB
            && bytes[2] == 0xBF
            ? 3 : 0;

        var encoding = new UTF8Encoding(false, true);

        string source = encoding.GetString(
            bytes, start, bytes.Length - start
        );

        SourceReader reader = new SourceReader(source);

        while (!reader.IsAtEnd)
        {
            Rune? current = reader.Current;

            Console.WriteLine(
                $"Línea {reader.Line}, columna {reader.Column}, " +
                $"offset {reader.Offset}, U+{current.Value.Value:X4}");

            reader.Advance();
        }

        Console.WriteLine(
            $"Fin del texto en línea {reader.Line}, columna {reader.Column}, " +
            $"offset {reader.Offset}");
            }
}