# 02 Observer

**Problema.** Cada intento de check-in termina en uno de dos estados: **Registrado** (marcación aprobada) o **No registrado** (rechazada, por ejemplo por un QR inactivo o porque la jornada ya tiene sus 4 marcaciones). Ese resultado le interesa a varias partes del sistema. Antes, la pantalla solo se enteraba de las marcaciones aprobadas, porque las buscaba en la lista de marcaciones, y los intentos rechazados no quedaban a la vista.

**Solución.** `ControlAsistencia` es el sujeto. Al terminar cada check-in crea un `EventoCheckIn` con el estado y el motivo, y avisa a sus observadores. La fachada suscribe dos observadores:

- `TableroSupervisor`: guarda los últimos 8 check-in para la tabla "Tablero del Supervisor" de la pantalla de asistencia. La pantalla se recarga cuando cambia el número del último check-in (`/api/ultimo-checkin`).
- `ResumenCheckIn`: cuenta cuántos check-in del día quedaron registrados y cuántos no.

Para agregar otro interesado, por ejemplo un aviso por correo al Gerente, solo se crea una clase que implemente `IObservadorCheckIn` y se suscribe en la fachada. No hace falta tocar `ControlAsistencia`.

| Rol | Clase | Dónde | Estado |
| --- | --- | --- | --- |
| Subject | `ISujetoCheckIn` | `SCA.Logica/Observador` | Implementado |
| Concrete Subject | `ControlAsistencia` | `SCA.Logica/Controles` | Implementado |
| Observer | `IObservadorCheckIn` | `SCA.Logica/Observador` | Implementado |
| Concrete Observer | `TableroSupervisor`, `ResumenCheckIn` | `SCA.Logica/Observador` | Implementado |
| Dato del aviso | `EventoCheckIn` | `SCA.Logica/Observador` | Implementado |

Diagrama: `observer.puml`.

**Pruebas de la v1.0 (repositorio en memoria).** Se hicieron cinco escaneos del QR de Carlos Andrade. Los cuatro primeros quedaron como "Registrado" y el quinto como "No registrado", con el mensaje "La jornada de hoy ya tiene sus 4 marcaciones.". El contador mostró "4 registrados · 1 no registrados" y `/api/ultimo-checkin` pasó de 0 a 5. Con un token inválido apareció "QR desconocido / No registrado" con el mensaje "El código QR no existe.", el contador subió a 2 no registrados y la dirección devolvió 6. La captura es `capturas/observer_tablero.png`. Los textos son los de esa versión; en la actual los mensajes cambiaron.

**Limitación.** El tablero guarda los check-in en memoria, así que al reiniciar la aplicación la lista y el contador vuelven a cero. Las marcaciones aprobadas sí se conservan en el repositorio. Además, la pantalla todavía pregunta cada 3 segundos si cambió el número del último check-in, porque una página web no puede recibir avisos del servidor sin una tecnología adicional como SignalR.

## Versiones

| Versión | Qué incluye | Estado |
| --- | --- | --- |
| v0.1 | Diseño: sujeto, observadores y estados del check-in | Hecho |
| v1.0 | `ControlAsistencia` como sujeto, con `TableroSupervisor` y `ResumenCheckIn` como observadores | Implementado y probado |
| v1.1 | El tablero muestra a cada Supervisor solo los check-in de sus obras | Implementado y probado |
