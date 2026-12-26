# Construyendo un lenguaje de programación desde cero

**Dimas de Jesús Veliz Blanco**

MTLang · Cuaderno de ingeniería

**Etapa 01 — Origen y diseño conceptual**

Primera edición de trabajo · 26 de diciembre de 2026

<!-- pagebreak -->

# Índice

| Sección | Página |
|---|---:|
| Nota editorial | 2 |
| 1. Origen y motivación | 3 |
| 2. El manuscrito como punto de partida | 4 |
| 3. Decisiones de diseño: tipos y objetos | 5 |
| 4. Decisiones de diseño: ejecución y expresiones | 6 |
| 5. Arquitectura del ecosistema | 7 |
| 6. Cierre de etapa y siguiente objetivo | 8 |
| Anexo A. Manuscrito: unidad y componentes | 9 |
| Anexo B. Manuscrito: instrucciones y literales | 10 |

## Nota editorial

Este cuaderno acompaña el desarrollo de MTLang, nombre provisional de un lenguaje de programación concebido por Dimas de Jesús Veliz Blanco. El libro se escribirá por etapas, al mismo ritmo que el diseño y la implementación: cada entrega se cerrará cuando se alcance el objetivo correspondiente.

Esta primera edición no es todavía una especificación normativa ni un manual de uso. Recoge la conversación de recuperación del proyecto y las dos fotografías de la gramática manuscrita. No se presupone que exista un compilador, una máquina virtual o una biblioteca funcional: su implementación queda por delante.

En las páginas siguientes, las decisiones **confirmadas** reflejan acuerdos explícitos con el autor; las **propuestas** son alternativas técnicas aún revisables; y los asuntos **pendientes** requieren diseño, validación o implementación.

Los ejemplos de notación y bytecode, cuando aparezcan, son ilustrativos. No constituyen una sintaxis o un conjunto de instrucciones ya implementados.

<!-- pagebreak -->

# 1. Origen y motivación

El origen de MTLang se remonta a una etapa en la que el autor, de aproximadamente treinta años, compartía tiempo y conocimientos de informática con un adolescente llamado Mateo, entre los catorce y los dieciséis años.

El objetivo no era únicamente enseñarle a programar. Se trataba también de mostrarle que una persona, desde su propia casa, podía comprender y construir un lenguaje de programación. El nombre MTLang surgió como una referencia a aquel alumno; por ahora se conserva como nombre interno del proyecto, sin compromiso de mantenerlo en una futura publicación.

## De la teoría a la herramienta

El autor escribía pequeños panfletos didácticos y presentó los fundamentos antes de abordar el diseño del lenguaje. El itinerario que ambos describieron en la conversación fue aproximadamente el siguiente:

- Alfabetos, cadenas y lenguajes formales.
- Autómatas finitos y reconocimiento de cadenas.
- Expresiones regulares y gramáticas.
- Análisis léxico y sintáctico.
- Diseño de un lenguaje propio.

La conexión matemática es esencial: un lenguaje formal es un conjunto de cadenas sobre un alfabeto, mientras que una gramática describe cómo construir determinadas cadenas válidas. Los autómatas permiten estudiar cómo reconocer conjuntos de cadenas. En un compilador, estos conceptos reaparecen al identificar tokens y analizar sus estructuras.

## La recuperación del proyecto

Los panfletos originales ya no se encuentran disponibles. Se conservan, en cambio, dos fotografías de las reglas manuscritas. En diciembre de 2026 se retomó el proyecto con el propósito de completar el lenguaje y documentar las decisiones de ingeniería durante su desarrollo.

Este libro conserva el contexto pedagógico como punto de partida, pero su enfoque será fundamentalmente técnico: explicar cómo se pasa de una gramática a un sistema capaz de procesar y ejecutar programas.

<!-- pagebreak -->

# 2. El manuscrito como punto de partida

La gramática utiliza una notación semejante a EBNF, con alternativas, repetición y elementos opcionales. Su sintaxis es de tradición C-like, con influencias de Java y C# y, en particular, del slicing de Python.

La primera hoja visible (anexo A) comienza con la unidad de compilación y contiene reglas de importaciones, paquetes, componentes, enumeraciones, interfaces, clases, tipos genéricos, constructores y declaraciones. La segunda (anexo B) desarrolla bucles, cadenas de acceso y llamadas, funciones, lambdas, referencias a funciones, literales e indexación.

## Fragmentos reconocibles

Las siguientes líneas son una transcripción parcial, normalizada en espacios, de producciones legibles. No representan la gramática completa.

```text
UNIT : IMPORT_LIST? PACKAGE_NAME? COMPONENT
COMPONENT : ENUM_DEF | INTERFACE_DEF | CLASS_DEF

LOOP : WHILE_LP | FOR_LP | FOREACH_LP
FN_DEC : FN_SPEC EFN_BODY
FN_PTR : IDENTIFIER_CHAIN :: IDENTIFIER
```

En las hojas también se distinguen la palabra reservada `constructor`, las referencias de función con `::`, el retorno con `return` y la posibilidad de un cuerpo de función en forma de lambda.

## Lo que aún no sabemos

Algunas anotaciones y expresiones son difíciles de leer por los pliegues y la iluminación. No se ha comprobado si reglas como `Object`, la inferencia de tipos o todos los operadores están definidas expresamente. Tampoco se ha establecido la precedencia completa de operadores ni la semántica de cada literal.

La etapa de digitalización tendrá que mantener las reglas originales, señalar las partes dudosas y separar las correcciones propuestas. Las fotografías completas se incluyen al final para permitir el contraste con la fuente.

<!-- pagebreak -->

# 3. Decisiones de diseño: tipos y objetos

Las decisiones siguientes fueron confirmadas durante la recuperación del proyecto, salvo donde se indica expresamente otro estado.

| Aspecto | Estado y decisión |
|---|---|
| Tipado | **Confirmado.** Estático y fuerte. La inferencia se admite si la gramática original la contemplaba; debe verificarse. |
| Tipos por valor | **Confirmado.** Un conjunto de tipos incorporados por el lenguaje; el usuario no puede definir nuevos tipos por valor. |
| Tipos por referencia | **Confirmado.** Los objetos de clases son referencias y toda referencia puede ser `null`. |
| Clase raíz | **Confirmado.** Existirá `Object`, aunque falta contrastarlo con el manuscrito. |
| Genéricos | **Confirmado.** Reificados, en la línea de C#, sin borrado de los argumentos de tipo en ejecución. |
| Herencia | **Confirmado.** Una sola clase base; múltiples interfaces permitidas; clases abstractas admitidas. |
| Polimorfismo | **Confirmado.** Al estilo de C#: los métodos no son virtuales por defecto. |
| Sobrecarga | **Confirmado.** Métodos diferenciados por sus firmas; no únicamente por el tipo de retorno. |
| Boxing y unboxing | **Preferencia.** Automático, como C#; conversión mediante un método explícito como alternativa si fuese necesario. |
| Strings | **Confirmado.** Inmutables. |
| Igualdad | **Confirmado.** `==` compara valores para primitivos y strings; referencias para otros objetos. `equals()` permite expresar igualdad de contenido. |

## Consecuencias

Conservar la identidad de los tipos genéricos en ejecución permitirá distinguir, por ejemplo, distintas instanciaciones de un mismo tipo parametrizado. El modelo de objetos y sus reglas de asignabilidad deberán representar esa información sin imponer todavía una estrategia concreta de generación de código.

La lista exacta de tipos primitivos, los tamaños, la representación Unicode, los valores predeterminados y una posible política de boxing se definirán en la especificación formal. No son decisiones cerradas en esta entrega.

<!-- pagebreak -->

# 4. Decisiones de diseño: ejecución y expresiones

| Aspecto | Estado y decisión |
|---|---|
| Memoria | **Confirmado.** Gestión automática mediante recolección de basura. |
| Excepciones | **Confirmado.** No comprobadas, como C#: no se exige declararlas ni capturarlas. |
| Funciones | **Confirmado.** Ciudadanos de primera clase; las funciones nombradas pertenecen a clases. Se contemplan funciones anónimas. |
| Arrays | **Confirmado.** Tamaño fijo. Las colecciones dinámicas corresponden a la biblioteca estándar. |
| Slicing | **Confirmado.** Devuelve una copia y no una vista sobre la colección original. |
| Conversiones numéricas | **Confirmado.** Implícitas si no hay pérdida de información y explícitas si existe riesgo de pérdida. |
| Concurrencia | **Fuera del alcance inicial.** Sin un modelo de concurrencia ni `async/await` en la primera etapa. |
| Sobrecarga de operadores | **Opcional.** Deseable, pero negociable. |
| Constantes y readonly | **Opcional.** Posible incorporación tras evaluar su coste. |
| Reflexión | **Deseable.** Es un reto central aún sin solución de implementación elegida. |

## Implicaciones del diseño

Que las funciones sean valores implica que puedan almacenarse, pasarse como parámetros y devolverse. Las closures con captura léxica son una propuesta natural, pero quedan por concretar sus reglas de captura.

El slicing deberá especificar, entre otras cosas, el tratamiento de límites omitidos, índices negativos, paso y profundidad de copia. Se propuso seguir la semántica de Python, con inicio inclusivo, fin exclusivo y copia superficial. El único compromiso definitivo, por ahora, es que el resultado no sea una vista.

La regla de conversiones tampoco debe confundirse con una mera comparación de tamaños. Por ejemplo, un entero de 64 bits no siempre se representa exactamente en un float de 64 bits. Será necesario establecer una matriz de conversiones y reglas para desbordamientos.

<!-- pagebreak -->

# 5. Arquitectura del ecosistema

El objetivo confirmado es construir un lenguaje, un compilador, una máquina virtual configurable, una vía de compilación nativa, una biblioteca estándar y un gestor de paquetes. Los programas podrán distribuirse como ejecutables o como bibliotecas reutilizables.

## Una arquitectura propuesta

```text
Código fuente
     |
Lexer -> Parser -> Análisis semántico
     |
Representación intermedia (IR)
     |
     +-- Backend bytecode -> VM de pila
     |
     +-- Backend nativo   -> Código máquina

Servicios de runtime:
GC | objetos | tipos | excepciones | metadatos

Biblioteca estándar y gestor de paquetes
```

La IR común y el runtime compartido conceptualmente son sugerencias de arquitectura, no requisitos aprobados ni componentes existentes. La IR permitiría desacoplar el análisis del lenguaje de los destinos de compilación.

## Máquina virtual y recursos

La VM será basada en pila. Se propone separar una pila de llamadas de las pilas de operandos de sus frames. Un ejemplo conceptual de configuración sería:

```bash
mtvm --max-memory=512M --max-heap=256M app.mtb
```

Los nombres y opciones son ilustrativos. La RAM total incluye más que el heap: pilas, metadatos, código y recursos del runtime. Se propone un límite interno para el heap y, para una cota real del proceso, límites del sistema operativo (por ejemplo, cgroups o contenedores en Linux). La vía nativa también debe respetar el modelo de memoria gestionada.

## Reflexión

Una posibilidad consiste en conservar metadatos de tipos, miembros, modificadores, argumentos genéricos y referencias a código. La API de reflexión consultaría esos metadatos en ejecución. Quedan por decidir su formato, visibilidad, coste y alcance tanto en la VM como en el modo nativo.

<!-- pagebreak -->

# 6. Cierre de etapa y siguiente objetivo

## Resultado de la etapa 01

La recuperación del proyecto ha permitido definir su motivación, su alcance y un núcleo sustancial de decisiones semánticas. Las dos fotografías han sido recuperadas y se preservan como fuentes primarias. La gramática completa aún no ha sido digitalizada ni validada.

Esta etapa queda registrada como diseño conceptual acordado, no como una implementación terminada.

## Etapa 02: digitalización de la gramática

El siguiente objetivo propuesto es reconstruir la notación manuscrita en un archivo editable y verificable. Antes de diseñar el parser, deberá distinguirse entre lo transcrito, lo ilegible y lo que se quiera modificar.

Criterios de cierre propuestos:

- Transcribir todas las producciones legibles de ambas hojas.
- Marcar explícitamente los símbolos o líneas cuya lectura sea incierta.
- Identificar reglas no definidas, inconsistencias y precedencias pendientes.
- Contrastar las reglas con las decisiones semánticas de esta primera entrega.
- Revisar y aprobar las correcciones con el autor, sin sustituir silenciosamente la sintaxis original.

Tras alcanzar ese objetivo se elaborará únicamente el resumen de la etapa correspondiente.

## Etapas posteriores (plan provisional)

La especificación formal, el lexer y parser, el análisis semántico, la IR, el bytecode, la máquina virtual, el garbage collector, la biblioteca estándar, el backend nativo y el gestor de paquetes se abordarán progresivamente. Su orden puede ajustarse conforme surjan requisitos técnicos.

## Fuentes de esta entrega

Conversación de recuperación y diseño de MTLang con su autor, diciembre de 2026; dos fotografías de los manuscritos originales, reproducidas sin recorte en los anexos A y B. La fecha exacta de confección de las hojas no fue establecida.

<!-- pagebreak -->

# Anexo A. Manuscrito: unidad y componentes

![Manuscrito original: unidad, paquetes, clases, interfaces y tipos](../manuscripts/hoja-a.webp)

Fotografía original del autor. La numeración A/B responde al orden lógico de lectura adoptado en esta edición; no acredita el orden físico original de las hojas.

<!-- pagebreak -->

# Anexo B. Manuscrito: instrucciones y literales

![Manuscrito original: bucles, llamadas, funciones y literales](../manuscripts/hoja-b.webp)

Fotografía original del autor. Reproducción íntegra, sin recorte ni retoque.
