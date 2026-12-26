# MTLang · Revisión de coherencia de la gramática

**Autor del lenguaje:** Dimas de Jesús Veliz Blanco  
**Estado:** gramática v0.1 consolidada, con las cuatro correcciones aprobadas por el autor.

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
| Casos de reconocimiento sintáctico con resultado esperado | 56/56 |
| Pruebas específicas de las cuatro correcciones | 14/14 |
| Total de pruebas superadas | 70/70 |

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
| `getFunction()(5)` | Aceptado |
| `Map<List<Int>,String>::new()` | Aceptado |
| `Converter.convert<String,Int>(5)` | Aceptado |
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
| `if (a) {} elif (b) {} else {}` | Aceptado |
| `if (a) {} else if (b) {}` | Rechazado |
| `try {} finally {}` | Aceptado |
| `throw;` | Rechazado |
| `x+ =5;` | Rechazado |
| `getPeople()[0]=person;` | Aceptado |

Se comprobaron otras 31 variantes. Las pruebas de slicing incluyeron las dos segmentaciones de `a[start::step]`; ambas son reconocibles, como se esperaba antes de aplicar la prioridad acordada. El reconocedor general no genera un AST ni valida los tipos. Para las 14 pruebas específicas se reconstruyeron derivaciones y se aplicaron las prioridades acordadas.

Para reproducir ambas comprobaciones desde la raíz: `python3 tests/check_grammar.py`. El script es un instrumento de validación, no el compilador de MTLang.

## 3. Hallazgos resueltos

### H1. Invocación frente a referencia a tipo genérico

```text
f<Int>(x)
```

La gramática EBNF sin aplicar la política contextual admite dos derivaciones:
- PRIMARY = IDENTIFIER (`f`) y POSTFIX = INVOCATION con argumentos genéricos.
- PRIMARY = GENERIC_TYPE_REF (`f<Int>`) y POSTFIX = INVOCATION sin argumentos genéricos.

La segunda interpretación contradice la regla semántica acordada de que las referencias a tipos genéricos solo se utilizan para acceder a miembros estáticos. **Decisión aprobada:** reconocer GENERIC_TYPE_REF como expresión primaria únicamente si el siguiente token es un punto. Mantiene `Container<Int>.getDefault()` y elimina este conflicto, sin cambiar la sintaxis visible aprobada.

### H2. Argumentos genéricos de una referencia a método seguida de una llamada

```text
Converter::convert<String,Int>("25")
```

RG_SPEC puede pertenecer a FN_PTR o a INVOCATION. **Decisión aprobada:** si RG_SPEC sigue a una referencia a método, asignarlo prioritariamente a FN_PTR; la invocación posterior no volverá a especificar argumentos de tipo. Esto es consistente con exigir argumentos explícitos al obtener la referencia.

### H3. Constructor de array prohibido

CTOR_REF utiliza TYPE, que incluye ARRAY_SPEC; por tanto, el reconocimiento sintáctico admite `Int[]::new(10)`, aunque el autor rechazó explícitamente esa sintaxis. **Decisión aprobada:** limitar CTOR_REF a un tipo no array mediante IDENTIFIER_CHAIN [ RG_SPEC ]; la creación de arrays seguirá ocurriendo exclusivamente mediante `block::new(...)` con tipo contextual y todas las dimensiones especificadas. Se modificó CTOR_REF en la EBNF consolidada: la sintaxis con TYPE array queda excluida.

### H4. Alcance de las lambdas

La gramática EBNF pura puede ofrecer dos agrupaciones para `(x) -> x+1` (sumar dentro o fuera del cuerpo). Se propuso abarcar la expresión completa del contexto; el autor confirmó que el cuerpo incluye toda la expresión y rechazó la declaración e invocación inmediata. También aprobó las lambdas como argumentos: el punto y coma termina la instrucción, no la expresión lambda. **Decisión aprobada:** el cuerpo se extiende hasta el delimitador del contexto con la precedencia habitual; se prohíbe la invocación directa de una lambda recién declarada, incluso entre paréntesis. Se mantiene `getFunction()(5)`.

## 4. Casos resueltos mediante reglas de contexto ya aprobadas

- `::` frente a dos separadores de slicing: en caso de ambigüedad dentro de índices, se prioriza el slicing. Una referencia usada como índice se puede parentizar.
- Los símbolos genéricos y relacionales se distinguen durante el análisis sintáctico. No existen operadores bitwise ni comparaciones relacionales encadenadas.
- `f"` inicia un literal interpolado; el texto conserva espacios y escapes, mientras que la expresión entre llaves se analiza en modo código.
- Los operadores compuestos son tokens indivisibles; los espacios y comentarios solo se omiten en modo código.
- La lista de parámetros de una lambda puede ser completamente tipada o completamente no tipada; la declaración ordinaria de variables no admite inferencia.

## 5. Comprobaciones semánticas reservadas para la fase correspondiente

No son fallos de una gramática sintáctica que las siguientes restricciones se comprueben fuera de ella:

- Resolución de paquetes, imports, símbolos y tipos; visibilidad privada de paquete para componentes y de clase para miembros.
- Herencia simple de clases, múltiple de interfaces, clase base primero y raíz Object; métodos virtuales, abstractos y override coherentes.
- Nombres de constructores, accesibilidad y resolución de sobrecargas; constructor público implícito sin parámetros si no se declaró ninguno; inicialización de la clase base.
- Uso de this en miembros de instancia (incluidos indexadores) y constructores, nunca en estáticos; base solo en contextos de instancia válidos; retorno válido según contexto.
- Referencias a funciones y genéricos reificados; tipos de parámetros de foreach y lambdas cuando se omiten; compatibilidad de tipos y conversiones explícitas/implícitas.
- Contexto y rango de dimensiones de block::new; arrays fijos; si los índices son modificables; prohibición de asignar a slices y de setters de Slice.
- Condiciones estrictamente booleanas; evaluación de cortocircuito y de una sola rama ternaria; tipos compatibles de las ramas.
- break/continue dentro de bucles; throw con referencia a Exception; orden y alcance de capturas; clases abstractas no instanciables.
- Igualdad, representación de primitivos, gestión de null, boxing, excepciones, heap, GC y límites de memoria.

## 6. Límites y próximos pasos

Existen detalles aún por decidir en la especificación semántica y de la biblioteca estándar: tipos por valor exactos, reglas de conversión y desbordamiento, representación de strings/Char, el contrato de Slice, iterables, reflexión, captura de variables de lambdas, biblioteca matemática, punto de entrada, entre otros. No se agregaron nuevas características automáticamente. Tampoco se incorporaron sintaxis no acordadas como switch, do-while, restricciones de genéricos, const/readonly u operadores de bits.

Como parte de la consolidación se han mantenido las restricciones originales: FN_PTR admite una cadena de identificadores como receptor, no una expresión arbitraria (por ejemplo, `this::getName` todavía no está contemplada); esto no impide usar lambdas o llamadas ordinarias. BASE_ACCESS permite leer/invocar miembros base; asignar directamente a un campo con `base.campo = valor` no coincide con EIDENTIFIER_CHAIN. No se consideran conflictos con las funcionalidades expresamente aprobadas, pero son cuestiones opcionales para revisar si el autor desea extenderlas.

Las cuatro cuestiones H1-H4 se resolvieron y comprobaron con 14 casos adicionales. La EBNF y sus restricciones contextuales son la base acordada de la etapa 02. La comprobación no demuestra ausencia universal de ambigüedad ni sustituye al futuro lexer/parser. El capítulo 2, que reproduce la gramática completa, está disponible en [PDF](../docs/book/MTLang_02_Gramatica.pdf) y [Markdown](../docs/book/MTLang_02_Gramatica.md), tras la aprobación del autor.
