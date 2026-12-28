# Compilador: lexer, parser, AST, análisis semántico, IR y backends.

## Etapa 04: lexer, parser y AST

Inicio del diseño del lexer: 28 de diciembre de 2026, tras la aprobación del capítulo 3. Se trabajará paso a paso, registrando las decisiones que apruebe el autor. La gramática de referencia es [EBNF v0.1](../specification/grammar.ebnf), con sus [restricciones contextuales](../specification/grammar-validation.md) y las [111 decisiones semánticas](../specification/semantics-v0.1.md).

Estado: diseño abierto; no se ha implementado el lexer, parser ni AST definitivos. Las decisiones de implementación se incorporarán conforme se aprueben.

### Decisiones del lexer

1. **Estrategia de implementación (aprobada):** construir un lexer manual, con reconocimiento mediante autómatas deterministas y gestión explícita de estados y modos léxicos, sin generadores externos. No se ha comenzado la implementación.

2. **Lenguaje de implementación (aprobada):** desarrollar el compilador de MTLang en C#. Una eventual reescritura en C++ queda como posibilidad futura, no como compromiso ni como parte de esta etapa. El lenguaje de implementación de la VM se decidirá cuando corresponda.

3. **Codificación del código fuente (aprobada):** UTF-8 como única codificación de archivos fuente, con o sin BOM UTF-8 inicial. Se admiten LF y CRLF; las secuencias UTF-8 inválidas producen un diagnóstico. Se preserva la restricción ASCII de identificadores y Unicode en comentarios y literales. Esta decisión no fija la representación física de String del runtime.

4. **Estructura del token (aprobada):** token inmutable con Kind, Lexeme, Line, Column, Offset y Length. Se conserva el lexema original y no se asigna un tipo semántico al literal en el lexer. La unidad de las posiciones y la representación concreta se definirán en el diseño. El autor desea participar en la escritura de código y recibir una indicación explícita de cuándo iniciar cada paso de implementación.

5. **Posiciones del código fuente (aprobada):** Line y Column comienzan en 1; Column cuenta valores escalares Unicode. Offset comienza en 0 y, como Length, cuenta unidades de código UTF-16 del texto decodificado. CRLF cuenta como un único salto de línea, una tabulación como una columna lógica y el BOM inicial no forma parte del texto analizado.

6. **Clasificación de tokens (aprobada):** utilizar una enumeración TokenKind con categorías específicas para palabras reservadas, operadores y delimitadores, y categorías generales para identificadores y literales. Los tipos fundamentales permanecen como identificadores. Se comienza la escritura guiada de TokenKind y Token; esta aprobación no implica que exista aún código implementado.

**Trabajo pedagógico aplazado:** una vez acabado el proyecto, explicar cómo realizar el procedimiento equivalente con una herramienta existente como ANTLR y compararlo con la implementación manual.
