# MTLang

Un lenguaje de programación de tipado estático y fuerte, diseñado por **Dimas de Jesús Veliz Blanco**. MTLang es su nombre provisional. El objetivo es construir desde cero un lenguaje, su compilador, una máquina virtual basada en pila, un runtime con garbage collector, una biblioteca estándar, un backend nativo y un gestor de paquetes.

## Estado actual

La gramática v0.1 se consolidó a partir de los manuscritos originales y 72 pasos de revisión; después se revisó la sintaxis genérica y la distinción entre llamada y referencia en las decisiones 77 y 89 y se incorporó sealed en la decisión 100 y this::metodo en la decisión 107 y las expresiones completas de foreach en la decisión 111. Se superaron 92 pruebas de reconocimiento, 50 de desambiguación y 7 de segmentación de slicing (149 en total). Las 111 decisiones semánticas están aprobadas y el capítulo 3 fue aprobado por el autor el 28 de diciembre de 2026. Se inicia el diseño del lexer (etapa 04). No hay todavía un compilador, lexer de producción, máquina virtual ni biblioteca estándar implementados.

### Características acordadas

- Sintaxis C-like, clases, interfaces, herencia simple, clases abstractas y selladas (`sealed`), y genéricos reificados.
- Funciones de primera clase, lambdas expresivas sin clausuras, referencias a métodos (incluidos los de instancia y `this::metodo` desde métodos de instancia) y constructores.
- Arrays de tamaño fijo, slicing de lectura inspirado en Python e indexadores personalizados.
- Tipado estático, sin inferencia general en declaraciones; tipado contextual de parámetros de lambdas y foreach, adaptación de literales numéricos y tipado de literales de arrays.
- Excepciones no comprobadas, strings inmutables y manejo automático de memoria previsto.
- Instanciación con `Person::new(...)` y `List::new<Int>()`; métodos estáticos genéricos con `List.convert<Int,String>()`, referencias a métodos con `List::convert<Int,String>`; arrays con `block::new(...)`; conversiones explícitas mediante `Tipo::cast(...)`.

Ejemplo meramente ilustrativo de sintaxis (no ejecutable aún):

```java
package example;

public class Program {
    public static Int square(Int x) -> x * x;
}
```

## Documentación y pruebas

- [Gramática EBNF v0.1](specification/grammar.ebnf)
- [Revisión de coherencia y restricciones contextuales](specification/grammar-validation.md)
- [Especificación semántica v0.1 (en progreso)](specification/semantics-v0.1.md)
- [Revisión de coherencia de la etapa 03 y pendientes de implementación](specification/coherence-review.md)
- [Capítulo 1: origen y diseño conceptual (Markdown)](docs/book/MTLang_01_Diseno_conceptual.md)
- [Capítulo 1 (PDF)](docs/book/MTLang_01_Diseno_conceptual.pdf)
- [Capítulo 2: gramática formal, edición histórica (Markdown)](docs/book/MTLang_02_Gramatica.md)
- [Capítulo 2 (PDF, edición histórica)](docs/book/MTLang_02_Gramatica.pdf)
- [Revisiones posteriores del capítulo 2: genéricos, referencias y sealed](docs/book/MTLang_02_Errata_genericos.md)
- [Capítulo 3: semántica y sistema de tipos (Markdown, edición aprobada)](docs/book/MTLang_03_Semantica_y_sistema_de_tipos.md)
- [Capítulo 3 (PDF, edición aprobada)](docs/book/MTLang_03_Semantica_y_sistema_de_tipos.pdf)
- [Escaneo original](docs/manuscripts/grammar-scan.pdf)
- [Pruebas reproducibles de la gramática](tests/check_grammar.py)

Desde la raíz del proyecto:

```sh
python3 tests/check_grammar.py
```

El reconocedor de pruebas no es el parser definitivo. La documentación se irá ampliando al cerrar cada etapa.

## Hoja de ruta

1. Diseño conceptual (completado).
2. Digitalización, revisión y consolidación de la gramática (completado; capítulo 2 publicado).
3. Especificación semántica y sistema de tipos (etapa completada; decisiones 01–111 aprobadas, revisión de coherencia resuelta, capítulo 3 publicado).
4. Lexer, parser y AST (en curso: inicio del diseño del lexer).
5. Análisis semántico, IR y bytecode.
6. Runtime, VM de pila y garbage collector.
7. Biblioteca estándar.
8. Compilación nativa.
9. Gestor de paquetes.

Las etapas y su orden podrán ajustarse conforme avance el trabajo. El repositorio es público; por ahora no se ha elegido una licencia de distribución.
