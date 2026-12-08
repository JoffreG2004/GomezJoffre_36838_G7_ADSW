# U2T2 - CRUD Estudiante con Bridge, Fachada y Observer

Grupo 7, NRC 36838, Análisis y Diseño de Software.

Parte del CRUD de U2T1 y agrega los tres patrones en el mismo código. Se conservan las carpetas `logica`, `modelo` y `presentacion` de U2T1 y cada patrón tiene su carpeta. La carpeta `datos` se eliminó porque `RepositorioEstudiante` fue reemplazado por `EstudianteRepositorioMemoria`. La carpeta `traza` solo sirve para mostrar en cada pantalla los pasos de su patrón. La pantalla principal del proyecto es `PantallaBridge`.

| Patrón | Carpeta | Cómo se usa |
| --- | --- | --- |
| Bridge | `abstraccion`, `implementacion` | `ControlEstudiante` guarda a través de `EstudianteServicio`. |
| Fachada | `fachada` | Las tres pantallas, `PruebaCrudEstudiantes` y `PruebaPatrones` solo usan `FachadaEstudiante`. |
| Observer | `observador` | `ControlEstudiante` avisa cuando la lista cambia y la pantalla (`PantallaPatron`) refresca la tabla. |

Flujo: pantalla (`PantallaBridge`, `PantallaFachada` o `PantallaObserver`) → `FachadaEstudiante` → `ControlEstudiante` → `EstudianteServicio` → `EstudianteRepositorio` → `EstudianteRepositorioMemoria`.

![Diagrama de clases con los tres patrones](diagrama_patrones.png)

*Figura 1. Diagrama de clases de U2T2 con Bridge, Fachada y Observer.*

## Cómo ejecutar

Desde PowerShell, en la carpeta `1.0 Patron de diseño`:

```powershell
javac -encoding UTF-8 (Get-ChildItem "U2T2" -Recurse -Filter *.java | Select-Object -ExpandProperty FullName)
java U2T2.presentacion.PruebaCrudEstudiantes
java U2T2.presentacion.PruebaPatrones
java U2T2.presentacion.PantallaBridge
java U2T2.presentacion.PantallaFachada
java U2T2.presentacion.PantallaObserver
```
