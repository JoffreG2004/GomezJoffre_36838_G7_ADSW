# 01 Fachada

**Problema.** El SCA tiene varias pantallas y cada una llega a su propio control. Además, el check-in de CU-01 puede hacerse de tres formas: por QR, por enlace personal con ubicación y con la cuenta del Supervisor. Si cada pantalla conociera los controles, los servicios y los repositorios, cualquier cambio interno obligaría a modificar varias pantallas.

**Solución.** `FachadaSCA` es la única puerta de entrada entre la presentación y la lógica. En el check-in, la fachada recibe el pedido y delega cada paso al subsistema que corresponde: validar la credencial, validar a la persona y su obra, validar el orden de la jornada, guardar la marcación (Bridge) y avisar el resultado (Observer).

| Rol | Clase | Dónde | Estado |
| --- | --- | --- | --- |
| Facade | `FachadaSCA` | `SCA.Logica/Fachada` | Implementado |
| Subsistema | `ControlAsistencia` … `ControlBitacora` (11 controles) | `SCA.Logica/Controles` | Implementado |
| Subsistema del check-in | `ControlAsistencia.MarcarConQR`, `MarcarPorEnlace`, `MarcarSupervisor` | `SCA.Logica/Controles` | Implementado (v2.0). Las tres modalidades comparten las mismas validaciones. |
| Cliente | `PaginaBase` y las pantallas | `SCA.Presentacion/Pages` | Implementado |

Diagrama: `fachada.puml`.

## Versiones

| Versión | Qué incluye | Estado |
| --- | --- | --- |
| v1.0 | Fachada de los 9 casos de uso, con check-in por QR (`RegistrarAsistencia`) | Implementado |
| v1.1 | Métodos `RegistrarPorUbicacion` (a menos de 200 m de la obra) y `RegistrarPorSupervisor` (colaborador de la misma obra) para las otras dos modalidades del SRS | Implementado y probado |
| v2.0 | Todos los métodos reciben primero el `Actor` (la cuenta que hace el pedido) para revisar su permiso. Los métodos de check-in pasan a llamarse `MarcarConQR`, `MarcarPorEnlace` y `MarcarSupervisor`, y el Supervisor marca su propia asistencia | Implementado y probado |
