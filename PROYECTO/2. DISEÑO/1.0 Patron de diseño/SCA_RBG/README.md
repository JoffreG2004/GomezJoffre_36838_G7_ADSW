# SCA RBG: diseño por patrón

Antes de implementar, cada patrón del SCA tiene su propia carpeta. En ella se explica qué problema resuelve, dónde se aplica, por qué se eligió y en qué versión está. El código está en [`PROYECTO/3. CODIGO/SCA.RBG`](../../../3.%20CODIGO/SCA.RBG/README.md).

| Orden en el check-in | Carpeta | Patrón | Versión | Estado |
| --- | --- | --- | --- | --- |
| 1 | [01_Fachada](01_Fachada/README.md) | Fachada | v2.0 | Implementado: check-in por QR, por enlace personal y del Supervisor; cada pedido indica quién lo hace. |
| 2 | [02_Observer](02_Observer/README.md) | Observer | v1.1 | Implementado: avisa si el check-in quedó Registrado o No registrado, y cada Supervisor ve solo los de sus obras. |
| 3 (base) | [03_Bridge](03_Bridge/README.md) | Bridge | v2.1 | Implementado: repositorio en memoria (ArrayList), en Excel y en SQL Server. La bitácora se guarda por el mismo puente. La exportación a PDF y Excel está implementada sin usar un Bridge propio. |

Diagramas generales (PlantUML):

- `diagrama_3_capas_SCA.puml`: arquitectura de 3 capas con los tres patrones.
- `diagrama_clases_fachada_observer_bridge.puml`: diagrama de clases de los tres patrones.

Los diagramas de clases completos de cada capa están en [`1.3 Diagramas de clases`](../../1.3%20Diagramas%20de%20clases/README.md) y el diagrama entidad relación de la base de datos en [`1.5 Diagramas ER`](../../1.5%20Diagramas%20ER/README.md).

## Cómo se versiona

- **Versión del patrón:** usamos 0.x mientras el patrón solo está diseñado y 1.0 cuando ya está implementado y probado. Los cambios menores suben a 1.1, 1.2, etc. Cada carpeta tiene una tabla con su historial de versiones.
- **Ramas:** cada patrón tiene su propia rama mientras se trabaja, por ejemplo `feature/fachada-ubicacion`. Cuando funciona, se une a `main`.
- **Etiquetas de Git:** se crea una etiqueta por versión de cada patrón, por ejemplo `fachada-v1.0`, `observer-v1.0` y `bridge-v1.0`.
- **Commits:** el mensaje indica el patrón y el caso de uso, por ejemplo "Observer: aviso de check-in en CU-01".
