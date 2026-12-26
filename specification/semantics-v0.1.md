# MTLang · Especificación semántica v0.1 (en progreso)

**Autor del lenguaje:** Dimas de Jesús Veliz Blanco  
**Etapa:** 03, especificación semántica y sistema de tipos  
**Estado:** checkpoint de trabajo, decisiones 01–42 aprobadas; decisión 43 pendiente; no es una especificación completa ni una implementación.  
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

## 23. Resolución de referencias a métodos y tipado contextual de lambdas

Las referencias a métodos y constructores se resuelven estáticamente mediante el tipo de función esperado, con coincidencia exacta de cantidad, orden, tipos de parámetros y retorno. Si no existe un candidato único compatible, se produce un error de compilación. En el caso de constructores, el retorno es el tipo construido.

```java
Function<Int, Int> f = MathUtils::square;
Function<String, Person> factory = Person::new;
Function<Int, Int> a = (Int x) -> x + 1;
Function<Int, Int> b = (x) -> x + 1;
```

En las lambdas se permite deducir contextualmente los tipos de parámetros no anotados desde Function/Action. Los parámetros escritos explícitamente deben coincidir exactamente con la firma esperada. El resultado expresado debe ser compatible mediante las conversiones implícitas aprobadas. El tipado contextual de parámetros queda limitado a lambdas; no se introduce inferencia general de tipos. La adaptación de literales numéricos es una regla distinta, ya aprobada (03 y 34).

## 24. Lambdas sin clausuras

Se descarta la captura de variables externas, tanto por valor como por variable. Las lambdas solo pueden utilizar sus propios parámetros, literales y miembros estáticos accesibles según las reglas de visibilidad. No pueden capturar variables locales, parámetros del método contenedor ni this. La infracción es un error de compilación.

```java
Function<Int, Int> doubleValue = (x) -> x * 2;
Int factor = 2;
Function<Int, Int> multiply = (x) -> x * factor; // Error
```

Las funciones siguen siendo ciudadanos de primera clase; las clausuras quedan fuera de la versión inicial.

## 25. Referencias vinculadas a métodos de instancia

```java
Person p = Person::new("Mateo");
Function<String> fn = p::getName;
String name = fn();
```

Una referencia ligada a un método de instancia conserva el objeto receptor original, aunque se reasigne después la variable que lo contenía. Respeta el polimorfismo de métodos virtuales. Si el receptor es null, se lanza NullReferenceException al crear la referencia. El GC debe mantener vivo al receptor mientras la función sea alcanzable. Conceptualmente se conservan receptor y método, sin requerir clausuras léxicas; la representación física se decidirá en el runtime.

## 26. Identidad, igualdad y nulabilidad de funciones

Function y Action son tipos por referencia derivados de Object, admiten null y se comparan por identidad tanto con == como con equals(). Cada creación de un valor de función tiene identidad independiente; asignar una referencia existente no crea otra identidad. Invocar una función null lanza NullReferenceException. No se introducen delegados multicast.

```java
Function<Int, Int> f1 = (x) -> x + 1;
Function<Int, Int> f2 = (x) -> x + 1;
Function<Int, Int> f3 = f1;
// f1 == f2: false; f1 == f3: true.
```

## 27. Ámbito y ocultamiento

Ámbitos léxicos delimitados por bloques. Las variables locales son visibles desde su declaración hasta el fin del bloque; no se pueden usar antes de declararlas. No se permite redeclarar ni ocultar variables locales o parámetros en ámbitos superpuestos; se pueden reutilizar identificadores en bloques independientes. Locales y parámetros tienen prioridad sobre campos del mismo nombre, y this permite acceder explícitamente a campos de instancia ocultos.

## 28. Asignación definida

Se permite declarar variables locales sin inicializador, pero toda lectura exige una asignación previa garantizada en todos los caminos de ejecución que alcanzan esa lectura. Los parámetros están inicializados al entrar al método. Asignar null a una referencia cuenta como inicialización. Las asignaciones compuestas requieren inicialización previa. Un while que podría no ejecutarse no garantiza por sí solo una asignación posterior. Se verifica durante el análisis semántico estático del flujo de control, no mediante comprobaciones de inicialización de locales en la VM.

## 29. Validación de retornos

Todo camino que termine normalmente en un método con retorno distinto de void debe devolver un valor compatible mediante conversión implícita. No se admite return sin expresión en esos métodos. Los métodos void permiten return; y terminación normal sin retorno explícito. Un camino que lanza una excepción o un bucle demostrado infinito no requiere devolver un valor. Las verificaciones corresponden al análisis semántico.

## 30. Código inalcanzable

Las instrucciones demostrablemente inalcanzables mediante análisis estático del flujo de control constituyen errores de compilación (por ejemplo, instrucciones después de return, throw, break o continue incondicional en el mismo bloque). No se exige demostrar propiedades matemáticas complejas para determinar alcanzabilidad.

## 31. Identidad de firmas y sobrecarga

Distinguen firmas: nombre del método, cantidad de parámetros, tipos y orden de sus parámetros, y cantidad de parámetros genéricos. No distinguen firmas: nombres de parámetros, retorno, visibilidad ni static/instance. No se permite sobrecargar exclusivamente por retorno. Los mismos criterios se aplican a constructores en lo que corresponda.

## 32. Resolución de sobrecargas

Primero se consideran los candidatos aplicables; la coincidencia exacta tiene prioridad sobre la conversión implícita. Entre conversiones se prefiere el tipo de destino más específico (convertible implícitamente al otro, pero no a la inversa). Con varios argumentos, un candidato debe ser igual o mejor en todos y estrictamente mejor en al menos uno para superar a otro. Si no hay mejor candidato único, se informa ambigüedad y se exige desambiguación explícita. Las conversiones explícitas no se insertan automáticamente. Los argumentos genéricos son explícitos y el retorno esperado no participa en una invocación ordinaria.

Ejemplos: con argumento Short, se prefiere Int frente a Long; con argumento Int y candidatos Long y Double, ambos son aplicables pero ninguno es mejor, pues Long no se convierte implícitamente a Double. Se resuelve mediante, por ejemplo, Long::cast(n).

## 33. Sobrecargas con null

null es compatible con referencias, no directamente con tipos por valor. Se selecciona un tipo de referencia inequívocamente más específico (Person frente a Object, por ejemplo). Si los destinos no están relacionados (String y Person), la llamada es ambigua; se exige conversión explícita como String::cast(null).

## 34. Sobrecargas con literales numéricos

Se utiliza primero el tipo predeterminado del literal (Int o Long; Double para decimales). La coincidencia exacta con ese tipo tiene prioridad. Si no existen candidatos aplicables usando los tipos predeterminados y las conversiones implícitas ordinarias, se permite adaptar el literal al tipo esperado si es representable de acuerdo con 03. Esta adaptación no se aplica a variables ni constituye una conversión implícita de estrechamiento general.

```java
// Suponiendo que print(Byte) es la única sobrecarga:
print(10);  // Válido
print(300); // Error
Int n = 10;
print(n); // Error
print(Byte::cast(n)); // Válido
```

## 35. Sobrecargas con lambdas

Se comprueba la compatibilidad de una lambda con cada sobrecarga candidata. Si solo una es compatible se selecciona; si varias son igualmente válidas, se exige desambiguación explícita. Los parámetros anotados deben coincidir exactamente con la firma del candidato. No se asignan prioridades arbitrarias a interpretaciones de una lambda. Se puede desambiguar anotando tipos de parámetros o declarando una variable Function/Action del tipo concreto antes de invocar.

## 36. Cuerpos expresivos y Action

En Function el cuerpo expresivo debe proporcionar un valor compatible con el retorno declarado mediante las conversiones implícitas permitidas. Para Action debe ser una invocación que retorne void: no se descarta un valor implícitamente para convertirla en Action. Los mismos criterios se aplican a métodos con cuerpo expresivo mediante ->.

## 37. Ausencia de valor: void

void indica ausencia de retorno en firmas de métodos, no es un tipo de datos, no admite variables, arrays, argumentos genéricos, boxing ni conversiones y no es subtipo de Object. Function<Int, void> no es válido; se utiliza Action<Int>. El valor de retorno de una invocación que constituye una instrucción independiente sí puede ignorarse, sin contradecir la regla 36.

## 38. Resolución de nombres de tipos e importaciones

Todo archivo pertenece obligatoriamente a un paquete. Para nombres simples de tipos, la prioridad de resolución es: paquete actual, importaciones explícitas y, por último, importaciones mediante *. Dos importaciones explícitas de tipos diferentes con el mismo nombre simple producen error. Las importaciones * no incluyen subpaquetes. El orden textual de importaciones no cambia la prioridad y no permite acceder a tipos privados de otros paquetes. Las ambigüedades al resolver nombres deben desambiguarse con el nombre completamente cualificado; si las propias importaciones explícitas colisionan, deben corregirse.

## 39. Tipos fundamentales predefinidos

Están disponibles sin importación explícita: Byte, Short, Int, Long, Float, Double, Bool, Char, Object, String, Exception, Function y Action. No pueden redefinirse como clases, interfaces, enumeraciones ni parámetros genéricos; la restricción se comprueba semánticamente sin cambiar la gramática. Los demás tipos de la biblioteca estándar necesitan importaciones para su uso por nombre simple (salvo las reglas normales de paquete actual y nombre cualificado).

## 40. Ámbito de parámetros genéricos

Los parámetros genéricos de una clase están disponibles en todo su cuerpo; los de un método, en su firma y cuerpo. Un método puede declarar parámetros genéricos adicionales, pero no duplicar ni ocultar otros parámetros genéricos en ámbitos superpuestos. Los parámetros genéricos tienen prioridad sobre tipos importados de igual nombre simple. Los argumentos genéricos se especifican explícitamente con la aridad declarada. No hay restricciones genéricas.

```java
public class Box<T> {
    public T identity(T value) -> value;
    public U select<U>(T first, U second) -> second;
}
```

## 41. Operaciones sobre tipos genéricos sin restricciones

Se permiten asignaciones entre valores del mismo parámetro T, conversiones implícitas a Object (boxing si corresponde), y las operaciones fundamentales de Object. Como T puede representar tipos por valor o referencia y no tiene restricciones, se prohíben operadores específicos, incluido == entre valores de tipo T, la instanciación directa T::new() y la asignación directa de null a T. No se incorporan restricciones del tipo where T.

## 42. Conversiones y comprobaciones de tipo genérico

Los parámetros genéricos reificados se pueden utilizar en T::cast y T::is; sus operaciones se comprueban en ejecución según el tipo concreto. Para desempaquetar se exige coincidencia exacta del tipo empaquetado y no se realizan automáticamente conversiones numéricas. Para referencias rigen las comprobaciones normales de compatibilidad. T::cast(null) devuelve null si T es referencia y lanza NullReferenceException si T es tipo por valor. T::is(null) siempre devuelve false.

```java
public T convert<T>(Object value) -> T::cast(value);
public Bool check<T>(Object value) -> T::is(value);
// convert<Int>(42): válido.
// convert<Long>(42): InvalidCastException.
// check<Int>(42): true; check<Long>(42): false.
```

## Punto de reanudación (pendiente de decisión 43)

**Las decisiones 01–42 están aprobadas. La decisión 43 todavía no ha sido aprobada.** Retomar aquí antes de continuar con otras decisiones.

### 43. Valores predeterminados en tipos genéricos (propuesta)

Se ha propuesto que los campos y elementos de arrays cuyo tipo sea T tengan un valor predeterminado determinado por el argumento genérico concreto, aplicando las reglas de 12 (por ejemplo, 0 para Int, false para Bool y null para String). Las variables locales de tipo T seguirían sujetas a asignación definida. No se introduciría un operador default(T) en esta versión.

```java
public class Box<T> {
    public T value;
}
Box<Int> a = Box<Int>::new();       // a.value: 0
Box<Bool> b = Box<Bool>::new();     // b.value: false
Box<String> c = Box<String>::new(); // c.value: null
```

El autor pidió pausar antes de decidir. La propuesta se conserva para plantearla de nuevo sin tratarla como una regla confirmada.

### Otros asuntos pendientes de la etapa 03

- Genéricos: reglas restantes, entre ellas inicialización y miembros estáticos de tipos genéricos.
- Clases, interfaces, herencia, polimorfismo, miembros abstractos/virtuales y restricciones de acceso.
- Constructores, orden de inicialización y campos estáticos.
- Arrays, slicing, indexadores e iteración. Revisar explícitamente la anotación opcional de tipo de foreach de la gramática frente a la decisión 23 de limitar el tipado contextual de parámetros a lambdas; no se ha modificado la gramática ni decidido aquí esa divergencia.
- Contrato de equals/hashCode de punto flotante (NaN y ceros con signo).
- Excepciones, flujo de control detallado, reflexión y metadatos, punto de entrada, API estándar y semántica de ejecución.

El número de decisiones restantes se estimó en unas 25–35, de manera orientativa, no como una hoja de ruta cerrada. El diseño del heap, GC y VM se realizará en sus etapas correspondientes.

No se ha cerrado la etapa 03 ni generado el capítulo 3 en PDF. Se documentará cuando la especificación correspondiente esté lista y el autor la apruebe.
