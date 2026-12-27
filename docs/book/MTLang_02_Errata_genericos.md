# Capítulo 2 · Revisión de la sintaxis genérica

**Autor:** Dimas de Jesús Veliz Blanco  
**Fecha:** 27 de diciembre de 2026  
**Estado:** decisión 77 aprobada; modificación posterior a la edición de trabajo del capítulo 2.

El capítulo 2 en PDF y Markdown conserva la edición publicada al cerrar la etapa 02. La versión vigente de la gramática es [grammar.ebnf](../../specification/grammar.ebnf), revisada durante la etapa 03. Esta nota registra explícitamente las diferencias, sin atribuir al manuscrito original una decisión posterior.

| Sintaxis anterior | Sintaxis vigente |
|---|---|
| `List<Int>::new()` | `List::new<Int>()` |
| `List<Int>::new` | `List::new<Int>` |
| `List<Int>::create()` | `List::create<Int>()` |
| `List<Int>::convert<String>()` | `List::convert<Int,String>()` |

Las producciones vigentes son:

```ebnf
CTOR_REF = IDENTIFIER_CHAIN "::" "new" [ RG_SPEC ] ;
FN_PTR = IDENTIFIER_CHAIN "::" IDENTIFIER [ RG_SPEC ] ;
```

Los argumentos iniciales especializan la clase cuando el receptor es un tipo; los restantes especializan el método. En una referencia ligada a una instancia, solo se especifican los argumentos del método. La separación se realiza durante la resolución semántica, sin inferencia y con error ante ambigüedad. La forma List<Int> se mantiene para tipos y declaraciones, así como Counter<Int>.count para campos estáticos. Los operadores ::cast, ::is, block::new y base::new conservan su sintaxis.

El reconocedor actualizado superó 66 pruebas de reconocimiento y 29 de desambiguación (95 en total). Consulte [la revisión de coherencia](../../specification/grammar-validation.md) y [la decisión 77](../../specification/semantics-v0.1.md#77-revisión-sintáctica-argumentos-genéricos-después-de-new-o-del-método).

La nota se integrará en una futura revisión del libro. No se ha generado un nuevo PDF ni se ha cerrado la etapa semántica.
