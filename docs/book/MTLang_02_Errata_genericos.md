# Capítulo 2 · Revisiones de sintaxis genérica, llamadas, referencias y clases selladas

**Autor:** Dimas de Jesús Veliz Blanco  
**Fecha:** 27 de diciembre de 2026  
**Estado:** decisiones 77, 89, 100, 107 y 111 aprobadas; modificación posterior a la edición de trabajo del capítulo 2.

El capítulo 2 en PDF y Markdown conserva la edición publicada al cerrar la etapa 02. La versión vigente de la gramática es [grammar.ebnf](../../specification/grammar.ebnf), revisada durante la etapa 03. Esta nota registra explícitamente las diferencias, sin atribuir al manuscrito original una decisión posterior.

| Sintaxis anterior | Sintaxis vigente |
|---|---|
| `List<Int>::new()` | `List::new<Int>()` |
| `List<Int>::new` | `List::new<Int>` |
| `List<Int>::create()` | `List.create<Int>()` |
| `List<Int>::convert<String>()` | `List.convert<Int,String>()` |

Las producciones vigentes son:

```ebnf
CTOR_REF = IDENTIFIER_CHAIN "::" "new" [ RG_SPEC ] ;
FN_PTR = ( IDENTIFIER_CHAIN | "this" ) "::" IDENTIFIER [ RG_SPEC ] ;
```

La decisión 89 recupera la intención original del autor: el punto se usa para llamar a métodos, y :: para obtener referencias a métodos. Por ejemplo, Math.sqrt(25) es una llamada y Math::sqrt una referencia; Math::sqrt(25) no es válido. List.convert<Int,String>() es una llamada genérica, mientras que List::convert<Int,String> es una referencia. Se conservan las construcciones especiales ::new, ::cast y ::is.

Los argumentos iniciales especializan la clase cuando el receptor es un tipo; los restantes especializan el método. En una referencia ligada a una instancia, solo se especifican los argumentos del método. La separación se realiza durante la resolución semántica, sin inferencia y con error ante ambigüedad. La forma List<Int> se mantiene para tipos y declaraciones, así como Counter<Int>.count para campos estáticos. Los operadores ::cast, ::is, block::new y base::new conservan su sintaxis.

El reconocedor actualizado superó 92 pruebas de reconocimiento, 50 de desambiguación y 7 de segmentación de slicing (149 en total). Consulte [la revisión de coherencia](../../specification/grammar-validation.md) y [la decisión 77](../../specification/semantics-v0.1.md#77-revisión-sintáctica-argumentos-genéricos-después-de-new-o-del-método).

La restricción contextual H6 rechaza la invocación inmediata de FN_PTR, también parentizada, y distingue llamadas y referencias sin cambiar las producciones de declaraciones ni la lista genérica unificada. Véase la [decisión 89](../../specification/semantics-v0.1.md#89-corrección-de-la-distinción-entre-llamada-y-referencia-a-método).

### Clases selladas (decisión 100)

Se incorpora sealed como palabra reservada. La producción vigente es:

```ebnf
CLASS_DEC = [ VIS_SPEC ] [ "abstract" | "sealed" ] "class" COM_SPEC [ IH_SPEC ] ;
```

sealed impide que una clase sea utilizada como base y es incompatible con abstract. No se añade final. La comprobación de herencia requiere el análisis semántico y el indicador de sellado se conserva en los metadatos. Se añadieron diez casos de reconocimiento sintáctico que superaron las pruebas; no equivalen a implementar el análisis semántico.

### Referencias mediante this (decisión 107)

FN_PTR admite this como receptor, exclusivamente en métodos de instancia; no en constructores, métodos estáticos o lambdas. Se mantiene this ordinario en constructores. No se admiten expresiones arbitrarias ni invocación inmediata de una referencia obtenida con ::. Las pruebas nuevas de reconocimiento y desambiguación no sustituyen las comprobaciones semánticas de contexto de this.

### Expresiones completas en foreach (decisión 111)

```ebnf
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" CPT_STM ")" ;
```

Se admiten expresiones completas en foreach, incluido un ternario sin necesidad de paréntesis adicionales. Las decisiones 109 y 110 no cambian las producciones de constructores ni de literales: se comprueban semánticamente. La suite incorpora también siete pruebas de segmentación de slicing conforme a la prioridad ya acordada.

Esta nota queda como registro histórico de los cambios posteriores al capítulo 2. El capítulo 3, aprobado el 28 de diciembre de 2026, incluye las revisiones y la gramática vigente en su anexo ([PDF](MTLang_03_Semantica_y_sistema_de_tipos.pdf), [Markdown](MTLang_03_Semantica_y_sistema_de_tipos.md)).
