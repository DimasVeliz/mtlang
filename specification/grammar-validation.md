# MTLang · Revisión de coherencia de la gramática

**Autor del lenguaje:** Dimas de Jesús Veliz Blanco  
**Estado:** gramática v0.1 revisada el 27 de diciembre de 2026, con las cuatro correcciones originales y las revisiones aprobadas en las decisiones 77, 89, 100, 107 y 111.

## 1. Alcance y fuentes

Se integraron las producciones del manuscrito escaneado y los 72 pasos de revisión conjunta. Se conservó la última versión aprobada de cada producción (por ejemplo, se eliminaron la potenciación, `var`, el relanzamiento sin expresión y los comentarios de bloque). El archivo EBNF utiliza una notación homogénea: terminales entre comillas, `[ ]` para opcionalidad, `{ }` para repetición y `? ... ?` para condiciones léxicas especiales. Las reglas auxiliares IMPORT y ASCII_HEAD son factorizaciones equivalentes, no nuevas funcionalidades.

No se ha producido todavía el compilador ni el lexer definitivo. Esta revisión es una comprobación estructural y de reconocimiento sintáctico acotado, no una demostración de ausencia de ambigüedad.

## 2. Resultados de la comprobación

| Comprobación | Resultado |
|---|---:|
| Producciones consolidadas (incluidas las auxiliares y léxicas) | 117 |
| Referencias a producciones inexistentes | 0 |
| Producciones duplicadas | 0 |
| Producciones no productivas | 0 |
| Recursividad izquierda directa o indirecta | 0 |
| Repeticiones de una expresión que acepta la cadena vacía | 0 |
| Producciones no alcanzables desde UNIT | 3, justificadas |
| Casos de reconocimiento sintáctico con resultado esperado | 92/92 |
| Pruebas específicas de desambiguación (H1–H7) | 50/50 |
| Pruebas específicas de segmentación de slicing | 7/7 |
| Total de pruebas superadas | 149/149 |

Las tres reglas no alcanzables desde UNIT son COMMENT y WHITESPACE (consumidas por el lexer, no por el parser) y ABIN_OP (clasificación auxiliar histórica, sin referencias después de consolidar A_OP). Se mantienen para conservar el acuerdo y documentar el modelo léxico.

Método: se parseó la notación EBNF, se construyó su grafo de referencias y se calcularon los conjuntos de reglas productivas, anulables, alcanzables y las relaciones de esquina izquierda. Se transformaron los operadores EBNF en reglas BNF auxiliares y se ejecutó un reconocedor independiente basado en chart parsing, con tokens de prueba. Los tokens léxicos complejos se trataron como unidades; no se ha validado exhaustivamente la tokenización, Unicode, interpolación ni la política de resolución de conflictos del futuro parser.

### Ejemplos ensayados

| Caso | Resultado sintáctico esperado y obtenido |
|---|---|
| `package p; class A {}` | Aceptado |
| `class A {}` | Rechazado: paquete obligatorio |
| `package p; class A {} class B {}` | Rechazado: un componente |
| `package p; interface Marker {}` | Aceptado |
| `package p; enum E {}` | Rechazado: enum no vacío |
| `public abstract Int f();` dentro de una clase abstracta | Aceptado |
| `public sealed class Person {}` | Aceptado |
| `sealed class Box<T> : Base, IFoo<T> {}` | Aceptado |
| `abstract sealed class A {}` | Rechazado |
| `sealed interface I {}` | Rechazado |
| `getFunction()(5)` | Aceptado |
| `Map::new<List<Int>,String>()` | Aceptado |
| `Converter.convert<String,Int>(5)` | Aceptado |
| `List.convert<Int,String>()` | Aceptado |
| `List::convert<Int,String>` | Aceptado |
| `List::convert<Int,String>()` | Rechazado por H6 |
| `Math.sqrt(25)` | Aceptado |
| `Math::sqrt(25)` | Rechazado por H6 |
| `this::getName` | Aceptado sintácticamente (contexto de instancia requerido) |
| `this::getName()` | Rechazado por H7 |
| `List<Int>::convert<String>()` | Rechazado |
| `List<Int>::new()` | Rechazado |
| `Counter<Int>.count` | Aceptado |
| `block::new(3,5)` | Aceptado |
| `new Person()` | Rechazado |
| `a < b < c` | Rechazado |
| `a ^ b` | Rechazado |
| `a ? b : c ? d : e` | Aceptado |
| `array[1:5:2]` | Aceptado |
| `array[(person::getName)]` | Aceptado |
| `for (;;) {}` | Rechazado |
| `foreach (Person p in people) {}` | Aceptado |
| `foreach (p in people) {}` | Aceptado |
| `foreach (x in condition ? listA : listB) {}` | Aceptado |
| `if (a) {} elif (b) {} else {}` | Aceptado |
| `if (a) {} else if (b) {}` | Rechazado |
| `try {} finally {}` | Aceptado |
| `throw;` | Rechazado |
| `x+ =5;` | Rechazado |
| `getPeople()[0]=person;` | Aceptado |

Se comprobaron además las demás variantes del conjunto de 92 casos. Las pruebas de slicing incluyeron las dos segmentaciones de `a[start::step]`; ambas son reconocibles, como se esperaba antes de aplicar la prioridad acordada. El reconocedor general no genera un AST ni valida los tipos. Para las 50 pruebas específicas se reconstruyeron derivaciones y se aplicaron las prioridades acordadas.

Para reproducir ambas comprobaciones desde la raíz: `python3 tests/check_grammar.py`. El script es un instrumento de validación, no el compilador de MTLang.

## 3. Hallazgos resueltos

### H1. Invocación frente a referencia a tipo genérico

```text
f<Int>(x)
```

La gramática EBNF sin aplicar la política contextual admite dos derivaciones:
- PRIMARY = IDENTIFIER (`f`) y POSTFIX = INVOCATION con argumentos genéricos.
- PRIMARY = GENERIC_TYPE_REF (`f<Int>`) y POSTFIX = INVOCATION sin argumentos genéricos.

La segunda interpretación contradice la regla semántica acordada de que las referencias a tipos genéricos solo se utilizan para acceder a miembros estáticos. **Decisión aprobada:** reconocer GENERIC_TYPE_REF como expresión primaria únicamente si el siguiente token es un punto. Mantiene el acceso a campos estáticos como `Container<Int>.count` y elimina este conflicto. Una invocación por punto sobre un tipo genérico sigue siendo reconocible sintácticamente (por ejemplo, un campo estático de tipo función); si el miembro resulta ser un método estático, se aplica la nueva notación de H5 durante la resolución semántica.

### H2. Argumentos genéricos de una referencia a método seguida de una llamada

```text
Converter::convert<String,Int>
Converter.convert<String,Int>(25)
```

RG_SPEC se asigna a FN_PTR o CTOR_REF cuando forma parte de una referencia. En la revisión 89 se prohíbe la invocación inmediata de FN_PTR; la llamada directa por punto asigna RG_SPEC a INVOCATION. CTOR_REF conserva la invocación inmediata y no permite una segunda lista de argumentos genéricos.

### H3. Constructor de array prohibido

En una versión anterior CTOR_REF utilizaba TYPE, que incluye ARRAY_SPEC; por tanto, el reconocimiento sintáctico admitía `Int[]::new(10)`, aunque el autor rechazó explícitamente esa sintaxis. **Decisión aprobada:** limitar CTOR_REF a un tipo no array mediante IDENTIFIER_CHAIN; la lista RG_SPEC, de existir, ahora sigue a new (H5); la creación de arrays seguirá ocurriendo exclusivamente mediante `block::new(...)` con tipo contextual y todas las dimensiones especificadas. Se modificó CTOR_REF en la EBNF consolidada: la sintaxis con TYPE array queda excluida.

### H4. Alcance de las lambdas

La gramática EBNF pura puede ofrecer dos agrupaciones para `(x) -> x+1` (sumar dentro o fuera del cuerpo). Se propuso abarcar la expresión completa del contexto; el autor confirmó que el cuerpo incluye toda la expresión y rechazó la declaración e invocación inmediata. También aprobó las lambdas como argumentos: el punto y coma termina la instrucción, no la expresión lambda. **Decisión aprobada:** el cuerpo se extiende hasta el delimitador del contexto con la precedencia habitual; se prohíbe la invocación directa de una lambda recién declarada, incluso entre paréntesis. Se mantiene `getFunction()(5)`.

### H5. Argumentos genéricos unificados después de la operación (decisión 77)

El autor aprobó reemplazar la sintaxis de constructores y referencias estáticas de clases genéricas por una sola lista de argumentos detrás de new o del identificador del método:

```ebnf
CTOR_REF = IDENTIFIER_CHAIN "::" "new" [ RG_SPEC ] ;
FN_PTR = ( IDENTIFIER_CHAIN | "this" ) "::" IDENTIFIER [ RG_SPEC ] ;
```

Por ejemplo, List::new<Int>(), List.convert<Int,String>(), List::convert<Int,String>, List::new<Int> y list::convert<String> son reconocibles. Los ejemplos de llamadas directas se han actualizado según H6. Las formas List<Int>::new() y List<Int>::convert<String>() se rechazan. En una invocación de referencia especializada, no se permite una segunda lista de argumentos genéricos; la prioridad de H2 se aplica también a constructores. Las pruebas incluyen genéricos anidados, nombres cualificados, referencias sin invocación, dobles listas inválidas, llamadas ordinarias de instancia y cast/is de tipos genéricos.

La partición entre argumentos de la clase y del método se resuelve semánticamente a partir del receptor, las aridades declaradas y los candidatos; la EBNF no comprueba aridad, sobrecarga ni accesibilidad. Las reglas completas están en la decisión 77 de [semantics-v0.1.md](semantics-v0.1.md). El tipo especializado en una declaración y en campos estáticos mantiene su notación (List<Int> y Counter<Int>.count). Para invocar métodos estáticos de clases genéricas se utiliza la forma unificada por punto (Tipo.metodo<A,...>()); el reconocimiento puramente sintáctico de Tipo<A>.miembro(...) no puede distinguir un método de un campo estático invocable. El filtro semántico futuro hará esa distinción.

### H6. Separación de llamada por punto y referencia a método (decisión 89)

FN_PTR representa una referencia a método y prohíbe su invocación inmediata, incluso parentizada. Math.sqrt(25), Math::sqrt, List.convert<Int,String>() y List::convert<Int,String> son válidos sintácticamente; Math::sqrt(25), (Math::sqrt)(25), person::getName() y List::convert<Int,String>() se rechazan con el filtro contextual H6. La restricción se comprueba tanto en expresiones como en instrucciones y destinos de asignación. Se permite invocar una función ya obtenida mediante fn(25) y se conservan ::new, base::new, block::new, ::cast e ::is. El slicing mantiene la prioridad acordada frente a ::.

La EBNF general permite reconocer inicialmente FN_PTR y sufijos; igual que en H4, una regla contextual de reconocimiento aplica la prohibición. El reconocedor no es un parser definitivo y las pruebas de aridad, tipos y visibilidad quedan para el análisis semántico futuro.

### Revisión 100: clases selladas

La decisión 100 se revisó para incorporar sealed como palabra reservada y modificador exclusivo de clase, mutuamente excluyente con abstract.

```ebnf
CLASS_DEC = [ VIS_SPEC ] [ "abstract" | "sealed" ] "class" COM_SPEC [ IH_SPEC ] ;
```

Diez casos sintácticos adicionales verifican las variantes pública/privada/predeterminada, clases genéricas y herencia, la exclusión mutua, el rechazo en interfaces, enums, métodos y como identificador. La EBNF no comprueba si el tipo base es sellado: el analizador semántico futuro deberá rechazar la derivación de cualquier clase sellada, incluidas las procedentes de bibliotecas y especializaciones genéricas, utilizando sus metadatos. No se añade final.

### H7. Referencias de métodos mediante this (decisión 107)

Se incorpora this como receptor adicional de FN_PTR mediante la producción indicada arriba. Solo se permite this::metodo en métodos de instancia, no en estáticos, constructores ni lambdas. El uso ordinario de this en constructores no cambia. El receptor de la función vinculada es el objeto original. Se mantienen los requisitos de visibilidad y la prohibición de invocación inmediata; siguen excluidas expresiones arbitrarias como getPerson()::getName o this.field::getName. Los nuevos casos prueban estas formas sintácticas y la desambiguación; el contexto válido de this se comprobará en el analizador semántico futuro.

### Revisión 111: expresiones completas en foreach

```ebnf
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" CPT_STM ")" ;
```

Se aprobaron expresiones completas en la sección recorrida; cuatro pruebas adicionales reconocen un ternario sin paréntesis, su variante parentizada, una expresión aditiva y un literal de array. La compatibilidad iterable se verificará semánticamente. En la misma revisión se añadió un conjunto de siete pruebas específicas de segmentación de :: en índices, que consideran las interpretaciones como referencia o slicing y aplican la prioridad acordada. Esto no es un lexer de producción.

Las decisiones 109 y 110 se resuelven semánticamente sin modificar CTOR_BODY ni NUM_LIT: no se admite return en constructores en ningún bloque y se comprueba el valor con signo de los literales negativos. Véase [informe de coherencia](coherence-review.md).

## 4. Casos resueltos mediante reglas de contexto ya aprobadas

- `::` frente a dos separadores de slicing: en caso de ambigüedad dentro de índices, se prioriza el slicing. Una referencia usada como índice se puede parentizar.
- Los símbolos genéricos y relacionales se distinguen durante el análisis sintáctico. No existen operadores bitwise ni comparaciones relacionales encadenadas.
- `f"` inicia un literal interpolado; el texto conserva espacios y escapes, mientras que la expresión entre llaves se analiza en modo código.
- Los operadores compuestos son tokens indivisibles; los espacios y comentarios solo se omiten en modo código.
- La lista de parámetros de una lambda puede ser completamente tipada o completamente no tipada; la declaración ordinaria de variables no admite inferencia.

## 5. Comprobaciones semánticas reservadas para la fase correspondiente

No son fallos de una gramática sintáctica que las siguientes restricciones se comprueben fuera de ella:

- Resolución de paquetes, imports, símbolos y tipos; visibilidad privada de paquete para componentes y de clase para miembros.
- Herencia simple de clases, múltiple de interfaces, clase base primero y raíz Object; métodos virtuales, abstractos y override coherentes; prohibición de derivar de clases sealed.
- Nombres de constructores, accesibilidad y resolución de sobrecargas; constructor público implícito sin parámetros si no se declaró ninguno; inicialización de la clase base.
- Uso de this en miembros de instancia (incluidos indexadores) y constructores, nunca en estáticos; base solo en contextos de instancia válidos; retorno válido según contexto.
- Referencias a funciones y genéricos reificados; tipos de parámetros de foreach y lambdas cuando se omiten; compatibilidad de tipos y conversiones explícitas/implícitas.
- Contexto y rango de dimensiones de block::new; arrays fijos; si los índices son modificables; prohibición de asignar a slices y de setters de Slice.
- Condiciones estrictamente booleanas; evaluación de cortocircuito y de una sola rama ternaria; tipos compatibles de las ramas.
- break/continue dentro de bucles; throw con referencia a Exception; orden y alcance de capturas; clases abstractas no instanciables.
- Igualdad, representación de primitivos, gestión de null, boxing, excepciones, heap, GC y límites de memoria.

## 6. Límites y próximos pasos

Existen detalles aún por decidir en la especificación semántica y de la biblioteca estándar: la representación física de strings/Char, API concreta de Slice, biblioteca matemática, reflexión, punto de entrada y runtime, entre otros. Muchas reglas semánticas correspondientes ya se encuentran aprobadas en la especificación v0.1 en progreso. No se agregaron nuevas características automáticamente. Tampoco se incorporaron sintaxis no acordadas como switch, do-while, restricciones de genéricos, const/readonly u operadores de bits.

Como parte de la consolidación se han mantenido las restricciones originales: FN_PTR admite una cadena de identificadores o this como receptor (decisión 107), pero no una expresión arbitraria; esto no impide usar lambdas o llamadas ordinarias. BASE_ACCESS permite reconocer una forma base.miembro; por decisión 108, la resolución semántica solo permite invocar implementaciones de métodos de la clase base, no leer ni escribir campos mediante base.campo.

Las cuatro cuestiones H1-H4 y las revisiones H5-H7 se comprobaron con 50 casos específicos; en total se superaron 149 comprobaciones: 92 de reconocimiento, 50 de desambiguación y 7 de segmentación de slicing. La EBNF revisada y sus restricciones contextuales constituyen la gramática vigente. La comprobación no demuestra ausencia universal de ambigüedad ni sustituye al futuro lexer/parser. El capítulo 2, que reproduce la gramática completa, está disponible en [PDF](../docs/book/MTLang_02_Gramatica.pdf) y [Markdown](../docs/book/MTLang_02_Gramatica.md), tras la aprobación del autor; corresponde a la revisión histórica previa al cambio de sintaxis genérica. Véase la [nota de revisión del capítulo 2](../docs/book/MTLang_02_Errata_genericos.md) para el cambio posterior.
