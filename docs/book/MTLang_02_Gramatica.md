# Construyendo un lenguaje de programación desde cero

**Dimas de Jesús Veliz Blanco**

MTLang · Cuaderno de ingeniería

**Etapa 02 — Gramática formal**

Primera edición de trabajo · 26 de diciembre de 2026  
Gramática v0.1 · documento para revisión del autor

<!-- pagebreak -->

# Índice

| Sección | Página |
|---|---:|
| Nota editorial | 2 |
| 1. Del manuscrito a la gramática formal | 3 |
| 2. Componentes y sistema de tipos | 4 |
| 3. Instrucciones y expresiones | 5 |
| 4. Funciones, objetos e indexación | 6 |
| 5. El nivel léxico | 7 |
| 6. Resolución de ambigüedades | 8 |
| 7. Validación y cierre de etapa | 9 |
| Anexo A.1 · Unidad, componentes y tipos | 10 |
| Anexo A.2 · Clases y miembros | 11 |
| Anexo A.3 · Instrucciones y precedencias | 12 |
| Anexo A.4 · Primarias, sufijos y literales | 13 |
| Anexo A.5 · Léxico y restricciones de reconocimiento | 14 |

## Nota editorial

Esta segunda entrega documenta la digitalización, revisión y consolidación de la gramática original de MTLang. El autor y su asistente revisaron las producciones una por una a lo largo de 72 pasos, conservaron las decisiones intencionadas y corrigieron inconsistencias con aprobación explícita.

La edición utiliza como fuente la gramática v0.1 y el informe de validación que ya se encuentran en el repositorio público DimasVeliz/mtlang. El anexo A reproduce la totalidad del archivo EBNF, incluidas las restricciones contextuales y las palabras reservadas. En el PDF se ajustan algunas líneas largas por legibilidad; el Markdown conserva las líneas originales dentro de los bloques de código.

Esta entrega todavía no es un manual de un lenguaje ejecutable. El analizador utilizado para las pruebas es un reconocedor independiente, no el lexer ni el parser de producción. Las cuestiones semánticas pendientes se distinguen de las reglas ya acordadas.

<!-- pagebreak -->

# 1. Del manuscrito a la gramática formal

El proyecto comenzó con dos hojas manuscritas en las que el autor había descrito buena parte de la sintaxis del lenguaje. En esta etapa se recuperó un escaneo de mayor resolución que las fotografías originales: permitió leer con más precisión producciones, modificadores, operadores y anotaciones marginales.

El objetivo no consistió en sustituir el lenguaje por uno nuevo, sino en convertir las reglas originales en una especificación coherente. Se transcribieron las producciones legibles, se identificaron referencias sin definición y se completaron las reglas que faltaban. Las correcciones se aprobaron individualmente.

## La notación elegida

En la gramática consolidada se emplea una variante de EBNF, independiente de cualquier generador específico de parsers.

| Notación | Significado |
|---|---|
| `A = ... ;` | Define una producción. |
| Alternativa vertical | Elección entre producciones. |
| Paréntesis | Agrupación. |
| Corchetes | Cero o una aparición. |
| Llaves | Cero o más apariciones. |
| Comillas | Terminal literal del lenguaje. |
| Signos de interrogación delimitadores | Condición léxica especial. |

Por ejemplo, la unidad de compilación original contenía importaciones opcionales y paquete opcional. Se corrigió el orden y se hizo obligatorio el paquete:

```ebnf
UNIT = PACKAGE_NAME [ IMPORT_LIST ] COMPONENT EOF ;
```

El resultado exige que todo archivo declare su paquete, pueda importar elementos de otros paquetes, contenga exactamente un componente y termine en el token de fin de archivo.

La gramática quedó dividida en unidades, tipos y componentes, miembros, instrucciones, expresiones, literales y reglas léxicas. Las decisiones que dependen del contexto se documentan explícitamente al final del archivo.

<!-- pagebreak -->

# 2. Componentes y sistema de tipos

## Estructura de una unidad

Cada unidad de compilación contiene una clase, una interfaz o una enumeración. Las importaciones individuales o mediante comodín aparecen después de la declaración obligatoria de paquete.

```java
package example.models;
import system.collections.*;

public class Container<T> {
    private T[] data;
}
```

Ejemplo de sintaxis; los paquetes y tipos de biblioteca son ilustrativos, no una API ya implementada.

## Decisiones confirmadas

- Los componentes son privados al paquete por defecto; `public` permite acceder desde otros paquetes. Los miembros privados son accesibles desde su propia clase.
- Las enumeraciones solo contienen nombres: al menos un elemento, sin coma final, valores explícitos ni miembros adicionales.
- Se permite herencia de una sola clase base y múltiples interfaces. Las interfaces pueden estar vacías y heredar de otras interfaces.
- Los genéricos admiten varios parámetros, anidamiento arbitrario y tipos por valor o referencia. No se declaran restricciones genéricas inicialmente; sus argumentos permanecen disponibles en ejecución.
- Los métodos pueden ser genéricos, incluso en clases no genéricas. Al invocarlos o capturar su referencia, se especifican explícitamente los argumentos de tipo.
- Los tipos admiten nombres cualificados y sufijos de array. Los arrays multidimensionales son arrays de arrays, no estructuras rectangulares especiales.

## Correcciones importantes

La regla original de referencia genérica solo permitía un identificador simple como primer argumento. Se sustituyó por TYPE en todas las posiciones para permitir, por ejemplo, `List<List<Int>>`.

La regla recursiva de identificadores se simplificó para reconocer una letra ASCII o guion bajo inicial, seguidos de cero o más letras, guiones bajos o dígitos. DIGIT se mantuvo como producción reutilizable.

El número de bases válidas, la identidad de tipos genéricos y las relaciones de subtipado se verificarán semánticamente, no mediante una gramática distinta para cada combinación.

<!-- pagebreak -->

# 3. Instrucciones y expresiones

MTLang utiliza punto y coma como terminador de instrucciones. Las llaves son obligatorias en métodos con cuerpo, bucles y estructuras condicionales. No se permite declaración local sin tipo explícito, aunque la variable de foreach puede omitir su tipo.

```java
Int total = 0;
for (Int i = 0; i < 10; i += 1) {
    total += i;
}

if (total > 100) {
    process();
} elif (total == 100) {
    report();
} else {
    reset();
}
```

Las tres secciones del for son obligatorias; un bucle infinito se escribe `while (true)`. El uso de break y continue se verificará durante el análisis semántico.

## Precedencia de operadores

| Nivel, de mayor a menor | Operaciones |
|---|---|
| 1 | Acceso, invocación, indexación |
| 2 | Signos unarios y negación lógica |
| 3 | Multiplicación, división, resto |
| 4 | Suma, resta, concatenación de strings |
| 5 | Comparaciones relacionales |
| 6 | Igualdad y desigualdad |
| 7 | Conjunción lógica |
| 8 | Disyunción lógica |
| 9 | Operador ternario |

Se descartó la potenciación como operador: se utilizará pow en la biblioteca matemática. Tampoco se incorporaron operadores bitwise ni comparaciones encadenadas al estilo de Python. La conjunción y la disyunción emplean cortocircuito; la expresión ternaria evalúa únicamente la rama escogida.

Se admite try con una o varias capturas tipadas y/o finally. Las excepciones no se declaran en las firmas; throw exige una expresión de tipo compatible con Exception. El análisis semántico controlará el uso y la accesibilidad de las capturas.

<!-- pagebreak -->

# 4. Funciones, objetos e indexación

La identidad sintáctica del lenguaje se aprecia especialmente en la creación de objetos, en las conversiones explícitas y en las referencias a métodos.

```java
Person person = Person::new("Mateo");
Int number = Int::cast(3.75);
Bool valid = Person::is(person);

Function<Int, Int> fn = (x) -> x + 1;
Int result = fn(5);
```

Los métodos pueden tener un cuerpo delimitado por llaves o una expresión precedida por el operador ->. Las funciones anónimas admiten parámetros todos tipados o todos no tipados, con inferencia contextual limitada. No se permite declarar una lambda e invocarla inmediatamente, pero sí pasarla como argumento e invocar funciones retornadas por otros métodos.

```java
numbers.map((x) -> x + 1);
getFunction()(5);
```

Function representa funciones cuyo último argumento genérico es el retorno; Action representa operaciones sin retorno. Los tipos y el método map son ejemplos de API previstos, no implementaciones.

## Arrays e indexadores

```java
Int[] values = block::new(10);
Int[][] matrix = block::new(3, 5);
Int[] sample = [1, 2, 3];
Int[] copy = sample[:];
```

El tipo de block::new procede del contexto de la asignación y el número de dimensiones debe coincidir con el tipo declarado. Los literales de bloques representan arrays de tamaño fijo. Se permite slice con inicio inclusivo, final exclusivo, paso, índices negativos y omisión de límites; el resultado es una copia y no una vista. No se permite asignar a un slice.

Los indexadores personalizados tienen getter obligatorio y setter opcional; los que reciben Slice son exclusivamente de lectura. El contrato de Slice y las operaciones de las colecciones dinámicas se definirán en la biblioteca estándar.

<!-- pagebreak -->

# 5. El nivel léxico

La separación entre gramática léxica y gramática sintáctica fue una decisión importante de esta etapa. El lexer reconoce tokens y entrega al parser solo los elementos relevantes. Los espacios, tabulaciones y saltos de línea fuera de los literales no alteran la sintaxis; se preservan dentro de las cadenas.

```java
Int x = 5;
Int   x=5;
```

Las dos instrucciones generan la misma secuencia de tokens. En cambio, Intx constituye un solo identificador. Los operadores compuestos se reconocen de forma indivisible: x += 5; es válido, pero x + = 5; no.

## Literales

- Enteros, decimales y notación científica. Se prohíben ceros iniciales, decimales sin parte entera o sin parte fraccionaria. El signo negativo es un operador unario.
- Booleanos true y false; null representa una referencia nula.
- Caracteres y strings admiten Unicode y secuencias de escape para salto de línea, tabulación, retorno de carro, alerta, barra inversa y comillas.
- Strings inmutables e interpolación mediante el prefijo contiguo f y llaves. Para imprimir llaves literales se duplican; no se incorporan especificadores de formato inicialmente.

```java
String greeting = f"Hola {person.name}";
String braces = f"{{literal}}";
Double scientific = 2.5e-3;
Char letter = 'ñ';
```

Los identificadores permanecen restringidos a ASCII. La lista completa de palabras reservadas aparece en el anexo A. El prefijo f no constituye por sí mismo una palabra reservada.

Los únicos comentarios son los de una línea, iniciados con //; no se contemplan comentarios de bloque. La distinción entre los tokens genéricos, relacionales y los dos puntos del slicing se resuelve en su contexto sintáctico.

<!-- pagebreak -->

# 6. Resolución de ambigüedades

La revisión estructural permitió descubrir cuatro conflictos concretos. Los cuatro se resolvieron con aprobación del autor.

## H1. Tipos genéricos frente a invocación genérica

```java
f<Int>(x)
Container<Int>.getDefault()
```

La primera expresión es una invocación genérica. GENERIC_TYPE_REF solo se reconoce como primaria cuando el siguiente token es un punto. Así no se confunde una llamada con una referencia a un tipo genérico seguida de una invocación.

## H2. Especialización de referencias a métodos

```java
Converter::convert<String, Int>("25")
```

Los argumentos genéricos se asignan prioritariamente a FN_PTR. La referencia al método queda especializada antes de la llamada, en lugar de interpretar sus argumentos como parte de una invocación genérica posterior.

## H3. Constructor de array

```ebnf
CTOR_REF = IDENTIFIER_CHAIN [ RG_SPEC ] "::" "new" ;
```

Se restringió el destino del constructor para excluir tipos array. La creación por dimensiones se escribe exclusivamente mediante block::new, mientras que los literales de bloques mantienen su propia sintaxis.

## H4. Alcance del cuerpo de una lambda

```java
Function<Int, Int> fn = (x) -> x + 1;
numbers.map((x) -> x + 1);
```

La expresión completa x + 1 pertenece al cuerpo de la lambda. El punto y coma termina la instrucción y no el cuerpo de una lambda usada como argumento.

Además, la política aprobada para el conflicto entre dos puntos consecutivos de un slice y el operador de referencia a funciones da prioridad al slicing cuando ambas lecturas son posibles. Las referencias usadas como índices pueden escribirse entre paréntesis.

<!-- pagebreak -->

# 7. Validación y cierre de etapa

Se escribió un reconocedor independiente para verificar el conjunto de producciones EBNF, transformarlas en reglas BNF auxiliares y ensayar cadenas de tokens mediante chart parsing. Este instrumento permite reproducir las comprobaciones sin desarrollar aún el compilador definitivo.

| Comprobación | Resultado |
|---|---:|
| Producciones consolidadas | 117 |
| Referencias sin definir | 0 |
| Producciones duplicadas | 0 |
| Producciones no productivas | 0 |
| Recursividad izquierda | 0 |
| Repeticiones de elementos anulables | 0 |
| Pruebas originales de reconocimiento | 56/56 |
| Casos específicos de desambiguación | 14/14 |
| Total de pruebas superadas | 70/70 |

Tres producciones no son alcanzables desde UNIT de forma intencional: COMMENT y WHITESPACE, que consume el lexer, y ABIN_OP, clasificación auxiliar histórica.

Las pruebas específicas examinaron las derivaciones alternativas y aplicaron las prioridades acordadas. La validación no es una prueba matemática de ausencia universal de ambigüedad. La tokenización real, los tipos, Unicode y la implementación del analizador siguen pendientes.

## Próxima etapa

La especificación semántica deberá fijar los tipos por valor y sus conversiones, igualdad, null, boxing, resolución de sobrecargas, ámbitos y vida de variables, contratos de indexación y captura de variables de lambdas. El lexer y el parser se desarrollarán sobre la gramática v0.1, con pruebas adicionales.

## Fuentes

- Revisión conjunta de los manuscritos originales de MTLang (72 pasos).
- Repositorio público: github.com/DimasVeliz/mtlang
- Archivos specification/grammar.ebnf, specification/grammar-validation.md y tests/check_grammar.py (rama main; commit c594cbce94ef).
- Escaneo original: docs/manuscripts/grammar-scan.pdf.

La siguiente sección contiene la gramática completa tal como está publicada, sin omitir producciones.


<!-- pagebreak -->

# Anexo A.1 · Unidad, componentes y tipos

Líneas 1 a 40 del archivo grammar.ebnf.

```ebnf
(* MTLang — Gramática consolidada v0.1, consolidada tras las correcciones aprobadas.
   Autor del lenguaje: Dimas de Jesús Veliz Blanco.
   Fuente: manuscritos originales y 72 pasos de revisión conjunta.
   Notación: = define; | alterna; ( ) agrupa; [ ] indica 0 o 1;
   { } indica 0 o más; comillas indican terminales literales;
   ? ... ? indica una condición léxica especial. Juxtaposición = secuencia.
   Las reglas de contexto están en grammar-validation.md.
   No es todavía una gramática de un generador de parsers específico. *)

(* 1. Unidad de compilación *)
UNIT = PACKAGE_NAME [ IMPORT_LIST ] COMPONENT EOF ;
PACKAGE_NAME = "package" IDENTIFIER_CHAIN EOS ;
IMPORT_LIST = IMPORT { IMPORT } ;
IMPORT = "import" IDENTIFIER_CHAIN [ "." "*" ] EOS ;
IDENTIFIER_CHAIN = IDENTIFIER { "." IDENTIFIER } ;
COMPONENT = ENUM_DEF | INTERFACE_DEF | CLASS_DEF ;

(* 2. Componentes y tipos *)
VIS_SPEC = "public" | "private" ;
ENUM_DEF = ENUM_DEC ENUM_BODY ;
ENUM_DEC = [ VIS_SPEC ] "enum" IDENTIFIER ;
ENUM_BODY = "{" IDENTIFIER { "," IDENTIFIER } "}" ;

INTERFACE_DEF = INTERFACE_DEC INTERFACE_BODY ;
INTERFACE_DEC = [ VIS_SPEC ] "interface" COM_SPEC [ IH_SPEC ] ;
INTERFACE_BODY = "{" { FN_SIGN EOS } "}" ;

COM_SPEC = IDENTIFIER [ G_SPEC ] ;
G_SPEC = "<" IDENTIFIER { "," IDENTIFIER } ">" ;
IH_SPEC = COLON TYPE { "," TYPE } ;
TYPE = IDENTIFIER_CHAIN [ RG_SPEC ] { ARRAY_SPEC } ;
RG_SPEC = "<" TYPE { "," TYPE } ">" ;
ARRAY_SPEC = "[" "]" ;

FN_SIGN = RTB_TYPE COM_SPEC PARAM_SECTION ;
RTB_TYPE = "void" | TYPE ;
PARAM_SECTION = "(" [ PARAMS ] ")" ;
PARAMS = TYPED_VAR { "," TYPED_VAR } ;
TYPED_VAR = TYPE IDENTIFIER ;

```

<!-- pagebreak -->

# Anexo A.2 · Clases y miembros

Líneas 41 a 68 del archivo grammar.ebnf.

```ebnf
(* 3. Clases y miembros *)
CLASS_DEF = CLASS_DEC CLASS_BODY ;
CLASS_DEC = [ VIS_SPEC ] [ "abstract" ] "class" COM_SPEC [ IH_SPEC ] ;
CLASS_BODY = "{" { CLASS_MEMBERS } "}" ;
CLASS_MEMBERS = QTVAR EOS | CTOR | FN_DEC | INDEXER_DEC ;
TVAR = TYPED_VAR [ "=" CPT_STM ] ;
QTVAR = [ VIS_SPEC ] [ "static" ] TVAR ;

CTOR = CTOR_DEC PARAM_SECTION [ BASE_CTOR ] CTOR_BODY ;
CTOR_DEC = [ VIS_SPEC ] "constructor" IDENTIFIER ;
BASE_CTOR = COLON "base" "::" "new" "(" [ ARGS ] ")" ;
CTOR_BODY = "{" { GSTM } "}" ;

FN_DEC = FN_SPEC EFN_BODY | ABSTRACT_FN ;
FN_SPEC = [ VIS_SPEC ] [ "instance" | "static" ]
          [ "virtual" | "override" ] FN_SIGN ;
ABSTRACT_FN = [ VIS_SPEC ] [ "instance" ] "abstract" FN_SIGN EOS ;
EFN_BODY = LAMBDA_BODY EOS | FN_BODY ;
FN_BODY = "{" { FSTM } "}" ;
FSTM = RTSTM | GSTM ;
RTSTM = "return" [ CPT_STM ] EOS ;
LAMBDA_BODY = "->" CPT_STM ;

INDEXER_DEC = [ VIS_SPEC ] "indexer" TYPE "[" TYPED_VAR "]"
              "{" INDEXER_GET [ INDEXER_SET ] "}" ;
INDEXER_GET = "get" FN_BODY ;
INDEXER_SET = "set" "(" IDENTIFIER ")" FN_BODY ;

```

<!-- pagebreak -->

# Anexo A.3 · Instrucciones y precedencias

Líneas 69 a 106 del archivo grammar.ebnf.

```ebnf
(* 4. Instrucciones *)
GSTM = GVAR EOS | LOOP | COND | CALL_STM EOS
       | ( "continue" | "break" ) EOS | THROW_STM | TRY_STM ;
GVAR = TVAR | ASGM ;
ASGM = EIDENTIFIER_CHAIN A_OP CPT_STM ;
A_OP = "=" | "+=" | "-=" | "*=" | "/=" | "%=" ;

LOOP = WHILE_LP | FOR_LP | FOREACH_LP ;
WHILE_LP = WHILE_SPEC LOOP_BODY ;
WHILE_SPEC = "while" "(" BOOLEAN_STM ")" ;
LOOP_BODY = "{" { FSTM } "}" ;
FOR_LP = FOR_SPEC LOOP_BODY ;
FOR_SPEC = "for" "(" ( TVAR | ASGM ) EOS BOOLEAN_STM EOS ASGM ")" ;
FOREACH_LP = FOREACH_SPEC LOOP_BODY ;
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" ECALL_STM ")" ;

COND = "if" "(" BOOLEAN_STM ")" COND_BODY
       { "elif" "(" BOOLEAN_STM ")" COND_BODY } [ "else" COND_BODY ] ;
COND_BODY = "{" { FSTM } "}" ;

THROW_STM = "throw" CPT_STM EOS ;
TRY_STM = "try" FN_BODY
          ( CATCH_CLAUSE { CATCH_CLAUSE } [ FINALLY_CLAUSE ] | FINALLY_CLAUSE ) ;
CATCH_CLAUSE = "catch" "(" TYPED_VAR ")" FN_BODY ;
FINALLY_CLAUSE = "finally" FN_BODY ;

(* 5. Expresiones: precedencia ascendente *)
CPT_STM = TERNARY ;
BOOLEAN_STM = CPT_STM ;
TERNARY = LOGICAL_OR [ "?" CPT_STM COLON TERNARY ] ;
LOGICAL_OR = LOGICAL_AND { "||" LOGICAL_AND } ;
LOGICAL_AND = EQUALITY { "&&" EQUALITY } ;
EQUALITY = RELATIONAL { ( "==" | "!=" ) RELATIONAL } ;
RELATIONAL = ADDITIVE [ ( "<" | "<=" | ">" | ">=" ) ADDITIVE ] ;
ADDITIVE = MULTIPLICATIVE { ( "+" | "-" ) MULTIPLICATIVE } ;
MULTIPLICATIVE = UNARY { ( "*" | "/" | "%" ) UNARY } ;
UNARY = ( "+" | "-" | "!" ) UNARY | ECALL_STM ;

```

<!-- pagebreak -->

# Anexo A.4 · Primarias, sufijos y literales

Líneas 107 a 142 del archivo grammar.ebnf.

```ebnf
(* 6. Expresiones primarias y sufijos *)
PRIMARY = IDENTIFIER | "this" | BUILTIN_CPTSTM | CTOR_REF | ARRAY_NEW
          | "(" CPT_STM ")" | CAST_EXPR | TYPE_CHECK | BASE_ACCESS | GENERIC_TYPE_REF ;
ECALL_STM = PRIMARY { POSTFIX } ;
CALL_STM = PRIMARY { POSTFIX } INVOCATION ;
EIDENTIFIER_CHAIN = IDENTIFIER | PRIMARY { POSTFIX } ( MEMBER_ACCESS | INDEX_ACCESS ) ;
POSTFIX = MEMBER_ACCESS | INVOCATION | INDEX_ACCESS ;
MEMBER_ACCESS = "." IDENTIFIER ;
INVOCATION = [ RG_SPEC ] "(" [ ARGS ] ")" ;
INDEX_ACCESS = "[" INARGS "]" ;
INARGS = CPT_STM | SLICE ;
SLICE = [ CPT_STM ] COLON [ CPT_STM ] [ COLON [ CPT_STM ] ] ;
ARGS = CPT_STM { "," CPT_STM } ;

CTOR_REF = IDENTIFIER_CHAIN [ RG_SPEC ] "::" "new" ;
ARRAY_NEW = "block" "::" "new" "(" CPT_STM { "," CPT_STM } ")" ;
CAST_EXPR = TYPE "::" "cast" "(" CPT_STM ")" ;
TYPE_CHECK = TYPE "::" "is" "(" CPT_STM ")" ;
BASE_ACCESS = "base" MEMBER_ACCESS ;
GENERIC_TYPE_REF = IDENTIFIER_CHAIN RG_SPEC ;

(* 7. Literales y referencias *)
BUILTIN_CPTSTM = BOOL_LIT | CHAR_LIT | STR_LIT | NUM_LIT | BLOCK_LIT
                | ANMS_FUNC | FN_PTR | "null" ;
BOOL_LIT = "true" | "false" ;
BLOCK_LIT = "[" [ CPT_STM { "," CPT_STM } ] "]" ;
ANMS_FUNC = "(" [ PARAMS | ANMS_PARAMS ] ")" LAMBDA_BODY ;
ANMS_PARAMS = IDENTIFIER { "," IDENTIFIER } ;
FN_PTR = IDENTIFIER_CHAIN [ RG_SPEC ] "::" IDENTIFIER [ RG_SPEC ] ;

(* Los símbolos de texto solo se reconocen en su correspondiente modo léxico.
   Dentro de INTERPOLATION se recupera el modo de expresiones. *)
STR_LIT = '"' { STRING_SYMBOL } '"' | 'f"' { ESTR } '"' ;
ESTR = FSTRING_SYMBOL | INTERPOLATION | "{{" | "}}" ;
INTERPOLATION = "{" CPT_STM "}" ;

```

<!-- pagebreak -->

# Anexo A.5 · Léxico y restricciones

Líneas 143 a 189 del archivo grammar.ebnf.

```ebnf
(* 8. Gramática léxica; las condiciones ? ... ? describen caracteres/tokens. *)
EOS = ";" ;
COLON = ":" ;
EOF = ? token de fin de archivo, generado por el lexer ? ;
DIGIT = ? [0-9] ? ;
PDIGIT = ? [1-9] ? ;
ASCII_HEAD = ? [_a-zA-Z] ? ;
IDENTIFIER = ASCII_HEAD { ASCII_HEAD | DIGIT } ;
INT_PART = "0" | PDIGIT { DIGIT } ;
EXP_PART = ( "e" | "E" ) [ "+" | "-" ] DIGIT { DIGIT } ;
NUM_LIT = INT_PART [ "." DIGIT { DIGIT } ] [ EXP_PART ] ;
ESCAPE_SQ = ? \n | \t | \a | \r | \\ | \' | \" (secuencias de dos caracteres) ? ;
CHAR_SYMBOL = ESCAPE_SQ | ? un carácter Unicode distinto de comilla simple, barra inversa, CR y LF ? ;
STRING_SYMBOL = ESCAPE_SQ | ? un carácter Unicode distinto de comilla doble, barra inversa, CR y LF ? ;
FSTRING_SYMBOL = ESCAPE_SQ | ? un carácter Unicode distinto de comilla doble, barra inversa, llaves, CR y LF ? ;
CHAR_LIT = "'" CHAR_SYMBOL "'" ;
COMMENT = "//" { ? carácter distinto de CR y LF ? } ;
WHITESPACE = ? uno o más caracteres de espacio ASCII, TAB, CR o LF ? ;

(* ABIN_OP es una clasificación auxiliar histórica; no se usa como regla sintáctica. *)
ABIN_OP = "+" | "-" | "*" | "/" | "%" ;

(* Palabras reservadas: excluidas de IDENTIFIER por el lexer.
   package import class interface enum public private static instance abstract
   virtual override constructor this base new block void cast is if elif else
   while for foreach in break continue return try catch finally throw
   indexer get set true false null
   f no es reservada; f" es el inicio contiguo de un literal interpolado.
   Los operadores compuestos se tokenizan como unidades indivisibles;
   :: se reinterpreta como dos COLON en slicing cuando ambas lecturas son posibles.
   COMMENT y WHITESPACE se omiten en modo código, nunca dentro de texto literal.
   Los tipos incorporados se mantienen como identificadores. *)

(* 9. Restricciones de reconocimiento aprobadas (fuera de EBNF pura):
   - GENERIC_TYPE_REF como expresión primaria requiere que el próximo token
     sea un punto. Los constructores y FN_PTR tienen sus propias reglas.
   - Si RG_SPEC tras FN_PTR puede pertenecer a la referencia o a INVOCATION,
     se asigna a FN_PTR. Los métodos genéricos exigen tipos explícitos.
   - El cuerpo de ANMS_FUNC abarca la expresión completa hasta el
     delimitador del contexto. Se admite pasar lambdas como argumentos;
     EOS termina la instrucción y no la lambda como expresión.
   - Se prohíbe invocar directamente una lambda recién declarada, incluso
     entre paréntesis. Se mantiene la invocación getFunction()(5).
   - CTOR_REF excluye tipos array; ARRAY_NEW es la única construcción de
     arrays por dimensiones. Se permite BLOCK_LIT como literal de array.
   - La prioridad de slicing se aplica cuando :: es ambiguo en un índice.
   Las verificaciones de tipos y contexto pertenecen al análisis semántico. *)
```
