# SCA RBG: Fachada, Observer y Bridge en arquitectura de 3 capas (.NET 8)

Implementación de los 9 casos de uso de nivel 0 del Sistema de Control de Asistencia (SCA) de RBG Ingeniería y Mantenimiento. Se aplican tres patrones de diseño:

- **Bridge**, para separar la lógica de la forma de guardar los datos. Hay tres repositorios: uno en memoria (ArrayList), otro en un archivo Excel y otro en una base de datos SQL Server.
- **Fachada**, para que la capa de presentación tenga una sola puerta de entrada a la lógica.
- **Observer**, para avisar el estado de cada check-in (Registrado o No registrado) al tablero del Supervisor y al resumen del día.

El diseño de cada patrón, con su versión, está en [`PROYECTO/2. DISEÑO/1.0 Patron de diseño/SCA_RBG`](../../2.%20DISE%C3%91O/1.0%20Patron%20de%20dise%C3%B1o/SCA_RBG/README.md).

## Tecnologías utilizadas

| Tecnología | Versión | Para qué se usó |
|---|---|---|
| .NET SDK | 8.0 | Compilar y ejecutar la solución |
| C# | 12 | Lenguaje de las tres capas |
| ASP.NET Core Razor Pages | 8.0 | Pantallas web de la capa de presentación |
| ClosedXML | 0.105.1 | Leer y escribir el Excel del repositorio y exportar el reporte de horas |
| QRCoder | 1.9.0 | Dibujar el código QR de cada colaborador |
| Microsoft.Data.SqlClient | 5.2.2 | Conectarse a SQL Server desde `RepositorioSqlServer` |
| SQL Server (LocalDB o Express) | 2019 o superior | Base de datos `SCA_RBG` |
| HTML y CSS propios | – | Diseño con el estilo del prototipo gamificado (amarillo de seguridad, asfalto, letras Barlow) |

No se usa Entity Framework ni ningún otro framework: el repositorio SQL Server usa consultas SQL con parámetros, para que se pueda explicar línea por línea.

## Cómo ejecutarlo

1. Instalar el SDK de .NET 8.
2. Abrir `SCA.RBG.sln` en Visual Studio 2022 y ejecutar el proyecto `SCA.Presentacion`, o desde una terminal en esta carpeta:
   ```
   dotnet run --project SCA.Presentacion
   ```
3. Entrar a `http://localhost:5080`. Cuentas de prueba, todas con la contraseña `Rbg2026*`:

| Correo | Rol |
|---|---|
| gerente@rbg.com | Gerente General |
| supervisor@rbg.com | Supervisor de obra |
| logistica@rbg.com | Jefe de Logística |
| contable@rbg.com | Asistente contable |
| carlos.andrade@rbg.com | Colaborador |
| andrea.villacis@rbg.com | Colaborador (solo existe en SQL Server) |

**Escanear el QR con el celular:** el celular tiene que estar en la misma red wifi que la computadora. El QR lleva la IP de la computadora. Si Windows pregunta por el firewall, hay que permitir el acceso en redes privadas. Al escanear, el celular inicia sesión y registra la marcación, y la pantalla de la computadora se actualiza sola en unos 3 segundos.

## Cómo se cambia de repositorio (escalabilidad del Bridge)

En `SCA.Presentacion/appsettings.json`:

```json
"Repositorio": "Memoria",
"ArchivoExcel": "Datos/SCA_RBG_Datos.xlsx",
"ConnectionStrings": {
  "SqlServer": "Server=(localdb)\\MSSQLLocalDB;Database=SCA_RBG;Trusted_Connection=True;TrustServerCertificate=True"
}
```

- `"Memoria"`: los datos se cargan en listas en memoria (`List<T>`, el equivalente en C# del ArrayList de Java). Se pierden al cerrar la aplicación.
- `"Excel"`: el archivo `SCA_RBG_Datos.xlsx` sirve para **cargar** y para **guardar** los datos, con una hoja por entidad. Al iniciar, `RepositorioExcel` lee su hoja (`CargarDesdeExcel`) y en cada cambio la vuelve a escribir (`GuardarEnExcel`). El archivo trae un colaborador más (Diego Paredes) y una semana de marcaciones.
- `"SqlServer"`: los datos se guardan en la base `SCA_RBG`, con una tabla por entidad. La primera vez, `BaseDatosSql.Preparar` crea la base y ejecuta `Datos/SCA_RBG_BaseDatos.sql`, que crea las 8 tablas y carga los datos de prueba, más una colaboradora que solo existe en la base (Andrea Villacís). Después, `RepositorioSqlServer` hace `INSERT`, `UPDATE` y `SELECT` con parámetros (así se evita la inyección SQL).

**SQL Server en Windows:** Visual Studio 2022 ya instala SQL Server Express LocalDB, por eso la cadena de conexión usa `(localdb)\MSSQLLocalDB` y no hay que configurar nada. Si se usa SQL Server Express, se cambia por `Server=localhost\\SQLEXPRESS;Database=SCA_RBG;Trusted_Connection=True;TrustServerCertificate=True`. La base se puede abrir en SQL Server Management Studio para ver las tablas.

La línea que decide cuál se usa está en `SCA.Presentacion/Program.cs`:

```csharp
IRepositorio<T> CrearRepositorio<T>() where T : IEntidad, new() => tipoRepositorio switch
{
    "Excel" => new RepositorioExcel<T>(rutaExcel),
    "SqlServer" => new RepositorioSqlServer<T>(cadenaSql),
    _ => new RepositorioMemoria<T>(DatosIniciales.De<T>())
};
```

Al agregar SQL Server no cambió ningún servicio, control, la fachada ni las pantallas: solo se creó `RepositorioSqlServer<T>` y se agregó una línea en ese `switch`. Durante la exposición se puede mostrar cambiando `"Repositorio"` y volviendo a ejecutar: el indicador "Datos:" de la barra superior cambia y aparece Diego Paredes (Excel) o Andrea Villacís (SQL Server).

## Permisos por rol

`Utilidades/Permisos.cs` dice qué pantallas puede abrir cada rol, según los actores del SRS. `PaginaBase` lo revisa antes de cada pedido (si no tiene permiso, vuelve al inicio con un aviso) y el menú solo muestra lo permitido.

| Rol | Pantallas |
|---|---|
| Gerente General | Todas, menos Marcar |
| Supervisor de obra | Escaneo QR (QR y registro sin QR), Novedades, Historial |
| Jefe de Logística | Obras, Historial |
| Asistente contable | Reportes, Historial |
| Colaborador | Marcar con su ubicación, sus Novedades y su Historial |

Todos los roles ven el dashboard y pueden cambiar su contraseña. El Colaborador solo ve sus propias novedades y su propio historial, y solo el Gerente aprueba o rechaza novedades.

## Modalidades de marcación (CU-01)

| Modalidad | Pantalla | Quién | Regla adicional |
|---|---|---|---|
| QR | Escaneo QR | Supervisor (o Gerente) | El QR existe y está activo. |
| Ubicación | Marcar | Colaborador | Está a menos de 200 m de su obra (fórmula de Haversine con la latitud y longitud de la obra). |
| Supervisor | Escaneo QR, "Registrar sin QR" | Supervisor | El colaborador trabaja en la misma obra que el Supervisor. |

Las tres modalidades pasan por las mismas validaciones (`Procesar`): persona activa, obra vigente, orden de las marcaciones y máximo 4 por día. Las tres avisan a los observadores. El GPS del navegador solo funciona en `localhost` o con HTTPS; para la exposición, la pantalla tiene el botón "Simular que estoy en la obra".

## Estructura

```
SCA.RBG.sln
├── SCA.Presentacion/        CAPA DE PRESENTACIÓN
│   ├── Program.cs           arma el Bridge y la Fachada
│   ├── Pages/               una pantalla por caso de uso
│   ├── Utilidades/          PaginaBase (solo conoce la fachada), Permisos y GeneradorQR
│   ├── Datos/SCA_RBG_Datos.xlsx
│   ├── Datos/SCA_RBG_BaseDatos.sql   tablas y datos de prueba de SQL Server
│   └── wwwroot/css/site.css estilo del prototipo gamificado
├── SCA.Logica/              CAPA DE LÓGICA
│   ├── Fachada/FachadaSCA.cs            FACHADA
│   ├── Controles/Control*.cs            9 controles, uno por caso de uso
│   │                                    (ControlAsistencia es el OBSERVER - Concrete Subject)
│   ├── Observador/                      OBSERVER - ISujetoCheckIn, IObservadorCheckIn,
│   │                                    EventoCheckIn, TableroSupervisor, ResumenCheckIn
│   ├── Servicios/Servicio.cs            BRIDGE - Abstraction
│   └── Servicios/ServicioBasico.cs      BRIDGE - Refined Abstraction
└── SCA.Datos/               CAPA DE DATOS
    ├── Entidades/*.cs                   PersonalObra, Obra, CodigoQR, ...
    ├── Repositorios/IRepositorio.cs     BRIDGE - Implementor
    ├── Repositorios/RepositorioMemoria.cs  BRIDGE - Concrete Implementor (ArrayList)
    ├── Repositorios/RepositorioExcel.cs    BRIDGE - Concrete Implementor (Excel)
    ├── Repositorios/RepositorioSqlServer.cs BRIDGE - Concrete Implementor (SQL Server)
    ├── BaseDatosSql.cs                  crea la base y sus tablas la primera vez
    └── DatosIniciales.cs                datos de prueba
```

Cada capa es un proyecto aparte. La presentación solo llama a `FachadaSCA`; la lógica solo conoce la interfaz `IRepositorio<T>`.

## Qué se implementó, dónde y por qué

### Patrones

| Patrón | Rol | Clase | Dónde | Por qué |
|---|---|---|---|---|
| Fachada | Facade | `FachadaSCA` | `SCA.Logica/Fachada` | Las 9 pantallas necesitan llegar a 9 controles distintos. Con la fachada solo conocen una clase, así un cambio dentro de la lógica no obliga a tocar las pantallas. |
| Fachada | Subsistema | `ControlAsistencia` ... `ControlHistorial` | `SCA.Logica/Controles` | Cada control tiene las reglas de un solo caso de uso. La fachada solo les pasa el pedido. |
| Fachada | Cliente | `PaginaBase` y las pantallas | `SCA.Presentacion/Pages` | Reciben solo `FachadaSCA`, nunca un control ni un repositorio. |
| Bridge | Abstraction | `Servicio<T>` | `SCA.Logica/Servicios` | Define qué se puede hacer con los datos. Su atributo `repositorio` es el puente hacia la interfaz. |
| Bridge | Refined Abstraction | `ServicioBasico<T>` | `SCA.Logica/Servicios` | Revisa las reglas comunes (Id obligatorio, sin repetidos, que exista al actualizar) antes de cruzar el puente. |
| Bridge | Implementor | `IRepositorio<T>` | `SCA.Datos/Repositorios` | Dice qué operaciones de guardado existen sin decir cómo. No tiene eliminar, porque el SRS pide inactivar y no borrar. |
| Bridge | Concrete Implementor | `RepositorioMemoria<T>` | `SCA.Datos/Repositorios` | Guarda en una lista en memoria. Es rápido para probar. |
| Bridge | Concrete Implementor | `RepositorioExcel<T>` | `SCA.Datos/Repositorios` | Carga los datos desde el Excel al iniciar y los guarda en el Excel en cada cambio, con una hoja por entidad. Muestra que el sistema puede cambiar de almacenamiento sin tocar la lógica. |
| Bridge | Concrete Implementor | `RepositorioSqlServer<T>` | `SCA.Datos/Repositorios` | Guarda en SQL Server, con una tabla por entidad. Es la opción pensada para varios usuarios a la vez. |
| Bridge | Cliente que arma el puente | `Program.cs` | `SCA.Presentacion` | Es el único lugar donde se elige el repositorio. |
| Observer | Subject | `ISujetoCheckIn` | `SCA.Logica/Observador` | Define suscribir, desuscribir y notificar. |
| Observer | Concrete Subject | `ControlAsistencia` | `SCA.Logica/Controles` | Al terminar cada check-in avisa si quedó Registrado o No registrado, con su motivo. |
| Observer | Observer | `IObservadorCheckIn` | `SCA.Logica/Observador` | Toda clase que quiera enterarse del resultado del check-in. |
| Observer | Concrete Observer | `TableroSupervisor` | `SCA.Logica/Observador` | Guarda los últimos 8 check-in, incluidos los rechazados, para la tabla de la pantalla de asistencia. |
| Observer | Concrete Observer | `ResumenCheckIn` | `SCA.Logica/Observador` | Cuenta los check-in registrados y no registrados del día. |

### Casos de uso

| Caso de uso | Pantalla | Método de la fachada | Control | Reglas que se validan |
|---|---|---|---|---|
| CU-01 Registrar asistencia | `Asistencia`, `Marcar` | `RegistrarAsistencia`, `RegistrarPorUbicacion`, `RegistrarPorSupervisor` | `ControlAsistencia` | QR activo, a menos de 200 m de la obra o colaborador de la obra del Supervisor; persona activa, obra vigente, orden entrada → inicio de descanso → fin de descanso → salida, máximo 4 por día. Suma puntos. |
| CU-02 Generar reportes de horas | `Reportes` | `GenerarReporte`, `ExportarReporte` | `ControlReportes` | Fecha inicial menor o igual a la final. Horas = (salida − entrada) − descanso. Exporta a Excel. |
| CU-03 Gestionar códigos QR | `CodigosQR` | `GenerarQR`, `DesactivarQR` | `ControlQR` | Un solo QR activo por persona. Al reemplazar, el anterior queda inactivo. |
| CU-04 Gestionar personal de obra | `Personal` | `RegistrarPersonal`, `CambiarEstadoPersonal` | `ControlPersonal` | Documento único. Se inactiva y reactiva, no se elimina. |
| CU-05 Gestionar obras y asignaciones | `Obras` | `RegistrarObra`, `AsignarPersonal`, `RetirarAsignacion`, `FinalizarObra` | `ControlObras` | Una obra vigente por persona. No se finaliza una obra con personal asignado. |
| CU-06 Acceder al sistema | `Acceso`, `Acceso/Clave` | `IniciarSesion`, `CambiarContrasena` | `ControlAcceso` | Cuenta activa, contraseña guardada con SHA-256, nueva contraseña de 8 caracteres con mayúscula y número. |
| CU-07 Gestionar novedades | `Novedades` | `ReportarNovedad`, `DecidirNovedad` | `ControlNovedades` | Descripción de al menos 10 caracteres. Solo se decide una vez. Nada se borra. |
| CU-08 Gestionar usuarios y roles | `Usuarios` | `RegistrarUsuario`, `CambiarEstadoUsuario`, `CrearRol` | `ControlUsuariosRoles` | Correo único y un único rol activo por cuenta. |
| CU-09 Consultar asistencia | `Historial` | `ConsultarHistorial`, `Ranking` | `ControlHistorial` | Filtro por persona y fecha. Calcula puntos y nivel. |

## Pruebas realizadas

Se ejecutó la aplicación con los tres repositorios y se probaron las operaciones de los 9 casos de uso:

- **Con memoria (ArrayList):** las 4 marcaciones de Carlos Andrade se aprobaron en orden y la quinta se rechazó con "La jornada de hoy ya tiene sus 4 marcaciones". Un QR reemplazado y un colaborador inactivo también se rechazaron. Además, se rechazaron un documento repetido, una persona con dos obras vigentes y una contraseña nueva sin mayúscula ni número.
- **Con Excel:** el indicador mostró "Datos: Excel". Diego Paredes, que solo existe en el Excel, marcó su entrada. El reporte del 1 al 8 de diciembre dio 4 jornadas y 32 horas a Carlos Andrade, y 5 jornadas y 32 horas a Diego Paredes, porque su jornada de hoy aún no tenía salida. Se registró a Ana Ruiz, se marcó una entrada y se rechazó una novedad desde las pantallas. Al cerrar y volver a abrir la aplicación, los tres cambios seguían ahí porque se cargaron otra vez desde el Excel.

- **Observer (con memoria):** se escaneó 5 veces el QR de Carlos Andrade. Los cuatro primeros escaneos quedaron como "Registrado" en el tablero y el quinto como "No registrado", con el mensaje "La jornada de hoy ya tiene sus 4 marcaciones.". El resumen mostró "4 registrados · 1 no registrados" y `/api/ultimo-checkin` pasó de 0 a 5. Con un token inválido apareció "QR desconocido / No registrado" con el mensaje "El código QR no existe." y el contador subió a 2 no registrados. Ver `capturas/observer_tablero.png`.

- **Con SQL Server (14 de diciembre de 2026, SQL Server 2022):** al iniciar con `"Repositorio": "SqlServer"`, la aplicación creó la base `SCA_RBG` y sus 8 tablas, y el indicador mostró "Datos: SQL Server (SCA_RBG)". Andrea Villacís, que solo existe en la base, apareció en Personal. Se repitió la misma prueba de los 9 casos de uso y todos los resultados coincidieron con los de memoria y Excel: las 4 marcaciones de Carlos se aprobaron y la quinta se rechazó, se rechazaron el QR falso, el documento repetido, la segunda obra vigente, la obra con personal al finalizar y la contraseña débil. Al consultar la tabla `MarcacionAsistencia` estaban las 6 marcaciones de la prueba con su modalidad (QR, Supervisor y Ubicación). Al cerrar y volver a abrir la aplicación, Ana Ruiz (registrada en la prueba) seguía en la lista.
- **Modalidades nuevas (con los tres repositorios):** el Supervisor registró sin QR la entrada de Andrea Villacís, de su misma obra, y se le rechazó Luis Pérez con "El colaborador no trabaja en la obra del Supervisor". Luis marcó desde su cuenta: a 16 509 m de la obra se rechazó y a pocos metros se aprobó como "Ubicación".
- **Permisos por rol:** con cada una de las 5 cuentas se intentó abrir las 9 pantallas. Cada rol solo pudo abrir las de la tabla de permisos; en las demás volvió al inicio con el aviso "Tu rol no tiene permiso". El Colaborador no pudo aprobar novedades y solo vio las suyas.

Las capturas están en la carpeta `capturas` (de la 14 a la 18 son de esta versión).

## Limitaciones

- La aplicación crea la base de datos sola, pero el servidor SQL Server (LocalDB o Express) debe estar instalado en la computadora. Si no hay SQL Server, la aplicación no inicia con `"SqlServer"` y hay que usar `"Memoria"` o `"Excel"`.
- La marcación por ubicación confía en las coordenadas que envía el navegador, y el GPS solo funciona con HTTPS o en `localhost`; desde el celular por la red wifi hay que usar el botón de simulación.
- El repositorio Excel vuelve a escribir la hoja completa en cada cambio, y si se edita el Excel a mano mientras la aplicación está abierta, el cambio se ve recién al reiniciarla. Funciona bien con pocos datos, pero no está pensado para muchos usuarios a la vez.
- El tablero del Observer guarda los check-in en memoria: al reiniciar la aplicación, la lista y el contador vuelven a cero. La pantalla sigue preguntando cada 3 segundos si hubo un check-in nuevo, porque una página web no recibe avisos del servidor sin una tecnología adicional como SignalR.
- No se implementaron la activación de cuenta ni la recuperación de contraseña por correo de CU-06, porque requieren un servidor de correo.
