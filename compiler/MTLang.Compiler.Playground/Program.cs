using System.Text;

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

        Console.WriteLine(source);
    }
}