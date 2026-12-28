# MTLang · Revisión de coherencia de la etapa 03

**Autor:** Dimas de Jesús Veliz Blanco  
**Fecha:** 27 de diciembre de 2026  
**Estado:** revisión inicial documentada; las cuestiones de consulta se resolvieron posteriormente con las decisiones 109–111 (véase §5).  
**Base examinada:** commit 58307587f8928b952f0b642078da9c5fcc60b43f0ca42a15795658c7a868b580 (gramática v0.1 y 107 decisiones registradas; se incluye asimismo la decisión 108 posterior, aprobada en conversación).

Este informe conserva los resultados de la revisión y distingue hallazgos, restricciones semánticas y aspectos aplazados. No constituye una especificación definitiva ni una implementación. Se ejecutó el reconocedor existente sobre una copia de trabajo: no se modificaron las producciones ni las pruebas del repositorio. Antes de corregir las contradicciones se requiere aprobación expresa del autor.

## 1. Comprobaciones reproducidas

| Comprobación | Resultado |
|---|---:|
| Producciones | 117 |
| Referencias a reglas inexistentes | 0 |
| Producciones no productivas | 0 |
| Recursividad izquierda | 0 |
| Repeticiones anulables | 0 |
| Reglas no alcanzables | 3 (COMMENT, WHITESPACE y ABIN_OP, justificadas) |
| Casos de reconocimiento | 88/88 |
| Casos específicos de desambiguación | 50/50 |
| Total de la suite existente | 138/138 |

Método: ejecutar python3 tests/check_grammar.py en una copia exacta de la EBNF y de las pruebas vigentes. Se realizaron además casos exploratorios de reconocimiento y desambiguación, sin incorporarlos a la suite ni contabilizarlos como pruebas superadas. El reconocedor simplificado no implementa el lexer de producción, los chequeos semánticos ni la ejecución de MTLang. No se afirma que la gramática sea universalmente no ambigua.

Ejemplos adicionales examinados: clases autorreferenciales genéricas, main público y estático, sealed, creación de arrays, cast de arrays, constructores genéricos, invocación por punto, referencias a métodos y this, ternario en foreach, retorno en constructores, límites de literales enteros y slicing. Todos deben distinguir validez sintáctica de semántica.

## 2. Hallazgos pendientes de consulta

### 2.1. Decisión 109 (primera cuestión): return dentro de constructores

Producciones actuales:

```ebnf
CTOR_BODY = "{" { GSTM } "}" ;
FN_BODY = "{" { FSTM } "}" ;
FSTM = RTSTM | GSTM ;
RTSTM = "return" [ CPT_STM ] EOS ;
```

Los cuerpos de condicionales y bucles usan FSTM; por ello el reconocedor rechaza return; directamente en un constructor pero admite sintácticamente el mismo return; dentro de if, e incluso return con expresión dentro de dicho bloque.

| Ejemplo, dentro de constructor | Reconocimiento actual |
|---|---|
| return; | Rechazado |
| if (true) { return; } | Aceptado |
| if (true) { return 1; } | Aceptado sintácticamente; no se ha aprobado devolución de valores en constructores |

Alternativas a consultar:
- **A (recomendación presentada):** permitir return; tanto directamente como dentro de bloques y prohibir return con expresión en constructores; modificar CTOR_BODY para usar FSTM y comprobar el retorno sin valor semánticamente.
- **B:** prohibir todo return en constructores, incluidos bloques anidados, mediante análisis semántico, conservando la gramática.

**Estado en la revisión inicial:** pendiente al pausar. Resolución posterior: opción B, decisión 109 aprobada (véase §5).

### 2.2. Literales de los mínimos enteros con signo

La decisión 03 tipa los literales enteros positivos por rango; el signo negativo es un operador unario. Una escritura como Short n = -32768; o Long n = -9223372036854775808; se reconoce sintácticamente, pero el número positivo que sigue al signo puede no caber en el tipo esperado o en Long. La semántica de adaptación de literales y la validación del mínimo entero con signo requieren una aclaración explícita. También conviene comprobar Int n = -2147483648; y los casos fuera de rango. Este detalle se había aplazado al analizador en 03 y no se resuelve en este informe.

**Estado en la revisión inicial:** pendiente de consulta. Resolución posterior: decisión 110 aprobada (véase §5).

### 2.3. Alcance de las expresiones recorridas por foreach

La producción actual es FOREACH_SPEC = "foreach" "(" [ TYPE ] IDENTIFIER "in" ECALL_STM ")" ;. ECALL_STM no cubre toda expresión CPT_STM directamente. El reconocedor admite foreach (x in numbers) {} y foreach (x in (condition ? left : right)) {}, pero rechaza foreach (x in condition ? left : right) {} sin paréntesis. Se debe confirmar si se mantiene la limitación original o se permite una expresión completa; no es necesariamente una contradicción semántica.

**Estado en la revisión inicial:** pendiente de consulta. Resolución posterior: decisión 111 aprobada (véase §5).

## 3. Cuestiones resueltas o de implementación

- **base.campo:** decisión 108, ya aprobada. Se utiliza this.campo para campos heredados. La EBNF reconoce base.age en una expresión de lectura e impide asignación directa base.age = 10; por su forma actual. La lectura como campo se rechazará semánticamente, y base.getAge() conserva su acceso directo al método base. No hay necesidad de cambiar la gramática. La corrección explícita de 108 restringe el alcance de 51.
- **Slicing:** el reconocedor léxico de pruebas tokeniza :: como una unidad. Se verificó que numbers[::-1] y numbers[::2] se reconocen al segmentar :: en dos COLON; numbers[start::step] admite ambas segmentaciones y debe priorizar slicing, conforme a la regla ya aprobada. array[(person::getName)] permite la referencia explícitamente parentizada. Conviene añadir pruebas de selección de segmentación al implementar el lexer/parser definitivo. Es un límite del instrumento, no una sintaxis nueva ni una contradicción del modelo acordado.
- **Runtime y biblioteca estándar:** la gestión física de memoria, codificación interna de String, API concreta de reflexión/JSON/Slice, política de colecciones durante iteración y configuración de ejecución siguen en sus respectivas etapas; no son implementaciones ya existentes ni cambios a aprobar ahora.

## 4. Reanudación y cierre

La revisión inicial quedó en pausa por 2.1, decisión 109. Las resoluciones posteriores aprobadas se documentan a continuación; el informe conserva la situación original como registro histórico.

## 5. Resoluciones aprobadas y nueva comprobación

| Hallazgo | Resolución |
|---|---|
| Retorno en constructores | 109: opción B. Se prohíbe todo return, incluso en bloques anidados. Restricción semántica; CTOR_BODY no cambia. |
| Mínimo entero con signo | 110: se comprueba el valor con signo del literal directamente bajo el operador unario negativo. Byte conserva rango 0–255. No se modifica la EBNF de literales. |
| Expresiones de foreach | 111: CPT_STM reemplaza a ECALL_STM en FOREACH_SPEC. Se valida el tipo iterable durante análisis semántico. |
| Segmentación de slicing | Se añaden siete comprobaciones específicas de las interpretaciones con :: frente a dos COLON y de su prioridad. No se cambia la regla del lenguaje. |
| base.campo | 108: restricción semántica; queda registrado en la especificación. |

Se ejecutó la suite actualizada contra la EBNF revisada:

| Comprobación | Resultado |
|---|---:|
| Producciones | 117 |
| Referencias inexistentes / no productivas / recursividad izquierda / repeticiones anulables | 0 / 0 / 0 / 0 |
| Reconocimiento sintáctico | 92/92 |
| Casos específicos de desambiguación | 50/50 |
| Casos de segmentación de slicing | 7/7 |
| **Total** | **149/149** |

Las nuevas pruebas de segmentación incluyen numbers[::-1], numbers[::2], numbers[start::step] (ambas interpretaciones, prioridad slicing), numbers[1::2], numbers[::], numbers[1:4] y numbers[(person::getName)] (referencia parentizada). Las cuatro nuevas pruebas sintácticas de foreach incluyen ternario directo, ternario entre paréntesis, expresión aditiva y literal de array.

No quedan decisiones pendientes entre los hallazgos de la revisión inicial. Las verificaciones semánticas (por ejemplo, return dentro de un constructor, rango de literales, tipos de foreach, visibilidad, referencias y sellado) se han especificado, pero todavía no se pueden ejecutar en un compilador de MTLang. La validación no constituye prueba formal de ausencia de ambigüedades ni sustituye un lexer/parser definitivo. Se conservan las cuestiones de implementación y API en sus etapas correspondientes.

El capítulo 3, que consolida la gramática y las 111 decisiones aprobadas, fue aprobado por el autor el 28 de diciembre de 2026 y se publica en [PDF](../docs/book/MTLang_03_Semantica_y_sistema_de_tipos.pdf) y [Markdown](../docs/book/MTLang_03_Semantica_y_sistema_de_tipos.md). Comienza la etapa 04; los hallazgos sintácticos de esta revisión están resueltos, pero las comprobaciones semánticas siguen pendientes de implementación.
