# SCA RBG: Fachada, Observer y Bridge en arquitectura de 3 capas (.NET 8)

Implementación de los requisitos funcionales del Sistema de Control de Asistencia (SCA) de RBG Ingeniería y Mantenimiento. Se aplican tres patrones de diseño:

- **Bridge**, para separar la lógica de la forma de guardar los datos. Hay tres repositorios: memoria (ArrayList), un archivo Excel y una base de datos SQL Server.
- **Fachada**, para que las pantallas tengan una sola puerta de entrada a la lógica.
- **Observer**, para avisar el resultado de cada check-in (Registrado o No registrado) al tablero del Supervisor y al resumen del día.

El diseño de cada patrón está en [`PROYECTO/2. DISEÑO/1.0 Patron de diseño/SCA_RBG`](../../2.%20DISE%C3%91O/1.0%20Patron%20de%20dise%C3%B1o/SCA_RBG/README.md).

## Cómo ejecutarlo

1. Instalar el SDK de .NET 8.
2. Abrir `SCA.RBG.sln` en Visual Studio 2022 y ejecutar `SCA.Presentacion`, o en una terminal dentro de esta carpeta:
   ```
   dotnet run --project SCA.Presentacion
   ```
3. Entrar a `http://localhost:5080`. Todas las cuentas de prueba usan la contraseña `Rbg2026*`:

| Correo | Rol |
|---|---|
| gerente@rbg.com | Gerente General |
| logistica@rbg.com | Jefe de Logística |
| contable@rbg.com | Asistente contable |
| supervisor@rbg.com | Supervisor (María Torres) |
| carlos.andrade@rbg.com | Colaborador que marca con QR |
| luis.perez@rbg.com | Colaborador que marca con su enlace y ubicación |

Con `dotnet run` el sistema arranca en modo de desarrollo y activa `ModoDemostracion`: muestra las cuentas de prueba, permite marcar sin cámara y simular que se está en la obra. En el modo normal (`ModoDemostracion: false` en `appsettings.json`) esas ayudas no aparecen.

**Desde el celular:** debe estar en el mismo wifi que la computadora. En la pantalla de ingreso, **Abrir en el celular** muestra un QR con la dirección (`https://IP-DE-LA-COMPUTADORA:5443`). La IP se busca sola en cada red, así que no hay nada que configurar al cambiar de wifi. Se usa HTTPS porque el navegador solo entrega la cámara y la ubicación con conexión cifrada. El certificado lo crea la propia aplicación, por eso el celular muestra una advertencia que hay que aceptar. Si Windows pregunta por el firewall, se permite el acceso. Algunas redes públicas no dejan que un equipo vea a otro: en ese caso se conecta la computadora a la zona wifi de un celular.

Las cuentas de prueba y su contraseña solo aparecen en la computadora donde corre el sistema, no en los demás equipos de la red.

## Dónde van las conexiones y las claves

| Archivo de `SCA.Presentacion/Conexion` | Se sube a GitHub | Contenido |
|---|---|---|
| `Credenciales.Plantilla.cs` | Sí | La misma clase con los valores vacíos. No conecta nada. |
| `credenciales.cifrado` | No, está en `.gitignore` | Los valores reales de cada computadora, cifrados. Solo se abre con la clave que eligió su dueño. |
| `Credenciales.cs` | No, está en `.gitignore` | Copia legible de la plantilla con los valores reales. Es opcional y se borra al cifrarla. |

Los valores son cuatro: `Repositorio` (`"Memoria"`, `"Excel"` o `"SqlServer"`), `CadenaSqlServer`, `CorreoUsuario` y `CorreoClaveAplicacion`. Quien clona el proyecto no necesita ninguno: el sistema arranca en Memoria con el correo simulado.

**Para guardarlos cifrados:**

1. Cerrar el sistema y ejecutar `proteger-credenciales.bat`. Si existe `Credenciales.cs`, toma los datos de ahí; si no, los pide por consola.
2. Elegir una clave de 10 caracteres o más. No se guarda en ningún lado: si se olvida, se repite este paso con los datos originales.
3. El programa cifra los datos con AES-256, comprueba que se pueden abrir y borra `Credenciales.cs`. Después se vuelve a compilar, para que tampoco queden dentro del programa.

Desde entonces, al arrancar con `dotnet run`, la consola pide la clave. Si se presiona Enter, o si el editor no permite escribir en la consola, el sistema avisa y arranca en Memoria con el correo simulado. El cifrado está en `CofreCredenciales.cs`.

`Program.cs` recibe esos valores y se los entrega a `ConexionDatos`, que es la única clase que elige el repositorio:

```csharp
public IRepositorio<T> Crear<T>() where T : IEntidad, new() => Tipo switch
{
    "Excel" => new RepositorioExcel<T>(rutaExcel),
    "SqlServer" => new RepositorioSqlServer<T>(cadenaSql),
    _ => new RepositorioMemoria<T>()
};
```

- **Memoria:** los datos se pierden al cerrar la aplicación.
- **Excel:** `Datos/SCA_RBG_Datos.xlsx`, con una hoja por entidad. Se lee al iniciar y se vuelve a escribir en cada cambio. Trae a Diego Paredes, que solo existe aquí.
- **SQL Server:** la primera vez se crean la base `SCA_RBG` y sus 13 tablas con `Datos/SCA_RBG_BaseDatos.sql`. Trae a Andrea Villacís, que solo existe aquí. Si la base es de una versión anterior, sus tablas se mueven a un esquema `anterior_fecha_hora`; no se borra nada, pero esos datos no se copian a las tablas nuevas.

**Correo:** con los campos vacíos, cada correo se guarda en `CorreosEnviados` como `.txt`, de donde se copia el enlace, y como `.html`, para ver su diseño (`PlantillaCorreo.cs`). Para enviarlos por Gmail se necesita una contraseña de aplicación de 16 letras (<https://myaccount.google.com/apppasswords>).

El enlace de activación vence en 24 horas y el de recuperación en 30 minutos; cada uno sirve una sola vez. En modo de desarrollo se aceptan cuentas `rbg.com` y `gmail.com` (`DominiosCorreo` en `appsettings.Development.json`); en el modo normal, solo `rbg.com`. El enlace lleva la dirección de la computadora en la red, para que también abra en un celular del mismo wifi; si la computadora cambia de red, se envía otro con **Reenviar enlace**. Las cuentas de prueba `@rbg.com` no son buzones del equipo, así que el correo se prueba con una cuenta propia.

## Qué hace el sistema

| Requisitos | Pantalla | Control | Reglas principales |
|---|---|---|---|
| RF-01 Marcar asistencia | Escanear QR, Marcar asistencia | `ControlAsistencia` | El Supervisor escanea con la cámara o una foto a los colaboradores de su obra. El Colaborador con enlace y el Supervisor marcan su propia asistencia dentro del perímetro de la obra. Orden: entrada, salida al descanso, regreso del descanso y salida final. Rechaza duplicados. Sin conexión, la marcación queda pendiente en el dispositivo y se envía al volver. |
| RF-02 Reportes de horas | Reportes | `ControlReportes` | Solo jornadas con horas definitivas. Abre con el mes en curso y muestra horas por día, por obra y por persona, y la puntualidad. Filtros por persona, tipo y obra. Exporta XLSX y PDF. |
| RF-03 Códigos QR | Códigos QR, Mi código QR | `ControlQR` | Un QR activo por colaborador, con un token al azar. Se busca a la persona y se abre solo su QR. Se reemplaza, se desactiva con motivo y se descarga en PNG o PDF. |
| RF-04 Personal | Personal | `ControlPersonal` | Documento validado y sin repetir. Se inactiva y se reactiva con motivo; no se elimina. |
| RF-05 Obras y asignaciones | Obras, Asignaciones | `ControlObras` | Se elige la obra y se abre su ficha, con sus horarios en una línea de 24 horas. Perímetro y horarios por versiones: un cambio no altera los días anteriores. Asignar, reasignar, retirar y finalizar. |
| RF-06 Acceso | Ingreso, Recuperar, Crear clave, Cambiar clave | `ControlAcceso` | Contraseñas con Argon2id. Bloqueo temporal por intentos fallidos. Enlaces de un solo uso. |
| RF-07 Novedades | Novedades | `ControlNovedades` | Novedades con evidencias, correcciones y horas adicionales. Al aprobar una corrección, la marcación original se conserva. |
| RF-08 Usuarios y roles | Usuarios, Roles | `ControlUsuarios`, `ControlRoles` | Las cuentas se listan al buscar, de 10 en 10, y se abre una ficha. Matriz de 27 permisos. Cambiar el rol o los permisos cierra las sesiones afectadas. Siempre queda un administrador. |
| RF-09 Consultar asistencia | Historial | `ControlHistorial` | Historial propio y del personal, con filtros. Las coordenadas exactas solo se ven con el permiso de auditoría. |
| RNF-20 Bitácora | Bitácora | `ControlBitacora` | Registra quién hizo cada operación, su resultado y los valores que cambiaron. Cada evento se abre y muestra el dato antes y después. |

## Validación de los datos

Cada dato se revisa dos veces. En la pantalla, `wwwroot/js/validar.js` impide escribir lo que el campo no admite y explica el error debajo del campo. En la lógica, `Validar.cs` revisa todo otra vez, porque la pantalla se puede saltar.

| Dato | Regla |
|---|---|
| Nombres y apellidos | Solo letras, con un espacio, guion o apóstrofe entre palabras |
| Cédula | 10 números, provincia existente y dígito verificador correcto |
| Pasaporte u otro documento | De 5 a 20 letras, números o guiones |
| Teléfono | `+`, código de país y número. En Ecuador, 9 dígitos si es celular u 8 si es fijo |
| Correo | Una sola `@`, sin espacios ni tildes, con dominio completo y autorizado |
| Textos y motivos | Con palabras; no se aceptan solo números o signos, ni etiquetas de código |
| Fechas y horas | Deben existir (no 31 de febrero ni 25:00), en orden y dentro del periodo permitido |
| Latitud, longitud y radio | Números dentro de su rango; hasta 6 decimales, y 2 en el radio |
| Fotos | Una por persona, que sube quien gestiona usuarios. Se recorta y se guarda en JPG junto a las evidencias, fuera de la carpeta pública. No la pide ningún RF |
| Evidencias | Hasta 3 archivos PDF, JPG o PNG de 10 MB; se revisa el contenido, no solo el nombre |

La fórmula de horas está en `CalculoHoras.cs` y sigue el anexo de cálculo del SRS.

## Respaldo

Mientras la aplicación está encendida crea un respaldo cifrado por día en `Respaldos`, con su archivo de comprobación `.sha256`, y conserva 30 días. Para restaurarlo se usa un repositorio vacío:

```
dotnet run --project SCA.Presentacion -- restaurar "ruta\archivo.respaldo"
```

El respaldo se abre solo con el mismo usuario de Windows que lo creó, porque la clave de cifrado queda en su perfil.

## Estructura

```
SCA.RBG.sln
├── SCA.Presentacion/        CAPA DE PRESENTACIÓN
│   ├── Program.cs           arranque: obtiene las credenciales y crea la Fachada
│   ├── Conexion/            Credenciales.Plantilla.cs y CofreCredenciales.cs (los datos reales no se suben)
│   ├── Pages/               pantallas
│   ├── Utilidades/          PaginaBase, Menu, SesionActiva, ApiMarcacion, RespaldoDiario
│   ├── Datos/               Excel y script de SQL Server
│   └── wwwroot/             estilos, cámara, ubicación y marcación sin conexión
├── SCA.Logica/              CAPA DE LÓGICA
│   ├── Fachada/             FACHADA - FachadaSCA
│   ├── Controles/           11 controles (ControlAsistencia es el sujeto del OBSERVER)
│   ├── Observador/          OBSERVER - ISujetoCheckIn, IObservadorCheckIn, TableroSupervisor, ResumenCheckIn
│   ├── Servicios/           BRIDGE - Servicio<T> y ServicioBasico<T>; además correo, contraseñas y respaldo
│   ├── Archivos/            reportes, imagen del QR y evidencias
│   └── Permisos, Validar, ReglasObra, CalculoHoras, Catalogos
└── SCA.Datos/               CAPA DE DATOS
    ├── ConexionDatos.cs     elige el repositorio
    ├── Entidades/           13 entidades
    └── Repositorios/        BRIDGE - IRepositorio<T>, RepositorioMemoria, RepositorioExcel, RepositorioSqlServer
```

Cada capa es un proyecto aparte. Las pantallas solo llaman a `FachadaSCA` y la lógica solo conoce la interfaz `IRepositorio<T>`.

## Tecnologías

| Tecnología | Versión | Para qué se usó |
|---|---|---|
| .NET y ASP.NET Core Razor Pages | 8.0 | Solución y pantallas web |
| ClosedXML | 0.105.1 | Repositorio Excel y reporte XLSX |
| Microsoft.Data.SqlClient | 5.2.2 | Repositorio SQL Server, con consultas SQL con parámetros |
| QRCoder | 1.9.0 | Dibujar el código QR |
| QuestPDF (licencia Community) | 2026.9.2 | Reporte y credencial en PDF |
| Konscious Argon2 | 1.3.1 | Guardar las contraseñas |
| jsQR | incluida en `wwwroot/lib` | Leer el QR con la cámara |

## Capturas

La carpeta `capturas` tiene una imagen por requisito funcional (`RF-01.01.png` a `RF-09.02.png`), las mismas que están en Confluence, en un tamaño menor. Se tomaron con SQL Server, con datos y hora de prueba.

## Pruebas realizadas

Las cuatro primeras pruebas se repitieron el 29 de diciembre de 2026 con el diseño final. Las demás son del 27, salvo donde se indica otra fecha.

| Prueba | Resultado |
|---|---|
| Reglas de los requisitos funcionales, llamando a la fachada | 413 comprobaciones correctas en Memoria, 414 en Excel y 414 en SQL Server; ninguna fallida |
| Recorrido en Chromium con cámara y ubicación simuladas, y sin conexión | 65 de 65 en cada uno de los tres repositorios |
| Escribir, pegar y enviar datos incorrectos en los campos de las pantallas | 144 de 144 |
| Accesibilidad WCAG 2.1 AA (axe) y ancho de 1280 y 360 px | Sin problemas, también con los mensajes de error a la vista |
| Enviar datos incorrectos o extraños sin pasar por la pantalla | Casi 5 000 envíos en cada repositorio: ningún dato incorrecto aceptado y ningún error interno |
| Activación y recuperación por correo, con un servidor local que imita a Gmail | 16 de 16 |
| Lectura de 100 credenciales QR (22 de diciembre) | 100 de 100 leídas |
| Respaldo y restauración | Se restauró en un repositorio vacío y se rechazó en uno con datos |

Tiempos con 30 personas y 2 040 marcaciones guardadas. Es el tiempo dentro del cual terminó el 95 % de los pedidos. SQL Server se midió el 27 de diciembre y Excel el 22:

| Operación | Límite del SRS | SQL Server | Excel |
|---|---|---|---|
| Iniciar sesión, 15 usuarios a la vez | 2 s | 1,32 s | 11,29 s, no cumple |
| Marcar con QR, 10 a la vez | 4 s | 0,23 a 0,47 s | 15,27 a 16,56 s, no cumple |
| Marcar con ubicación, 5 a la vez | 10 s | 0,12 a 0,15 s | 7,61 a 8,73 s |
| Generar el reporte de 31 días | 10 s | 0,13 s | 0,70 s |
| Exportar XLSX y PDF | 15 s | 0,02 y 0,01 s | 0,67 y 0,72 s |

El inicio de sesión se midió con la aplicación ya encendida y desde que se envía el formulario. Recién arrancada, y contando también la carga de la pantalla de ingreso, llegó a 2,09 s.

## Limitaciones

- Excel sirve para demostrar el Bridge con pocos datos. Con unas 2 000 marcaciones no cumple los tiempos, porque escribe el libro completo en cada cambio. Para el uso real se elige SQL Server.
- El envío por Gmail se probó con un servidor local que imita al de Google. Con una cuenta real solo se comprobó que llega el correo de activación.
- Las credenciales cifradas protegen el archivo guardado. Mientras el sistema está encendido, los datos están en la memoria del programa.
- No se probó en iPhone, Safari, Firefox ni Edge, ni con credenciales impresas en papel. Tampoco se midió la disponibilidad del 99 %, que requiere semanas de uso.
- La marcación sin conexión funciona en `localhost` o con un certificado de confianza. Con el certificado que crea la aplicación, el celular marca con conexión, pero el navegador puede impedir abrir la página sin conexión.
- La ubicación es la que entrega el navegador; el sistema no puede detectar si alguien la falsifica.
- El tablero de check-in se guarda en memoria y empieza vacío al reiniciar la aplicación. Las marcaciones y la bitácora sí quedan guardadas.
