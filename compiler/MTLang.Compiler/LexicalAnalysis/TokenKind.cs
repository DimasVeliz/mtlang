namespace MTLang.Compiler.LexicalAnalysis;

public enum TokenKind
{
    // Identifiers
    IDENTIFIER,

    // Literals
    NUMBER_LITERAL,
    CHAR_LITERAL,
    STRING_LITERAL,
    TRUE,
    FALSE,
    NULL,

    // Reserved words
    PACKAGE,
    IMPORT,
    CLASS,
    INTERFACE,
    ENUM,
    PUBLIC,
    PRIVATE,
    STATIC,
    INSTANCE,
    ABSTRACT,
    SEALED,
    VIRTUAL,
    OVERRIDE,
    CONSTRUCTOR,
    THIS,
    BASE,
    NEW,
    BLOCK,
    VOID,
    CAST,
    IS,
    IF,
    ELIF,
    ELSE,
    WHILE,
    FOR,
    FOREACH,
    IN,
    BREAK,
    CONTINUE,
    RETURN,
    TRY,
    CATCH,
    FINALLY,
    THROW,
    INDEXER,
    GET,
    SET,

    // Arithmetic operators
    PLUS,
    MINUS,
    MULTIPLY,
    DIVIDE,
    MODULO,

    // Assignment operators
    ASSIGN,
    PLUS_ASSIGN,
    MINUS_ASSIGN,
    MULTIPLY_ASSIGN,
    DIVIDE_ASSIGN,
    MODULO_ASSIGN,

    // Comparison operators
    EQUAL,
    NOT_EQUAL,
    LESS,
    LESS_EQUAL,
    GREATER,
    GREATER_EQUAL,

    // Logical operators
    LOGICAL_AND,
    LOGICAL_OR,
    LOGICAL_NOT,

    // Delimiters
    LEFT_PARENTHESIS,
    RIGHT_PARENTHESIS,
    LEFT_BRACE,
    RIGHT_BRACE,
    LEFT_BRACKET,
    RIGHT_BRACKET,
    COMMA,
    DOT,
    COLON,
    SEMICOLON,

    // Special symbols
    DOUBLE_COLON,
    ARROW,
    QUESTION_MARK,

    // End of input
    END_OF_FILE,

    INTERPOLATED_STRING_START,
    INTERPOLATED_STRING_TEXT,
    INTERPOLATION_START,
    INTERPOLATION_END,
    INTERPOLATED_STRING_END
}
