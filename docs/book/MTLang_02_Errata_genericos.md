# Capítulo 2 · Revisión de la sintaxis genérica, llamadas y referencias

**Autor:** Dimas de Jesús Veliz Blanco  
**Fecha:** 27 de diciembre de 2026  
**Estado:** decisiones 77 y 89 aprobadas; modificación posterior a la edición de trabajo del capítulo 2.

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
FN_PTR = IDENTIFIER_CHAIN "::" IDENTIFIER [ RG_SPEC ] ;
```

La decisión 89 recupera la intención original del autor: el punto se usa para llamar a métodos, y :: para obtener referencias a métodos. Por ejemplo, Math.sqrt(25) es una llamada y Math::sqrt una referencia; Math::sqrt(25) no es válido. List.convert<Int,String>() es una llamada genérica, mientras que List::convert<Int,String> es una referencia. Se conservan las construcciones especiales ::new, ::cast y ::is.

Los argumentos iniciales especializan la clase cuando el receptor es un tipo; los restantes especializan el método. En una referencia ligada a una instancia, solo se especifican los argumentos del método. La separación se realiza durante la resolución semántica, sin inferencia y con error ante ambigüedad. La forma List<Int> se mantiene para tipos y declaraciones, así como Counter<Int>.count para campos estáticos. Los operadores ::cast, ::is, block::new y base::new conservan su sintaxis.

El reconocedor actualizado superó 72 pruebas de reconocimiento y 43 de desambiguación (115 en total). Consulte [la revisión de coherencia](../../specification/grammar-validation.md) y [la decisión 77](../../specification/semantics-v0.1.md#77-revisión-sintáctica-argumentos-genéricos-después-de-new-o-del-método).

La restricción contextual H6 rechaza la invocación inmediata de FN_PTR, también parentizada, y distingue llamadas y referencias sin cambiar las producciones de declaraciones ni la lista genérica unificada. Véase la [decisión 89](../../specification/semantics-v0.1.md#89-corrección-de-la-distinción-entre-llamada-y-referencia-a-método).

La nota se integrará en una futura revisión del libro. No se ha generado un nuevo PDF ni se ha cerrado la etapa semántica.
