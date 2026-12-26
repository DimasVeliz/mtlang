# MTLang · Especificación semántica v0.1 (en progreso)

**Autor del lenguaje:** Dimas de Jesús Veliz Blanco  
**Etapa:** 03, especificación semántica y sistema de tipos  
**Estado:** checkpoint de trabajo, decisiones 01–22 aprobadas; no es una especificación completa ni una implementación.  
**Fecha del checkpoint:** 26 de diciembre de 2026.

La gramática formal v0.1 está disponible en [grammar.ebnf](grammar.ebnf). Esta especificación desarrolla su significado sin cambiar silenciosamente la sintaxis. Los ejemplos son ilustrativos: no existe aún compilador, runtime ni biblioteca estándar ejecutable.

## 01. Tipos numéricos primitivos

| Tipo | Tamaño | Representación |
|---|---:|---|
| Byte | 8 bits | Entero sin signo |
| Short | 16 bits | Entero con signo |
| Int | 32 bits | Entero con signo |
| Long | 64 bits | Entero con signo |
| Float | 32 bits | IEEE 754 |
| Double | 64 bits | IEEE 754 |

No se incorporan inicialmente tipos enteros sin signo adicionales, números complejos ni precisión arbitraria como primitivas. Las dos últimas extensiones podrían pertenecer a la biblioteca estándar.

## 02. Bool y Char

Bool representa true y false con 8 bits; es independiente de los tipos numéricos. No se admiten conversiones implícitas entre booleanos y números ni conversiones de Int a Bool al estilo de C: se utiliza, por ejemplo, x != 0.

Char representa un valor escalar Unicode de 32 bits (no una unidad UTF-16).

## 03. Tipado de literales numéricos

Un literal entero sin tipo esperado adopta Int si cabe en su rango y Long en caso contrario, si es representable. Los literales con parte decimal o exponente adoptan Double por defecto. Cuando exista un tipo numérico esperado, el literal puede adoptar directamente ese tipo, comprobando el rango y aplicando el redondeo IEEE 754 correspondiente para punto flotante.

```java
Byte b = 255;
Short s = 300;
Long l = 42;
Float f = 3.14;
Double d = 3.14;
```

No se incorporan sufijos de tipos numéricos. El signo negativo es un operador unario según la gramática. Los detalles de diagnóstico de literales fuera de rango y del mínimo entero con signo se concretarán al implementar el análisis léxico/semántico.

## 04. Conversiones numéricas implícitas

Solo se permiten cuando no existe pérdida de precisión para todos los valores del tipo de origen. Además de la identidad de tipo:

| Origen | Destinos permitidos |
|---|---|
| Byte | Short, Int, Long, Float, Double |
| Short | Int, Long, Float, Double |
| Int | Long, Double |
| Long | ninguno |
| Float | Double |
| Double | ninguno |

Int a Float y Long a Double no son conversiones implícitas. Las reglas de tipado contextual de literales no constituyen una conversión implícita de una expresión ya tipada.

## 05. Conversiones numéricas explícitas

Mediante Tipo::cast(expresión):

- Entero a entero: comprobar rango.
- Punto flotante a entero: truncar hacia cero y comprobar el rango de destino. NaN e infinito no admiten conversión a entero.
- Entero a punto flotante y Double a Float: redondear según IEEE 754.
- OverflowException si una conversión a entero desborda el destino. No hay desbordamientos enteros silenciosos.

## 06. Promoción numérica

Se elige un tipo común que pueda representar ambos operandos sin pérdida para todos los valores de sus tipos. En operaciones entre enteros se utiliza como mínimo Int. Si no existe un tipo común adecuado se exige una conversión explícita.

| Operand types | Tipo resultante |
|---|---|
| Byte + Byte | Int |
| Short + Short | Int |
| Int + Long | Long |
| Short + Float | Float |
| Int + Float | Double |
| Float + Double | Double |
| Long + Float / Double | Error sin conversión explícita |

## 07. Aritmética, división y desbordamiento

La división entera trunca hacia cero; el resto conserva el signo del dividendo. El desbordamiento aritmético entero produce OverflowException; la división entera por cero produce DivideByZeroException. Float y Double mantienen la semántica IEEE 754, incluidos NaN e infinito.

## 08. Asignaciones compuestas

Los operadores compuestos respetan las mismas promociones y conversiones que una operación ordinaria seguida de una asignación. El destino se evalúa una sola vez.

```java
Int x = 10;
x += 5; // válido

Byte b = 10;
// b += 5; // error de compilación
b = Byte::cast(b + 5);
```

No se introduce una conversión implícita especial de estrechamiento.

## 09. Char y conversiones

Char es independiente de la aritmética numérica. Se acordaron conversiones explícitas entre Char e Int mediante ::cast, después de valorar y descartar métodos específicos toNum/fromNum para esta operación. Char::cast comprueba el valor escalar Unicode, incluidos los límites y la exclusión de surrogates.

```java
Int code = Int::cast('A'); // 65
Char c = Char::cast(66);   // 'B'
Int::cast('7');            // 55, no 7
```

Interpretar un carácter como dígito numérico corresponde a la biblioteca estándar. El orden Unicode de comparación se propuso con el modelo inicial; la decisión final explícita se centró en el mecanismo de conversión. No se añade aritmética de Char.

## 10. String

String es una referencia inmutable a una secuencia conceptual de valores escalares Unicode. Su longitud se mide en valores escalares, el índice devuelve Char y el slice devuelve String. Se admiten índices negativos; el slice es de lectura. El operador == entre strings compara contenido Unicode exacto y + concatena strings. No es posible modificar un carácter individual.

La codificación física se decidirá al diseñar el runtime.

## 11. Conversión a texto

La concatenación mediante + exige dos strings. La interpolación f"..." convierte automáticamente las expresiones a texto. Object proporciona toString() virtual y los primitivos ofrecen toString() sin boxing obligatorio.

Concatenar o interpolar referencias null produce NullReferenceException; el programador puede comprobar null explícitamente de antemano.

## 12. Valores predeterminados e inicialización

Campos y elementos de arrays: números = 0, Bool = false, Char = U+0000, referencias = null. Para enumeraciones se aplica la regla 13.

Las variables locales necesitan asignación definitiva antes de su primera lectura; el análisis semántico debe comprobar los caminos que conducen a esa lectura. Se permite declarar una variable local sin inicializador y asignarla posteriormente.

## 13. Enumeraciones

Tipos nominales por valor, representación interna de 32 bits y ordinales consecutivos desde cero. El valor predeterminado es el primer elemento. Solo igualdad/desigualdad con valores de la misma enumeración, sin aritmética ni conversiones numéricas implícitas o explícitas; no admiten null.

Son la excepción controlada a la prohibición de crear tipos por valor arbitrarios.

## 14. Igualdad y desigualdad

- Numéricos: comparación de valores con las promociones permitidas; punto flotante según IEEE 754.
- Bool, Char y enum: comparación de valores dentro del tipo compatible.
- String: contenido Unicode exacto cuando el operador está estáticamente determinado como comparación de strings.
- Los demás objetos: identidad de referencia.
- null se puede comparar de manera segura, incluidas las referencias de tipo String.

El significado de == y != se determina estáticamente. Dos variables estáticas de tipo Object que contienen strings se comparan por identidad, no por contenido. Para comparar contenido de objetos se usa equals() virtual.

## 15. Métodos fundamentales de Object

Object será la clase raíz y proporcionará:

```java
public virtual Bool equals(Object other);
public virtual Int hashCode();
public virtual String toString();
```

Implementación predeterminada: equals compara identidad, hashCode devuelve un hash estable durante la vida del objeto y toString su nombre de tipo cualificado. Dos objetos iguales mediante equals deben tener el mismo hashCode. Las clases podrán sobrescribir los métodos. Las firmas anteriores son un contrato de API, no declaraciones abstractas que deban copiarse literalmente al código fuente de Object.

## 16. Boxing y unboxing

El boxing de tipos por valor a Object es implícito. El unboxing siempre es explícito mediante ::cast y exige coincidencia exacta del tipo empaquetado. NullReferenceException para unboxing de null; InvalidCastException para un tipo incorrecto.

```java
Object obj = 42;
Int x = Int::cast(obj);   // válido
Long y = Long::cast(obj); // InvalidCastException
```

Convertir este Int empaquetado a Long exige desempaquetar primero y convertir después.

## 17. Igualdad de valores empaquetados

Cada boxing crea conceptualmente un objeto independiente. == entre referencias Object compara identidad; equals en objetos empaquetados compara tanto el tipo original como el valor.

```java
Object a = 42;
Object b = 42;
a == b;      // false
a.equals(b); // true

Long n = 42;
Object c = n;
a.equals(c); // false
```

Las reglas específicas de equals/hashCode de NaN y los ceros con signo quedan por concretar para garantizar el contrato de las colecciones, sin alterar la semántica IEEE 754 de ==.

## 18. Conversiones entre referencias

Conversión implícita de clase derivada a base, a interfaz implementada o de una referencia a Object. Conversión explícita y comprobada de base a derivada o entre interfaces compatibles en ejecución. La incompatibilidad en ejecución produce InvalidCastException. Convertir null a un tipo por referencia devuelve null. No se modifica la identidad ni el objeto original.

## 19. Comprobación de tipos con ::is

Devuelve Bool, comprueba el tipo real en ejecución y no realiza conversiones numéricas. Reconoce subclases, interfaces y argumentos genéricos reificados. Null devuelve false. Un tipo incompatible devuelve false y no una excepción.

```java
Object obj = 42;
Int::is(obj);    // true
Long::is(obj);   // false
Object::is(obj); // true
```

## 20. Arrays invariantes

String[] no es asignable a Object[]; sí a Object. Se exige coincidencia exacta del tipo elemento para compatibilidad entre arrays, evitando escrituras inseguras. Arrays de arrays, fijos; block::new usa el tipo esperado del miembro izquierdo y exige todas las dimensiones. Slicing devuelve una copia, exclusivamente de lectura.

## 21. Clases e interfaces genéricas invariantes

Los argumentos de tipo quedan reificados. List<Student> no es asignable a List<Person>, aunque Student derive de Person. Se permiten valores de subtipos de T dentro de colecciones de T: una List<Person> puede contener Student y Teacher. No se incorporan inicialmente covarianza/contravarianza ni modificadores in/out de parámetros genéricos. Se admiten argumentos por valor y referencia.

## 22. Compatibilidad de tipos de funciones

Function y Action son invariantes. Las asignaciones entre valores de tipo función exigen coincidencia exacta de cantidad, orden y tipo de parámetros y tipo de retorno. No hay covarianza del retorno ni contravarianza de parámetros.

| Tipo | Firma |
|---|---|
| Function<Int> | () -> Int |
| Function<Int,Bool> | (Int) -> Bool |
| Function<Int,Int,Double> | (Int, Int) -> Double |
| Action | () -> void |
| Action<String> | (String) -> void |

Function usa el último argumento de tipo como retorno; Action representa operaciones sin retorno.

## Punto de reanudación (pendiente de decisión 23)

**La decisión 22 está aprobada.** Continuar desde el punto 23: resolución de referencias a métodos y tipado contextual de lambdas, incluyendo compatibilidad inicial de firmas con Function/Action, sobrecargas, parámetros inferidos y retorno de la expresión. No se ha aprobado todavía una regla concreta para estos casos. Revisar una cuestión a la vez con el autor.

Otros asuntos pendientes de la etapa 03, sin asumir decisiones: reglas de captura léxica de variables; contrato de equals/hashCode de punto flotante; ámbito, ocultamiento y asignación definitiva; resolución de símbolos, imports y sobrecargas; argumentos genéricos y su validez; herencia y miembros abstractos/virtuales; inicialización de objetos y campos estáticos; contratos de arrays, Slice, indexadores e iteración; flujo y excepciones; reflexión y metadatos; punto de entrada, API estándar y semántica de ejecución. El diseño del heap, GC y VM se realizará en sus etapas correspondientes.

No se ha cerrado la etapa 03 ni generado el capítulo 3 en PDF. Se documentará cuando la especificación correspondiente esté lista y el autor la apruebe.
