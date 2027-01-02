# Compilador: lexer, parser, AST, análisis semántico, IR y backends.

## Etapa 04: lexer, parser y AST

Inicio del diseño del lexer: 28 de diciembre de 2026, tras la aprobación del capítulo 3. Se trabajará paso a paso, registrando las decisiones que apruebe el autor. La gramática de referencia es [EBNF v0.1](../specification/grammar.ebnf), con sus [restricciones contextuales](../specification/grammar-validation.md) y las [111 decisiones semánticas](../specification/semantics-v0.1.md).

**Estado actual.** El lexer reconoce identificadores ASCII, palabras reservadas, operadores, delimitadores y literales numéricos, de carácter y de cadena, incluidas las cadenas interpoladas. Los errores léxicos incluyen su posición. Quedan pendientes el parser y el AST.

### Decisiones del lexer

1. **Estrategia de implementación (aprobada):** construir un lexer manual, con reconocimiento mediante autómatas deterministas y gestión explícita de estados y modos léxicos, sin generadores externos.

2. **Lenguaje de implementación (aprobada):** desarrollar el compilador de MTLang en C#. Una eventual reescritura en C++ queda como posibilidad futura, no como compromiso ni como parte de esta etapa. El lenguaje de implementación de la VM se decidirá cuando corresponda.

3. **Codificación del código fuente (aprobada):** UTF-8 como única codificación de archivos fuente, con o sin BOM UTF-8 inicial. Se admiten LF y CRLF; las secuencias UTF-8 inválidas producen un diagnóstico. Se preserva la restricción ASCII de identificadores y Unicode en comentarios y literales. Esta decisión no fija la representación física de String del runtime.

4. **Estructura del token (aprobada):** token inmutable con Kind, Lexeme, Line, Column, Offset y Length. Se conserva el lexema original y no se asigna un tipo semántico al literal en el lexer. La unidad de las posiciones y la representación concreta se definirán en el diseño. El autor desea participar en la escritura de código y recibir una indicación explícita de cuándo iniciar cada paso de implementación.

5. **Posiciones del código fuente (aprobada):** Line y Column comienzan en 1; Column cuenta valores escalares Unicode. Offset comienza en 0 y, como Length, cuenta unidades de código UTF-16 del texto decodificado. CRLF cuenta como un único salto de línea, una tabulación como una columna lógica y el BOM inicial no forma parte del texto analizado.

6. **Clasificación de tokens (aprobada):** utilizar una enumeración TokenKind con categorías específicas para palabras reservadas, operadores y delimitadores, y categorías generales para identificadores y literales. Los tipos fundamentales permanecen como identificadores. La enumeración y la estructura del token ya están implementadas.

7. **Arquitectura de navegación del código fuente (aprobada):** una clase independiente `SourceReader` recorrerá el texto fuente decodificado y actualizará `Line`, `Column` y `Offset` según las reglas de la decisión 5. El lexer utilizará este lector para reconocer tokens.

8. **Representación del código fuente (aprobada):** el constructor de `SourceReader` recibirá el texto fuente completo como un `string` ya decodificado y sin BOM inicial. El lector conservará esa cadena en memoria. La lectura del archivo, la decodificación UTF-8 y el tratamiento del BOM se realizarán antes de construir el lector.

9. **Unidad de navegación (aprobada):** `SourceReader` utilizará `System.Text.Rune` para representar cada valor escalar Unicode del `string` fuente. Cada valor escalar ocupa una o dos unidades UTF-16, según `Rune.Utf16SequenceLength`. El lector actualizará las posiciones conforme a la decisión 5, incluido el tratamiento de CRLF como un único salto de línea.

10. **Final del texto fuente (aprobada):** la propiedad `Current` de `SourceReader` será de tipo `Rune?` y devolverá `null` únicamente al final del texto. La propiedad booleana `IsAtEnd` indicará esa misma condición. El lexer será responsable de emitir el token `TokenKind.END_OF_FILE`.

11. **Anticipación léxica (aprobada).** `SourceReader.Peek(int distance)` consulta un valor escalar Unicode sin modificar `Line`, `Column` ni `Offset`. La distancia se mide en valores escalares. `Peek(0)` equivale a `Current`. La consulta devuelve `null` al alcanzar o rebasar el final del texto y lanza `ArgumentOutOfRangeException` si la distancia es negativa.

12. **Avance del lector (aprobada).** Cada llamada a `SourceReader.Advance()` consume un valor escalar y suma al `Offset` su longitud en UTF-16. Un valor escalar ordinario incrementa `Column` en uno. Al consumir `LF`, el lector incrementa `Line` y restablece `Column` a 1. En un par `CRLF`, consumir `CR` solo mueve el `Offset` y consumir `LF` completa el salto. Al final del texto, `Advance()` conserva la posición.

**Trabajo pedagógico aplazado:** una vez acabado el proyecto, explicar cómo realizar el procedimiento equivalente con una herramienta existente como ANTLR y compararlo con la implementación manual.

### Punto de reanudación

- `SourceReader` implementa `Current`, `Peek(int distance)`, `Advance()` y `GetLexeme(int startOffset)`. El recorrido de `basic.mtlang` en el Playground confirmó el tratamiento de CRLF y terminó en línea 10, columna 2 y offset 187.
- `Lexer.NextToken()` omite espacios ASCII, tabulaciones, CR, LF y comentarios de línea que empiezan por `//`. La clase `Constants` centraliza los caracteres que usa el análisis léxico.
- `NextToken()` reconoce identificadores que empiezan por una letra ASCII o `_` y admite también dígitos ASCII a partir del segundo carácter. El token conserva el lexema y su posición inicial.
- Al llegar al final, `NextToken()` devuelve `END_OF_FILE` con lexema vacío y la posición actual. Los caracteres inesperados producen `LexicalException`.
- El lexer clasifica las palabras reservadas tras leer el lexema completo y distingue mayúsculas de minúsculas. `class` se devuelve como `CLASS`, mientras que `className` y los nombres de tipos incorporados se devuelven como `IDENTIFIER`.
- El lexer reconoce operadores y delimitadores y da prioridad a los símbolos compuestos. Emite `::` como `DOUBLE_COLON`; su interpretación en cortes corresponde al parser.
- Los literales numéricos admiten una parte entera, una fracción y un exponente. El lexer conserva el lexema original y solo consume la fracción o el exponente cuando contienen al menos un dígito.
- Los literales de carácter contienen un valor escalar Unicode o un escape permitido. El token conserva el lexema con sus comillas. Los literales de carácter mal formados lanzan una excepción con la posición inicial.
- El lexer reconoce cadenas entre comillas dobles, incluidas las vacías, y comparte la lectura de escapes con los literales de carácter. Dentro de una cadena, los espacios y `//` forman parte del lexema.
- El prefijo contiguo `f"` abre una cadena interpolada. El lexer emite tokens de apertura, texto y cierre de cadena, además de delimitadores propios para cada interpolación. Entre esos delimitadores emite tokens de código. En el texto, `{{` y `}}` se conservan en el lexema.
- `LexicalException` expone línea, columna y offset como propiedades. Ante un error, el lexer lanza la excepción y la lectura se detiene.
- El siguiente paso es empezar el parser por la declaración de paquete y la lista de importaciones.
