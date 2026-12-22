# 03 Bridge

**Problema.** Queríamos empezar guardando los datos en listas en memoria (ArrayList) y poder pasar a Excel y, más adelante, a una base de datos, sin rehacer la lógica de los 9 casos de uso.

**Solución.** `Servicio<T>` (abstracción) define qué se puede hacer con los datos. `IRepositorio<T>` (implementación) define dónde se guardan. El atributo `repositorio` de `Servicio<T>` es el puente entre los dos. Gracias a esto, el servicio crece cuando se le agregan funciones y el repositorio crece cuando se agregan formas de guardar, sin que uno afecte al otro. La única clase que elige el repositorio es `ConexionDatos` (`SCA.Datos`); `Program.cs` le entrega los valores de la clase `Credenciales`.

| Rol | Clase | Dónde | Estado |
| --- | --- | --- | --- |
| Abstraction | `Servicio<T>` | `SCA.Logica/Servicios` | Implementado |
| Refined Abstraction | `ServicioBasico<T>` | `SCA.Logica/Servicios` | Implementado |
| Implementor | `IRepositorio<T>` | `SCA.Datos/Repositorios` | Implementado |
| Concrete Implementor | `RepositorioMemoria<T>`, `RepositorioExcel<T>` | `SCA.Datos/Repositorios` | Implementado |
| Concrete Implementor | `RepositorioSqlServer<T>` | `SCA.Datos/Repositorios` | Implementado (v2.0). Una tabla por entidad en la base `SCA_RBG`. |
| Exportación | `ExportadorReporte` (XLSX y PDF) | `SCA.Logica/Archivos` | Implementado como una clase normal, sin un segundo Bridge. |
| Auditoría | `ControlBitacora` guarda cada `EventoBitacora` por el mismo puente | `SCA.Logica/Controles` | Implementado |

Diagrama: `bridge.puml`.

## Versiones

| Versión | Qué incluye | Estado |
| --- | --- | --- |
| v1.0 | Repositorio en memoria y en Excel, elegido en `appsettings.json` | Implementado y probado |
| v2.0 | Repositorio SQL Server (`RepositorioSqlServer<T>` y `BaseDatosSql`), elegido con `"Repositorio": "SqlServer"` | Implementado y probado |
| v2.1 | 13 entidades, `ConexionDatos` elige el repositorio con los valores de `Credenciales`, y la bitácora se guarda por el puente | Implementado y probado |
