using System.Text;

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
        SkipTrivia();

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
    private void SkipTrivia()
    {
        while (reader.Current is Rune current)
        {
            if (current.Value is Constants.SPACE or Constants.TAB or Constants.CARRIAGE_RETURN or Constants.LINE_FEED)
            {
                reader.Advance();
                continue;
            }

            if (current.Value == Constants.SLASH && reader.Peek(1)?.Value == Constants.SLASH)
            {
                reader.Advance();
                reader.Advance();

                while (reader.Current is Rune character &&
                       character.Value is not (Constants.CARRIAGE_RETURN or Constants.LINE_FEED))
                {
                    reader.Advance();
                }

                continue;
            }

            break;
        }
    }
}