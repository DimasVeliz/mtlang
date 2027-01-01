namespace MTLang.Compiler.LexicalAnalysis;
class Lexer
{
    private readonly SourceReader reader;
    public Lexer(string source)
    {
        this.reader = new SourceReader(source);
    }

    public Token NextToken()
    {
        if (reader.IsAtEnd)
        {
            return new Token(
                TokenKind.END_OF_FILE,
                string.Empty,
                reader.Line,
                reader.Column,
                reader.Offset
            );
        }
         throw new NotImplementedException(
            "El reconocimiento de tokens todavía está pendiente.");
    
    }
}