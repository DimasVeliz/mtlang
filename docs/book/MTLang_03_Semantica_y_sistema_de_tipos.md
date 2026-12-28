# Construyendo un lenguaje de programación desde cero

## Capítulo 3 · Semántica y sistema de tipos

**Dimas de Jesús Veliz Blanco**

MTLang · Cuaderno de ingeniería

Etapa 03 — Especificación semántica v0.1

Primera edición de trabajo · 27 de diciembre de 2026

**Versión para revisión del autor.** 111 decisiones aprobadas · 117 producciones EBNF · 149 pruebas de gramática superadas.

<!-- pagebreak -->

# Índice

| Sección | Decisiones |
|---|---|
| I. Fundamentos del sistema de tipos | 01–21 |
| II. Funciones, ámbitos y sobrecarga | 22–37 |
| III. Resolución de nombres y genéricos | 38–44 |
| IV. Clases, herencia e inicialización | 45–59 |
| V. Arrays, indexación e iteración | 60–72 |
| VI. Excepciones, sintaxis y flujo de control | 73–81 |
| VII. Reflexión y metadatos | 82–88 |
| VIII. Acceso a miembros y resolución | 89–92 |
| IX. Modelo de ejecución | 93–99 |
| X. Restricciones y decisiones finales | 100–108 |
| XI. Resolución de la revisión de coherencia | 109–111 |
| Anexo A. Cambios realizados en la gramática | 77, 89, 100, 107, 111 |
| Anexo B. Gramática formal vigente | EBNF completa |
| Cierre. Validación y próxima etapa | Estado del proyecto |

# Nota editorial

Tras la digitalización y revisión de la gramática del capítulo 2, esta etapa establece qué significan los programas de MTLang: tipos, conversiones, objetos, funciones, resolución de nombres, reflexión y ejecución. El objetivo es que las futuras fases de compilación y ejecución dispongan de un contrato explícito.

Este capítulo recoge íntegramente las 111 decisiones aprobadas tal como están registradas en la especificación del repositorio. Los títulos temáticos, índice, anexos y notas editoriales organizan el material sin introducir nuevas decisiones. Cuando una decisión posterior modifica una anterior, prevalece la revisión posterior. En particular, el uso de `::`, la incorporación de `sealed` y la restricción de `base` se leen en su versión revisada.

El nombre MTLang continúa siendo provisional. Los fragmentos de código describen el lenguaje diseñado, no programas probados en un compilador de MTLang. El reconocedor de gramática empleado para la validación es un instrumento de pruebas, no el compilador definitivo.

**Estado:** decisiones 01–111 aprobadas; capítulo preparado para revisión editorial. No se declaran implementados el compilador, analizador semántico, máquina virtual ni biblioteca estándar.

# I. Fundamentos del sistema de tipos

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

No se incorporan sufijos de tipos numéricos. El signo negativo es un operador unario según la gramática. Los literales negativos directamente bajo el operador unario se comprueban por su valor con signo conforme a la decisión 110; el formato de diagnóstico queda para el analizador.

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

Interpretar un carácter como dígito numérico corresponde a la biblioteca estándar. La decisión 102 ratifica la comparación relacional de Char según su valor escalar Unicode. No se añade aritmética de Char.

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

Las reglas específicas de equals/hashCode de NaN y los ceros con signo se ratificaron en 72, sin alterar la semántica IEEE 754 de ==.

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

# II. Funciones, ámbitos y sobrecarga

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

En las lambdas se permite deducir contextualmente los tipos de parámetros no anotados desde Function/Action. Los parámetros escritos explícitamente deben coincidir exactamente con la firma esperada. El resultado expresado debe ser compatible mediante las conversiones implícitas aprobadas. El tipado contextual de parámetros queda limitado a lambdas (foreach tiene la excepción explícita de 69); no se introduce inferencia general de tipos. La adaptación de literales numéricos es una regla distinta, ya aprobada (03 y 34).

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

# III. Resolución de nombres y genéricos

## 38. Resolución de nombres de tipos e importaciones

Todo archivo pertenece obligatoriamente a un paquete. Para nombres simples de tipos, la prioridad de resolución es: paquete actual, importaciones explícitas y, por último, importaciones mediante *. Dos importaciones explícitas de tipos diferentes con el mismo nombre simple producen error. Las importaciones * no incluyen subpaquetes. El orden textual de importaciones no cambia la prioridad y no permite acceder a tipos privados de otros paquetes. Las ambigüedades al resolver nombres deben desambiguarse con el nombre completamente cualificado; si las propias importaciones explícitas colisionan, deben corregirse.

## 39. Tipos fundamentales predefinidos

Están disponibles sin importación explícita: Byte, Short, Int, Long, Float, Double, Bool, Char, Object, String, Exception, Function y Action (Slice y Type se añadieron posteriormente en 68 y 83). No pueden redefinirse como clases, interfaces, enumeraciones ni parámetros genéricos; la restricción se comprueba semánticamente sin cambiar la gramática. Los demás tipos de la biblioteca estándar necesitan importaciones para su uso por nombre simple (salvo las reglas normales de paquete actual y nombre cualificado).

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

## 43. Valores predeterminados en tipos genéricos

Los campos y elementos de arrays cuyo tipo sea T reciben el valor predeterminado correspondiente al argumento de tipo concreto, conforme a 12: 0 para Int, false para Bool, null para String, etc. Las variables locales de tipo T siguen sujetas a asignación definida antes de cualquier lectura. No se incorpora un operador default(T) en esta versión.

```java
public class Box<T> {
    public T value;
}
Box<Int> a = Box::new<Int>();       // a.value: 0
Box<Bool> b = Box::new<Bool>();     // b.value: false
Box<String> c = Box::new<String>(); // c.value: null
```

## 44. Campos estáticos en clases genéricas

Cada especialización genérica concreta dispone de sus propios campos estáticos independientes, como en C#. Los métodos estáticos pueden utilizar los parámetros genéricos de la clase. Se permiten campos estáticos de tipo T, con los valores predeterminados del tipo concreto. El momento y orden de sus inicializadores explícitos quedan para una decisión posterior.

```java
public class Counter<T> {
    public static Int count = 0;
}
Counter<Int>.count = 10;
Counter<String>.count = 20;
// Counter<Int>.count: 10; Counter<String>.count: 20;
// Counter<Bool>.count: 0.
```

# IV. Clases, herencia e inicialización

## 45. Herencia de clases

Herencia simple: una clase puede tener como máximo una clase base y puede implementar múltiples interfaces. La clase base explícita, si existe, debe ocupar la primera posición en la lista de herencia. Si no se especifica clase base, se hereda implícitamente de Object, salvo Object, raíz de la jerarquía. Se prohíben ciclos de herencia directos e indirectos. El análisis semántico verifica estas restricciones; no se modifica la gramática.

```java
public class Student : Person, ILearnable, IPrintable {}
```

## 46. Herencia entre interfaces

Una interfaz puede heredar de múltiples interfaces, pero no de clases. Se prohíbe la herencia circular. Sus métodos son implícitamente públicos y abstractos, sin implementaciones predeterminadas. Contratos heredados con firmas y retornos idénticos constituyen un único requisito; contratos incompatibles (por ejemplo, misma firma y retornos diferentes) producen errores de compilación.

## 47. Clases y métodos abstractos

Una clase abstracta no es instanciable directamente y puede contener campos, constructores y métodos concretos. Puede ser abstracta sin contener métodos abstractos. Estos últimos deben ser públicos y de instancia, no tienen cuerpo y son implícitamente virtuales. Una clase derivada abstracta puede posponer su implementación; una clase concreta debe implementar todos los métodos abstractos pendientes. Se permiten referencias de tipo abstracto a instancias concretas compatibles.

## 48. Métodos virtuales y sobrescritura

Los métodos de instancia son no virtuales por defecto. Solo los métodos públicos de instancia pueden ser virtuales. override exige un método virtual o abstracto heredado, con firma y retorno exactamente coincidentes. No se admite reducir la visibilidad ni la covarianza de retornos. Los métodos sobrescritos siguen siendo virtuales. Los métodos privados y estáticos no admiten virtual ni override. El despacho virtual selecciona la implementación según el tipo real del receptor en ejecución.

```java
public class Animal {
    public virtual String speak() -> "...";
}
public class Dog : Animal {
    public override String speak() -> "Woof";
}
Animal a = Dog::new();
// a.speak(): "Woof".
```

## 49. Ocultamiento de miembros heredados

No se permite ocultar campos públicos heredados ni métodos públicos heredados con la misma firma. Se exige override para sobrescribir métodos virtuales. Se pueden introducir nuevas sobrecargas de métodos heredados y reutilizar nombres de miembros privados de la clase base. No se incorpora un modificador de ocultamiento como new de C#.

## 50. Implementación de interfaces

Implementación implícita: los métodos que satisfacen contratos de interfaz han de ser públicos y de instancia y tener firma y retorno exactamente coincidentes. No requieren virtual ni override por el solo hecho de implementar una interfaz; si sobrescriben un método virtual heredado, rigen las reglas de 48. Un método heredado puede satisfacer un contrato y un único método puede cubrir contratos idénticos de varias interfaces. Las clases abstractas pueden dejar implementaciones pendientes, las concretas deben satisfacer todas. No hay implementación explícita de interfaces. Las invocaciones a través de referencias de interfaz se resuelven polimórficamente durante la ejecución, aunque el método no sea virtual como miembro de clase.

## 51. Acceso a miembros de la clase base

base permite acceder a implementaciones públicas de métodos de la jerarquía base dentro de métodos de instancia y constructores, con las restricciones de la decisión 108; los campos heredados se acceden mediante this o por nombre no cualificado cuando proceda. La invocación mediante base no realiza despacho virtual: ejecuta directamente la implementación correspondiente de la clase base. No permite acceder a miembros privados ni invocar métodos abstractos sin implementación. No es un valor independiente, almacenable o pasable como argumento. Está prohibido en lambdas, al igual que this.

```java
public class Dog : Animal {
    public override String speak() -> base.speak() + " Woof";
}
```

## 52. Coherencia de la visibilidad

Se ratifica que private restringe tipos al paquete y miembros (campos, métodos y constructores) a la clase. Un miembro accesible desde otros paquetes no puede exponer tipos privados de paquete en sus parámetros, retornos, campos públicos, argumentos genéricos ni tipos de elemento de arrays. Una clase pública tampoco puede heredar de una clase privada de paquete ni implementar una interfaz privada de paquete. Estas comprobaciones corresponden al análisis semántico.

## 53. Constructores y encadenamiento a la clase base

Los constructores no se heredan, pueden sobrecargarse y no tienen tipo de retorno; return está prohibido en cualquier punto de su cuerpo (109). No pueden ser estáticos, virtuales ni abstractos. Si no se declara ninguno, se genera uno público sin parámetros. Cada constructor invoca un constructor de la clase base mediante : base::new(...) o, en ausencia de especificación, mediante una invocación implícita al constructor base sin parámetros accesible. Si este no existe, debe seleccionarse explícitamente otro constructor accesible. Object es la excepción por ser la raíz. No se permite encadenar constructores de la misma clase mediante this::new(...).

```java
public class Animal {
    private String name;
    public constructor Animal(String name) {
        this.name = name;
    }
}
public class Dog : Animal {
    public constructor Dog(String name) : base::new(name) {}
}
```

## 54. Orden de inicialización de objetos

1. Reservar memoria para el objeto completo.
2. Asignar valores predeterminados a todos sus campos.
3. Ejecutar recursivamente el proceso de construcción de la clase base.
4. Evaluar los inicializadores de campos de instancia de la clase actual en orden de declaración.
5. Ejecutar el cuerpo del constructor de la clase actual.

El proceso completa la construcción desde Object hasta la clase más derivada. Se distingue entre la inicialización predeterminada de todos los campos (antes de los constructores) y los inicializadores explícitos de cada clase, después de que se complete la construcción de su base. El diseño físico de la memoria sigue pendiente del runtime.

## 55. Invocaciones virtuales durante la construcción

Se prohíben las invocaciones virtuales directas sobre this (explícito o implícito) desde constructores e inicializadores de campos de instancia. Se permiten invocaciones no virtuales, invocaciones accesibles mediante base sin despacho virtual y llamadas virtuales sobre otros objetos. La restricción corresponde al análisis semántico. Previene las llamadas directas a implementaciones derivadas antes de inicializar sus campos, pero no garantiza impedir las invocaciones indirectas a través de otros métodos; no se ha acordado una prohibición general de estas últimas.

## Revisión de diseño: arrays y bloques heterogéneos (aplazada)

El autor exploró sustituir Int[] por block<Int>, una notación de rango tensorial (block<Int, 2>) y finalmente bloques heterogéneos compuestos por secuencias homogéneas independientes, por ejemplo:

```java
// Ejemplo de propuesta aplazada; no es sintaxis válida de MTLang v0.1.
block<Int, String, Bool> data = [[3,2,56,1], ["andy"], [false,true]];
```

Se decidió NO incorporar estos cambios en la primera versión para mantener la simplicidad. Se mantiene la gramática original consolidada, los tipos Int[], String[], Int[][], la instanciación mediante block::new(...), los arrays homogéneos de tamaño fijo e invariantes y el slicing de lectura que devuelve una copia. Los bloques heterogéneos quedan como posible extensión futura; no se ha aprobado su sintaxis ni su semántica. Esta propuesta de bloques no modifica la gramática.

## 56. Inicialización de campos estáticos

Inicialización diferida, una única vez por clase concreta o especialización genérica. Se activa antes de la primera instanciación, acceso a campo estático o invocación de método estático; primero se inicializa la clase base. Se asignan los valores predeterminados y luego se ejecutan los inicializadores explícitos en orden de declaración. No se incorporan constructores estáticos.

## 57. Dependencias circulares de inicialización estática

Estados: Uninitialized, Initializing, Initialized y Failed. Una dependencia circular de inicialización entre clases produce TypeInitializationException. Se permite que una clase acceda a sus propios campos durante su inicialización. Si esta falla, permanece en Failed, sin reintentos automáticos. A diferencia del comportamiento de C# que puede exponer valores predeterminados en dependencias circulares entre clases, MTLang las rechaza deliberadamente.

## 58. Argumentos del constructor base

En base::new(...) pueden utilizarse los parámetros del constructor, literales, expresiones y miembros estáticos accesibles. Se prohíbe acceder a this, a campos o métodos del objeto en construcción y a miembros mediante base durante la evaluación de dichos argumentos. Se verifica semánticamente.

## 59. Dependencias entre inicializadores de campos

Modelo revisado a petición del autor, siguiendo C#: los inicializadores de instancia no pueden acceder a campos ni métodos del propio objeto; las dependencias deben gestionarse en el constructor. Esta regla restringe los inicializadores más allá de la prohibición de invocaciones virtuales directas de 55; en el cuerpo del constructor siguen permitidos los métodos no virtuales según 55. Los inicializadores estáticos sí pueden acceder a otros miembros estáticos accesibles, respetando el orden de declaración y las reglas de 56–57. Un campo cuyo inicializador aún no se ha ejecutado conserva su valor predeterminado salvo modificación previa. No se incorporan grafos de dependencias ni reordenación automática.

# V. Arrays, indexación e iteración

## 60. Dimensiones y creación de arrays

Se mantiene el modelo de Java y block::new(dim1,...,dimN), con todas las dimensiones especificadas explícitamente según el tipo de array del miembro izquierdo. Cada dimensión es Int o convertible implícitamente a Int; se evalúan de izquierda a derecha. Se admiten tamaños cero; los negativos producen NegativeArraySizeException. Los elementos reciben los valores predeterminados de su tipo. Cada array tiene tamaño fijo.

## 61. Arrays multidimensionales irregulares

Los arrays internos son referencias a objetos independientes, pueden tener tamaños diferentes, ser sustituidos por otros del mismo tipo o contener null como referencia. Acceder a un array interno null produce NullReferenceException. Cada array individual mantiene su tamaño fijo. Se permite un literal irregular como Int[][] matrix = [[1,2,3],[4,5],[6]]; no se elimina la obligación de especificar todas las dimensiones en block::new.

## 62. Tipado de literales de arrays

Los literales entre corchetes siempre crean arrays de tamaño fijo. Si existe un tipo de array esperado inequívoco, se utiliza este y se comprueba la compatibilidad de cada elemento mediante conversiones implícitas. Los literales anidados y vacíos son válidos. Sin tipo de array esperado, se determina el tipo a partir de sus elementos (63); un literal vacío crea Object[]. No se infiere el tipo declarado de una variable.

```java
Object data = [1, 2, 3];    // Int[]
Object empty = [];          // Object[]
Int[] emptyInts = [];       // Int[]
Object[] boxed = [1, 2, 3]; // Object[], con boxing
```

La invariancia significa que Int[]::cast(empty) falla con InvalidCastException, aun estando vacío.

## 63. Tipo común de elementos de literales

Sin tipo esperado: se conserva el tipo común idéntico; para numéricos se busca un tipo numérico común sin pérdida de precisión; para referencias a clases diferentes, la clase base común más cercana. Cuando no existe tipo común más específico se emplea Object, aplicando boxing cuando corresponda. null es compatible con referencias, no directamente con tipos por valor. Todos null o vacío producen Object[]. El tipo de array esperado siempre prevalece. Un literal [42,"Andy",true] puede crear Object[]; no introduce arrays heterogéneos como categoría de tipo.

## 64. Indexación de arrays

Indices desde cero, de tipo Int o convertible implícitamente a Int. Un índice negativo se normaliza como longitud + índice, tanto para lectura como escritura. Después de normalizar, un índice fuera del rango produce IndexOutOfRangeException. Un array null produce NullReferenceException.

## 65. Slicing

Sintaxis array[start:end:step], con inicio inclusivo, final exclusivo y cada componente opcional. Paso por defecto 1; pasos negativos admitidos, cero produce ArgumentException. Los límites fuera de rango se ajustan automáticamente y los límites omitidos siguen el sentido del paso, como en Python. El resultado es una copia nueva del mismo tipo de array; se prohíbe asignar a slices. Las mismas reglas se aplican a String, con resultado String.

## 66. Copia superficial de slices

Se crea un array exterior nuevo; los elementos por valor se copian por valor y los elementos por referencia por referencia. En arrays de arrays los interiores quedan compartidos entre original y copia. No hay copias profundas automáticas.

## 67. Indexadores personalizados

Getter obligatorio, setter opcional; getter retorna valor compatible con el tipo declarado, setter recibe un valor de ese tipo. Pueden sobrecargarse por el tipo del índice. No son estáticos. El índice puede ser de cualquier tipo válido (incluidos String y parámetros genéricos, para diccionarios). La normalización de índices negativos y verificación de límites son responsabilidad del indexador. Asignar a un indexador sin setter es error de compilación. Las restricciones enteras de arrays y strings no se extienden a indexadores personalizados.

## 68. Tipo Slice e indexadores de slicing

Slice es un tipo predefinido por referencia e inmutable. El compilador construye un Slice para indexadores personalizados al utilizar la sintaxis de intervalo; contiene inicio, fin y paso enteros, con representación diferenciada de límites omitidos y paso predeterminado 1. Los indexadores Slice solo tienen getter; su implementación normaliza los límites y los índices negativos. No se modifica la gramática para introducirlo. El contrato concreto de API y representación quedan para la biblioteca estándar y runtime.

## 69. Tipado de foreach

Se conservan ambas variantes de la gramática, con tipo explícito o sin él: foreach (Int n in numbers) y foreach (n in numbers). La segunda obtiene directamente el tipo de elemento de la estructura iterada. Es una excepción explícita junto al tipado de parámetros de lambdas, sin inferencia general de tipos. Resuelve la cuestión pendiente anotada en 23.

## 70. Contrato Iterable e Iterator

```java
public interface Iterable<T> {
    Iterator<T> iterator();
}
public interface Iterator<T> {
    Bool hasNext();
    T next();
}
```

Los arrays implementan Iterable<T> y String implementa Iterable<Char>. Las estructuras personalizadas pueden implementar Iterable<T>. foreach evalúa la expresión recorrida una sola vez, obtiene su iterador y utiliza hasNext/next. La variable de iteración tiene ámbito del bucle; si su anotación es explícita, se exige compatibilidad mediante conversión implícita desde el tipo de elemento. Recorrer null produce NullReferenceException.

## 71. Comportamiento de iteradores

hasNext comprueba la disponibilidad sin avanzar; next devuelve el siguiente elemento y avanza. next cuando no quedan elementos produce NoSuchElementException. Cada llamada a iterator devuelve un iterador independiente que comienza al inicio del recorrido. No hay remove en Iterator. Los arrays se recorren por índice ascendente y los strings por caracteres Unicode. La política de modificación de colecciones durante el recorrido queda para la biblioteca estándar.

## 72. Igualdad y hashing de valores de punto flotante

== conserva IEEE 754. equals() para valores empaquetados del mismo tipo considera iguales todos los NaN y los ceros positivos y negativos; cada grupo de valores iguales debe producir el mismo hash. Float y Double empaquetados siguen siendo tipos distintos y no son iguales mediante equals(). Con ello se preserva el contrato de igualdad y hashing para colecciones, sin alterar ==.

# VI. Excepciones, sintaxis y flujo de control

## 73. Lanzamiento de excepciones

Solo se pueden lanzar expresiones con tipo estático Exception o derivado. throw null; produce NullReferenceException. No hay checked exceptions ni declaraciones de excepciones en firmas. No se exige captura en compilación. Una excepción no capturada se propaga al invocador y, si llega sin gestionar al límite del programa, termina la ejecución e informa del error. El formato del diagnóstico y la representación de la traza quedan para el runtime.

## 74. Selección de catch

Se selecciona el primer catch compatible con el tipo real de la excepción, en orden textual. Los catch duplicados o cuya captura está completamente cubierta por uno anterior constituyen errores de compilación. Su variable de excepción está inicializada y tiene ámbito local al bloque. Solo Exception o derivados; no hay filtros.

## 75. Finally

finally se ejecuta al abandonar try o catch por terminación normal, return, break, continue o propagación de excepción dentro de la ejecución del lenguaje. Se prohíbe return en finally; break/continue solo se permiten si su destino queda dentro del propio finally. Una nueva excepción lanzada por finally sustituye a otra en propagación. Se permite try-finally sin catch y se exige al menos catch o finally.

## 76. Relanzamiento de excepciones

Se utiliza throw e; conservando la identidad del objeto y la traza correspondiente a su lanzamiento inicial; no se incorpora throw; sin expresión. La excepción se propaga hacia bloques externos y no puede capturarse en otro catch del mismo try. Lanzar un objeto nuevo crea su propia traza. La representación y almacenamiento de trazas se definirán en el runtime.

## 77. Revisión sintáctica: argumentos genéricos después de ::new o del método

Decisión aprobada al final de la revisión de excepciones. Sustituye la notación anterior de constructores y referencias estáticas de clases genéricas. Los ejemplos de llamadas directas se han actualizado a la corrección aprobada en 89. La lista de argumentos genéricos se escribe una sola vez después de new o del identificador del método:

```java
List<Int> numbers = List::new<Int>();
Dictionary<String, Int> ages = Dictionary::new<String, Int>();
Function<List<Int>> factory = List::new<Int>;
List.create<Int>();
List.convert<Int, String>();
numbers.convert<String>();
numbers::convert<String>;
```

Regla de interpretación: si el receptor designa una clase genérica de aridad N, los primeros N argumentos especializan la clase y los restantes se aplican al método; para constructor deben ser exactamente los de la clase. Si el receptor es una instancia, sus argumentos de clase ya están determinados y la lista especializa exclusivamente el método. En una clase no genérica la lista corresponde al método. La separación se valida según las declaraciones candidatas, su aridad y compatibilidad: si no existe resolución única, error de compilación. No se infieren argumentos genéricos ni se repiten en una invocación de una referencia ya especializada. Los constructores no declaran parámetros genéricos propios.

Se retiran List<Int>::new() y List<Int>::convert<String>(). Las declaraciones y tipos siguen utilizando List<Int>; el acceso a campos estáticos de una especialización conserva Counter<Int>.count. Las llamadas directas estáticas siguen la notación Tipo.metodo<A,...>() y las referencias Tipo::metodo<A,...> sin invocación inmediata, según la corrección aprobada en 89. La forma Tipo<A>.metodo(...) no es la nueva notación de un método estático de clase genérica; el análisis semántico distingue ese uso de un campo estático invocable. Siguen intactos block::new(...), base::new(...), Tipo<A>::cast(...) y Tipo<A>::is(...). Las referencias de instancia ordinarias y las llamadas por punto no requieren repetir los argumentos de clase.

La EBNF y sus restricciones de desambiguación se revisaron sin alterar las declaraciones de tipos ni el resto de producciones. La sintaxis del capítulo 2 publicado corresponde a la revisión histórica previa; consultar la gramática vigente y su nota de revisión.

## 78. Break y continue

break termina el bucle más interno; continue pasa a su siguiente iteración. En for, continue ejecuta la actualización antes de evaluar nuevamente la condición. Su uso fuera de bucles produce error de compilación. No hay etiquetas para controlar bucles externos. Se respetan las reglas de finally de 75.

## 79. Ámbito y mutabilidad de variables de iteración

Las variables declaradas en for pertenecen exclusivamente al ámbito del bucle. La variable de foreach pertenece al bucle y no puede reasignarse ni modificarse mediante asignación compuesta. Si es una referencia, el objeto referenciado sí puede modificarse conforme a las reglas normales de acceso. No se incorpora readonly para ello.

## 80. Orden de evaluación

Orden determinista de izquierda a derecha respetando la precedencia: operandos, argumentos de métodos y constructores, elementos de literales de array y expresiones interpoladas. Se evalúa el receptor antes que los argumentos y el destino de una asignación antes de su lado derecho (conservando la evaluación única de destinos en asignaciones compuestas). && y || mantienen cortocircuito y el ternario evalúa solo su rama seleccionada. Una excepción impide evaluaciones posteriores.

## 81. Tipo del operador ternario

La condición debe ser Bool y ambas ramas deben producir un valor. El resultado se determina estáticamente con las reglas de tipo común de 63, incluidas conversiones implícitas y boxing cuando corresponda. Solo se evalúa la rama elegida.

# VII. Reflexión y metadatos

## 82. Alcance de la reflexión

El objetivo original del autor es posibilitar serialización y deserialización genéricas a JSON. Se aprueba inspección de metadatos de tipos y miembros, lectura y modificación comprobada de campos públicos, instanciación mediante constructores públicos y consulta de argumentos genéricos reificados. Se respetan las restricciones de visibilidad y no se permiten acceso arbitrario a privados, invocación dinámica general de métodos ni modificación de clases. Los tipos con requisitos especiales, campos privados o contratos de colecciones podrán requerir serializadores/adaptadores personalizados; el diseño de Json pertenece a la biblioteca estándar.

```java
String json = Json.serialize<Person>(person);
Person p = Json.deserialize<Person>(json);
List<Person> people = Json.deserialize<List<Person>>(json);
```

Nombres ilustrativos de API, no implementados.

## 83. Descriptor Type

Type es un tipo predefinido por referencia e inmutable; cada tipo concreto tiene un único descriptor. No puede instanciarse directamente ni modificarse por el usuario. Type.of<T>() obtiene el descriptor del tipo explícito; getType() obtiene el tipo real del receptor y es un método fundamental de Object no sobrescribible. null como receptor produce NullReferenceException. Se pueden consultar primitivos, interfaces, enums, arrays y tipos genéricos concretos, cuyos argumentos se conservan (List<Int> y List<String> son distintos). No se incorpora typeof. Se amplía la API fundamental de Object de 15 con getType().

```java
Type declared = Type.of<Person>();
Person person = Student::new();
Type actual = person.getType(); // Student
```

## 84. Metadatos de tipos

Metadatos inmutables disponibles en el binario: nombre, paquete, categoría, clase base, interfaces, argumentos genéricos, tipo de elemento de array, miembros públicos (campos, métodos y constructores) y si es abstracto o sellado (sealed, decisión 100). No se requiere acceder al código fuente durante la ejecución. La API solo expone miembros públicos. Los nombres definitivos de las operaciones quedan para la biblioteca estándar.

## 85. Lectura, escritura y rutas de campos

Los descriptores de campos (FieldInfo, nombre provisional) permiten leer y escribir campos públicos de instancia. El receptor debe ser compatible con el tipo correspondiente. La lectura devuelve Object con boxing si corresponde; la escritura se comprueba en ejecución, con unboxing exacto, sin conversiones numéricas automáticas ni null para campos por valor. Los campos estáticos se pueden inspeccionar mediante metadatos, pero no se modifican por reflexión inicialmente.

Se permite una ruta como personalData.age en getField: el punto separa segmentos, todos públicos, y cada segmento se resuelve utilizando el tipo declarado del anterior. Si no existe un campo, MissingFieldException; si una referencia intermedia es null durante la lectura/escritura, NullReferenceException. No se instancian automáticamente objetos intermedios. El receptor inicial de get/set es el objeto raíz de la ruta.

```java
FieldInfo field = p.getType().getField("personalData.age");
field.set(p, 15);
Int age = Int::cast(field.get(p));
```

## 86. Instanciación reflectiva

Un descriptor Type puede instanciar objetos mediante constructores públicos, seleccionando por los tipos reales de los argumentos, unboxing exacto y compatibilidad de referencias, sin conversiones numéricas automáticas. Si no hay constructor compatible, MissingConstructorException; si hay varios igualmente compatibles, excepción de ambigüedad (nombre por concretar). No se instancian clases abstractas ni interfaces. Se mantienen las reglas habituales de inicialización de objetos y clases.

```java
Type type = Type.of<Person>();
Object obj = type.createInstance(["Mateo", 15]);
Person p = Person::cast(obj);
```

## 87. Arrays mediante reflexión

Se permite crear arrays a partir de Type, especificando todas sus dimensiones; consultar longitud y leer o modificar elementos mediante API reflectiva. Se mantienen comprobaciones de tipos, índices, dimensiones, boxing/unboxing, invariancia, tamaño fijo y valores predeterminados de arrays convencionales, sin conversiones numéricas automáticas.

```java
Type type = Type.of<Int[]>();
Object array = type.createArray([3]);
type.setElement(array, 0, 10);
Int[] numbers = Int[]::cast(array);
```

Nombres de API provisionales.

## 88. Reflexión sobre genéricos

Se pueden inspeccionar e instanciar tipos genéricos completamente especializados y consultar sus argumentos reificados. No se permite Type.of<List>() sin argumentos ni crear nuevas especializaciones dinámicamente proporcionando objetos Type. No se incorpora MakeGenericType; la deserialización de List<Person> usa el tipo completo ya disponible.

# VIII. Acceso a miembros y resolución

## 89. Corrección de la distinción entre llamada y referencia a método

El autor ratifica que la notación de punto invoca los métodos, estáticos o de instancia, y :: se reserva para obtener referencias a métodos, no para invocarlos inmediatamente. Se corrige la propuesta inicial de 89 y el uso de :: para llamadas directas descrito en revisiones anteriores, preservando la unificación de argumentos genéricos de 77.

| Operación | Sintaxis vigente |
|---|---|
| Llamada estática | Math.sqrt(25) |
| Referencia estática | Math::sqrt |
| Llamada estática genérica | List.convert<Int,String>() |
| Referencia estática genérica | List::convert<Int,String> |
| Llamada de instancia | person.getName() |
| Referencia de instancia | person::getName |
| Constructor genérico | List::new<Int>() |
| Referencia a constructor | List::new<Int> |
| Campo estático de especialización | Counter<Int>.count |

Se prohíbe Math::sqrt(25) y person::getName() y, coherentemente con no realizar invocación inmediata de una referencia a método recién obtenida, su variante parentizada (Math::sqrt)(25). Se invoca el valor de función obtenido, por ejemplo:

```java
Function<Double, Double> fn = Math::sqrt;
Double result = fn(25);
```

Se mantienen como excepciones las construcciones de instanciación ::new (incluidos block::new y base::new), ::cast y ::is. Se conservan las referencias a constructores y su invocación directa. El operador de slicing :: interpretado como separadores en el índice no se modifica. Los argumentos genéricos se escriben una sola vez después del método (o new), con la partición de 77. La gramática conserva FN_PTR como referencia y aplica una restricción contextual de reconocimiento que impide su invocación inmediata, incluidas las instrucciones y destinos de asignación. La resolución estática de nombres distingue campos estáticos invocables de métodos (no se confunde aceptación sintáctica con validez semántica).

## 90. Validación del acceso a miembros estáticos y de instancia

No se permite acceder a miembros estáticos mediante una instancia ni a miembros de instancia mediante el nombre de una clase. Dentro de la propia clase se permiten nombres no cualificados de miembros accesibles; métodos de instancia pueden acceder a miembros de ambos tipos y métodos estáticos solo implícitamente a miembros estáticos. Acceder explícitamente a miembros de otra instancia desde un método estático sí es una operación ordinaria. Se comprueba durante el análisis semántico. Se conserva la distinción de llamada por punto y referencia con :: de 89.

## 91. Clases utilitarias

Invocar métodos estáticos no requiere instanciar la clase. Para impedir instanciación externa de una clase utilitaria, se declara un constructor privado; no se añade static class. Un constructor privado no impide que la propia clase se instancie internamente, pero sí que código externo lo invoque y que una derivada lo invoque sin acceso.

```java
public class Math {
    private constructor Math() {}
    public static Int square(Int x) -> x * x;
}
// Math.square(5): válido.
// Math::new(): error fuera de Math.
```

## 92. Resolución de nombres ambiguos

Para nombres simples usados como expresiones o receptores: variables locales y parámetros preceden a miembros accesibles de la clase actual, que preceden a tipos resolubles conforme a las reglas de paquetes/importaciones. No se realiza una segunda búsqueda automática si el nombre seleccionado no es compatible con la operación. La referencia a un tipo puede desambiguarse por su nombre completamente cualificado. Las posiciones estrictamente de tipo siguen las reglas de resolución de tipos.

# IX. Modelo de ejecución

## 93. Punto de entrada

Se admiten cuatro firmas de método main público, estático y no genérico:

```java
public static void main()
public static void main(String[] args)
public static Int main()
public static Int main(String[] args)
```

Son firmas ilustrativas, no declaraciones con cuerpo. La clase que contiene el punto de entrada no puede requerir argumentos genéricos. La VM invoca main sin instanciar su clase. Un resultado Int representa el código de salida; terminación normal de void equivale a 0.

## 94. Ejecutables y bibliotecas

Un ejecutable tiene exactamente un punto de entrada seleccionado. Si hay un único main válido, el compilador puede seleccionarlo automáticamente; si hay varios, debe especificarse explícitamente la clase y, si hace falta, la firma. Una biblioteca no necesita punto de entrada: puede contener métodos llamados main sin que se ejecuten como tal. Ambos artefactos pueden contener clases y funciones públicas y dependencias; las aplicaciones se ejecutan directamente y las bibliotecas se importan como dependencias. El formato de configuración y distribución se definirá en el diseño del compilador y gestor de paquetes, sin palabras reservadas adicionales.

## 95. Arranque y argumentos

La VM carga el programa y sus dependencias necesarias, identifica el punto de entrada, inicializa estáticamente su clase, prepara los argumentos e invoca main. String[] args nunca es null; es un array vacío si no hay argumentos. Se entregan como strings sin conversiones automáticas ni nombre del ejecutable. Si main no declara parámetros, no recibe los argumentos. La sintaxis de comandos y las extensiones de binarios quedan para la VM.

## 96. Terminación del programa

main void: código 0 al finalizar normalmente; main Int: código indicado. Una excepción no capturada llega al punto de entrada, ejecutando finally correspondientes durante la propagación normal, y causa código distinto de 0, con diagnóstico del tipo de excepción, mensaje y traza. Al finalizar se liberan los recursos administrados por la VM. Una interrupción externa o terminación forzada puede no ejecutar finally. El mapeo de códigos de salida al sistema operativo queda para el runtime.

## 97. Límites de recursos

Se prevén límites configurables e independientes para memoria total de VM, heap y pila. Cuando no hay espacio en heap, se intenta recuperar memoria mediante GC antes de rechazar la asignación; si falta memoria se lanza OutOfMemoryException cuando el runtime pueda gestionarla con seguridad. Superar el límite de pila produce StackOverflowException fatal, terminando la ejecución. El programa no puede aumentar sus propios límites; no se amplían automáticamente. La configuración, contabilidad y gestión concreta se diseñarán con la VM; no se afirma que exista ya una implementación.

## 98. Gestión automática de memoria

Los objetos y arrays se gestionan automáticamente y permanecen vivos mientras sean alcanzables desde el programa; se incluyen receptores de referencias vinculadas a métodos de instancia. Los objetos inalcanzables pueden recolectarse aunque formen ciclos. No se garantiza momento exacto de recolección. No hay liberación manual, destructores, finalizadores, punteros a memoria ni referencias débiles inicialmente. La recolección no altera la identidad observable. Los recursos externos (archivos, conexiones, etc.) se cierran explícitamente, mediante try-finally cuando corresponda. El algoritmo de GC queda para la etapa de VM.

## 99. Ejecución monohilo

Un programa dispone de un único hilo observable. Las llamadas son síncronas; se permite recursividad con límite de pila. No existen hilos de usuario, concurrencia, async, await, bloqueos ni mecanismos de sincronización, ni ejecución concurrente de código MTLang en la misma instancia de VM. La implementación interna futura puede utilizar mecanismos que no alteren este modelo observable.

# X. Restricciones y decisiones finales

## 100. Restricciones de herencia y clases sealed (decisión revisada)

Object, Exception y las clases definidas por el usuario permiten herencia salvo restricción expresa del lenguaje o ausencia de constructor base accesible. No se permite derivar de String, Function, Action, Type, Slice, arrays, tipos primitivos ni enumeraciones.

Tras aprobar inicialmente aplazar sealed y final, el autor revisó esta decisión y aprobó incorporar **sealed** para clases propias. No se introduce final. Una clase sellada no puede ser utilizada como clase base, incluidas todas las especializaciones de una clase genérica sellada. Puede heredar de una clase no sellada e implementar interfaces conforme a las reglas normales. sealed es palabra reservada y modificador exclusivo de clase; es incompatible con abstract.

```java
public sealed class Person {}
```

Si otra clase declara Person como base, se produce error semántico. La EBNF excluye de manera sintáctica la combinación abstract sealed y el uso de sealed en declaraciones de interfaces, enums o métodos. Los metadatos de tipo conservan el indicador de sellado, necesario para comprobar herencia incluso cuando el tipo proviene de una biblioteca. El acceso a ese indicador puede formar parte de los metadatos inmutables de Type. No se introduce un nuevo modificador para métodos.

## 101. Sobrecarga de operadores

Se aplaza la sobrecarga de operadores definida por el usuario a una futura versión. Se conservan operadores predefinidos sobre tipos compatibles, concatenación de strings, indexadores personalizados, equals y hashCode virtuales e igualdad de identidad mediante == para referencias según 14. No se amplía la gramática para declarar operadores.

## 102. Comparaciones relacionales

Los operadores <, >, <= y >= se permiten para tipos numéricos compatibles y para Char según su valor escalar Unicode. No se permiten para String, Bool, enum u objetos restantes. Se preserva == y != según las reglas aprobadas. El ordenamiento por compareTo u otras operaciones corresponde a la biblioteca estándar. Se comprobó que C# tampoco proporciona operadores relacionales incorporados para strings, por lo que la condición indicada por el autor no modifica esta decisión.

## 103. Paso de parámetros

Todos los parámetros de métodos, constructores y lambdas se pasan por valor. Para tipos por valor se copia el valor; para referencias se copia la referencia, no se realiza copia profunda del objeto. La reasignación de un parámetro no modifica la variable del invocador; la modificación del objeto referenciado sí puede ser visible. No se incorporan ref, out ni in como modificadores de paso de parámetros.

## 104. Sobrecarga con literales de arrays

Cuando se pasa un literal de array no vacío a una invocación sobrecargada, se favorece el tipo predeterminado derivado de sus elementos según 62–63 (por ejemplo, Int[] frente a Long[] para [1,2,3]). Si no existe candidato compatible con el tipo predeterminado, se permite adaptar los elementos literales al tipo de array esperado según las reglas aprobadas; por ejemplo, [1,2,3] para un único candidato Byte[]. Un literal vacío se interpreta según el contexto o genera Object[] sin tipo esperado; entre candidatos Int[] y String[] es ambiguo. En caso de ambigüedad se exige especificar el tipo, por ejemplo mediante una variable de tipo array explícito. No hay conversiones implícitas entre arrays de tipos distintos ya creados.

## 105. Identidad de tipos y unidades de compilación

Cada archivo contiene una clase, interfaz o enum y un paquete obligatorio. El nombre completamente cualificado identifica la declaración; no pueden declararse tipos con el mismo nombre simple en el mismo paquete, incluso si difieren en aridad genérica. Se permiten nombres iguales en paquetes distintos. No se exige que el nombre del archivo coincida con el tipo; organización física y directorios quedan para el compilador. La aridad de clase es así inequívoca en la resolución de argumentos genéricos de 77 y 89.

## 106. Tipos autorreferenciales y mutuamente recursivos

Se admiten campos cuyos tipos referencian la propia clase o clases mutuamente recursivas, incluidos tipos genéricos. Esto permite árboles, listas enlazadas y grafos. Los campos por referencia tienen null como valor predeterminado y no inicializan objetos recursivamente de manera automática. El GC podrá recolectar ciclos inalcanzables. No debe confundirse con herencia circular, que sigue prohibida. El compilador registra las declaraciones de tipos antes de resolver los tipos de sus miembros.

```java
public class TreeNode<T> {
    public T value;
    public TreeNode<T> left;
    public TreeNode<T> right;
    public constructor TreeNode(T value) {
        this.value = value;
    }
}
// En un método:
TreeNode<Int> root = TreeNode::new<Int>(10);
root.left = TreeNode::new<Int>(5);
root.right = TreeNode::new<Int>(20);
```

## 107. Referencias de métodos mediante this

Admitir this::metodo exclusivamente en métodos de instancia. this designa el objeto receptor de la clase contenedora, nunca un contexto de función independiente. La referencia de función conserva el receptor original conforme a 25. No se permite this::metodo en métodos estáticos, constructores o lambdas. El uso ordinario de this en constructores se mantiene, sujeto a las restricciones de inicialización ya aprobadas. No se admiten expresiones arbitrarias como receptores de FN_PTR; se añade solo this como alternativa a IDENTIFIER_CHAIN.

```ebnf
FN_PTR = ( IDENTIFIER_CHAIN | "this" ) "::" IDENTIFIER [ RG_SPEC ] ;
```

```java
public Function<String> getFunction() {
    return this::getName;
}
```

La restricción de invocación inmediata de 89 sigue aplicando, incluso entre paréntesis. La validez del contexto de this se comprobará semánticamente; las pruebas sintácticas no implementan todavía dicha comprobación.

## 108. Uso de base y acceso a campos heredados

Decisión aprobada durante la revisión de coherencia. base se reserva para invocar implementaciones de métodos de la clase base (sin despacho virtual, conforme a 51) y para encadenar constructores mediante base::new en la declaración del constructor (53). No se permite leer ni escribir campos mediante base.campo. Los campos públicos heredados se acceden a través de this (o por su nombre simple según 27 y 92), dado que se prohíbe el ocultamiento de campos públicos heredados (49). Los miembros privados de la clase base siguen siendo inaccesibles. Esto es deliberadamente más restrictivo que C#, que sí permite acceso a campos mediante base. No se modifica la EBNF; la prohibición de base.campo como campo se verifica durante el análisis semántico.

# XI. Resolución de la revisión de coherencia

## 109. Retorno en constructores

El autor seleccionó la opción B de la revisión de coherencia: se prohíbe completamente return en constructores, tanto sin expresión como con expresión, incluso dentro de bloques condicionales, bucles, try/catch/finally u otros bloques anidados. Se comprobará durante el análisis semántico. La EBNF de CTOR_BODY no cambia; aunque ciertos bloques anidados compartan FSTM y reconozcan un return, tal instrucción es semánticamente inválida en un constructor.

## 110. Literales enteros negativos y límites de representación

Se conserva Byte sin signo (0–255). El signo negativo no forma parte del token NUM_LIT: es un operador unario. Cuando se aplica directamente a un literal entero, el compilador comprueba el rango del valor resultante con signo antes de rechazar la magnitud positiva por rango. Esto permite representar los mínimos de Short, Int y Long. El tipo predeterminado se determina conforme a 03 considerando el valor con signo, y se respeta la adaptación al tipo numérico esperado si es representable. Esta excepción contextual no se aplica a variables ni introduce conversiones implícitas adicionales entre ellas; las operaciones aritméticas ordinarias conservan sus comprobaciones de desbordamiento.

```java
Short s = -32768;                   // Válido
Int i = -2147483648;                // Válido
Long l = -9223372036854775808;       // Válido
// Short bad = -32769;              // Error de compilación
// Byte bad = -1;                   // Error de compilación
```

## 111. Expresiones completas en foreach

Se sustituye ECALL_STM por CPT_STM dentro de FOREACH_SPEC:

```ebnf
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" CPT_STM ")" ;
```

La expresión recorrida puede ser cualquier expresión completa admitida por la gramática, incluido un ternario sin paréntesis adicionales. Se comprueba semánticamente que su resultado sea iterable y se conserva la evaluación única de la expresión, el tipado de 69–70 y la mutabilidad de la variable de 79.

```java
foreach (x in condition ? listA : listB) {
    // Recorrido
}
```

# Anexo A. Cambios realizados en la gramática

La edición del capítulo 2 conserva la gramática que cerró aquella etapa. Durante el diseño semántico se efectuaron modificaciones expresamente aprobadas, conservadas aquí como historial. La gramática completa vigente figura en el anexo B.

## A.1. Sintaxis genérica y referencias a constructores y métodos (77, 89)

| Sintaxis anterior | Sintaxis vigente |
|---|---|
| `List<Int>::new()` | `List::new<Int>()` |
| `List<Int>::new` | `List::new<Int>` |
| `List<Int>::create()` | `List.create<Int>()` |
| `List<Int>::convert<String>()` | `List.convert<Int,String>()` |

```ebnf
CTOR_REF = IDENTIFIER_CHAIN "::" "new" [ RG_SPEC ] ;
FN_PTR = ( IDENTIFIER_CHAIN | "this" ) "::" IDENTIFIER [ RG_SPEC ] ;
```

La decisión 89 separa las llamadas a métodos (`Math.sqrt(25)`) de las referencias a métodos (`Math::sqrt`). La invocación inmediata de una referencia obtenida con `::` está prohibida, incluso parentizada (restricción contextual H6). Se mantienen las formas especiales `::new`, `::cast`, `::is`, `block::new` y `base::new`.

Los argumentos genéricos iniciales especializan la clase cuando el receptor es un tipo y los restantes especializan el método. En una referencia vinculada a una instancia, solo se especifican los argumentos del método. La separación es semántica, sin inferencia y con error ante ambigüedad. `List<Int>` se conserva en las declaraciones de tipos y `Counter<Int>.count` para campos estáticos.

## A.2. Clases selladas (100)

Se incorpora `sealed` como palabra reservada y modificador de clase, incompatible con `abstract`. Una clase sellada no puede ser heredada. No se añade `final`; la verificación de herencia pertenece al analizador semántico y el indicador se conserva en los metadatos.

```ebnf
CLASS_DEC = [ VIS_SPEC ] [ "abstract" | "sealed" ] "class" COM_SPEC [ IH_SPEC ] ;
```

## A.3. Referencias a métodos mediante this (107)

La producción FN_PTR anterior recoge la ampliación para admitir `this` como receptor de referencias a métodos. Se permite exclusivamente en métodos de instancia, no en constructores, métodos estáticos ni lambdas. El uso ordinario de `this` en constructores se conserva. La restricción contextual de invocación inmediata sigue aplicándose.

## A.4. Expresiones completas en foreach (111)

**Antes:**

```ebnf
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" ECALL_STM ")" ;
```

**Después:**

```ebnf
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" CPT_STM ")" ;
```

El nuevo alcance admite un ternario directo y cualquier expresión completa. El analizador semántico debe verificar que el resultado sea iterable.

## A.5. Aclaraciones sin modificación de EBNF

| Decisión o comprobación | Resultado |
|---|---|
| 108 — Acceso a campos heredados | `this.campo` o nombre simple, no `base.campo`. Se conserva `base.metodo()` y `base::new`. Restricción semántica. |
| 109 — Retorno en constructores | Se prohíbe todo `return`, aun en bloques anidados. CTOR_BODY no cambia. |
| 110 — Límites de literales enteros | Se verifica el valor con signo de un literal bajo el menos unario; Byte continúa siendo sin signo. La gramática de literales no cambia. |
| Segmentación de slicing | Se amplían las pruebas de segmentación de `::` frente a dos `COLON`. Se conserva la prioridad de slicing. |

La propuesta de sustituir la notación de arrays por bloques heterogéneos quedó aplazada por decisión del autor. No se introdujo esa sintaxis. Se conserva `Int[] numbers = block::new(10);` y el modelo de arrays acordado.

# Anexo B. Gramática formal vigente

Transcripción completa de la EBNF oficial del repositorio en el checkpoint de esta edición. Se incluye para facilitar la revisión conjunta de sintaxis y semántica. Las restricciones contextuales y semánticas no se agotan en estas producciones.

```ebnf
(* MTLang — Gramática consolidada v0.1, revisada el 27 de diciembre de 2026.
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

(* 3. Clases y miembros *)
CLASS_DEF = CLASS_DEC CLASS_BODY ;
CLASS_DEC = [ VIS_SPEC ] [ "abstract" | "sealed" ] "class" COM_SPEC [ IH_SPEC ] ;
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
FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" CPT_STM ")" ;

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

CTOR_REF = IDENTIFIER_CHAIN "::" "new" [ RG_SPEC ] ;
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
FN_PTR = ( IDENTIFIER_CHAIN | "this" ) "::" IDENTIFIER [ RG_SPEC ] ;

(* Los símbolos de texto solo se reconocen en su correspondiente modo léxico.
   Dentro de INTERPOLATION se recupera el modo de expresiones. *)
STR_LIT = '"' { STRING_SYMBOL } '"' | 'f"' { ESTR } '"' ;
ESTR = FSTRING_SYMBOL | INTERPOLATION | "{{" | "}}" ;
INTERPOLATION = "{" CPT_STM "}" ;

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
   package import class interface enum public private static instance abstract sealed
   virtual override constructor this base new block void cast is if elif else
   while for foreach in break continue return try catch finally throw
   indexer get set true false null
   f no es reservada; f" es el inicio contiguo de un literal interpolado.
   Los operadores compuestos se tokenizan como unidades indivisibles;
   :: se reinterpreta como dos COLON en slicing cuando ambas lecturas son posibles.
   COMMENT y WHITESPACE se omiten en modo código, nunca dentro de texto literal.
   Los tipos incorporados se mantienen como identificadores. *)

(* 9. Restricciones de reconocimiento aprobadas (fuera de EBNF pura):
   - Se prohíbe return en constructores, también dentro de bloques anidados
     que admitan FSTM; es una comprobación semántica. CTOR_BODY no cambia.
   - En foreach, CPT_STM permite expresiones completas; la compatibilidad
     iterable y la evaluación única se establecen semánticamente.
   - sealed solo modifica clases y es incompatible con abstract; la EBNF
     excluye la combinación. Se comprueba semánticamente que ninguna clase
     derive de una clase sellada, incluso si es una especialización genérica.
   - GENERIC_TYPE_REF como expresión primaria requiere que el próximo token
     sea un punto. Los constructores y FN_PTR tienen sus propias reglas.
   - FN_PTR representa únicamente una referencia a método, no una llamada.
     this::metodo se permite exclusivamente dentro de métodos de instancia;
     this conserva el receptor de la clase. Se prohíbe en constructores,
     métodos estáticos y lambdas (comprobación semántica). El uso ordinario
     de this en constructores no cambia. No se admiten receptores arbitrarios.
     Se prohíbe la invocación inmediata de FN_PTR, también entre paréntesis;
     se permite invocar un valor de función previamente obtenido, p. ej. fn(x).
     Las llamadas directas a métodos usan punto o nombre simple en contexto.
   - Si RG_SPEC tras CTOR_REF puede pertenecer a la referencia o a INVOCATION,
     se asigna a CTOR_REF. No se repite RG_SPEC en su invocación. CTOR_REF
     conserva la invocación directa; ARRAY_NEW, BASE_CTOR, CAST_EXPR y
     TYPE_CHECK conservan asimismo sus construcciones especiales con ::.
   - En Tipo::new<A,...> la lista especializa la clase; en Tipo.metodo<A,...>()
     y Tipo::metodo<A,...> los primeros argumentos especializan la clase y los
     restantes el método. Para una instancia, solo especializan el método.
     La separación, aridad y resolución del receptor se comprueban semánticamente.
   - No se admite Tipo<A>::new ni Tipo<A>::metodo. Tipo<A>.campo sigue
     disponible para campos estáticos; las llamadas estáticas de clases
     genéricas usan Tipo.metodo<A,...>(). TYPE en cast/is no cambia.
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

# Cierre. Validación y próxima etapa

La revisión de coherencia de las 108 decisiones iniciales detectó tres cuestiones que requerían consulta. Se resolvieron mediante las decisiones 109, 110 y 111: retorno en constructores, valores enteros negativos en los límites de representación y expresiones completas en el encabezado foreach. Se amplió también la comprobación de la segmentación de slicing, sin introducir una nueva regla del lenguaje.

| Comprobación | Resultado registrado |
|---|---:|
| Producciones EBNF | 117 |
| Referencias inexistentes / no productivas / recursividad izquierda / repeticiones anulables | 0 / 0 / 0 / 0 |
| Reconocimiento sintáctico | 92/92 |
| Casos de desambiguación | 50/50 |
| Segmentación de slicing | 7/7 |
| Total de pruebas | 149/149 |

Estos resultados proceden del informe de validación del repositorio: no demuestran formalmente la ausencia de ambigüedades ni que exista un analizador semántico funcional. Las comprobaciones de tipos, visibilidad, referencias, contexto, literales y sellado están especificadas, pero pendientes de implementación.

Queda pendiente diseñar el lexer, parser y AST; posteriormente, implementar el análisis semántico, la generación de código y la máquina virtual basada en pila, así como la biblioteca estándar y las herramientas de distribución. Las elecciones de algoritmo de recolección de basura, representación física, codificación interna de String y API concretas de reflexión y colecciones pertenecen a esas etapas.

**Punto de parada:** revisar este capítulo antes de iniciar la siguiente etapa o publicar esta edición de trabajo.

## Fuentes de esta edición

- Conversación de diseño de MTLang y manuscritos originales, digitalizados y revisados en las etapas anteriores.
- [Especificación semántica v0.1](https://github.com/DimasVeliz/mtlang/blob/main/specification/semantics-v0.1.md).
- [Gramática formal vigente](https://github.com/DimasVeliz/mtlang/blob/main/specification/grammar.ebnf).
- [Informe de coherencia](https://github.com/DimasVeliz/mtlang/blob/main/specification/coherence-review.md).
- [Validación de gramática](https://github.com/DimasVeliz/mtlang/blob/main/specification/grammar-validation.md).
- Revisión sintáctica posterior al capítulo 2, registrada en el repositorio.

Repositorio: [DimasVeliz/mtlang](https://github.com/DimasVeliz/mtlang). Checkpoint consultado: `383fb974463771d40982c97802c64426545ee4425aeb27a87dfc91a511cb8c56`.


