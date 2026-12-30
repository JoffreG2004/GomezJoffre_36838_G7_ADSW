using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Archivos;
using SCA.Logica.Fachada;
using SCA.Logica.Servicios;
using SCA.Presentacion.Conexion;
using SCA.Presentacion.Utilidades;

// Los formularios envían fechas y números en formato universal (2026-12-22 y 0.5) sin importar el idioma de Windows
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = new CultureInfo("es");
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;     // licencia gratuita para uso académico

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
string raiz = builder.Environment.ContentRootPath;

// Muestra las tildes y la ñ tal cual en el HTML.
builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddRazorPages();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);      // un pedido mal escrito se rechaza con 400, también en desarrollo
builder.Services.AddDataProtection().SetApplicationName("SCA.RBG");
builder.Services.AddSession(o => { o.IdleTimeout = TimeSpan.FromHours(4); o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax; });

// HTTP solo para esta computadora; los celulares entran por HTTPS, que es lo que pide el navegador para usar cámara y ubicación
int puertoHttp = config.GetValue("PuertoHttp", 5080), puertoHttps = RedLocal.Puerto = config.GetValue("PuertoHttps", 5443);
builder.WebHost.ConfigureKestrel(k =>
{
    k.ListenAnyIP(puertoHttp);
    k.ListenAnyIP(puertoHttps, o => o.UseHttps(h => h.ServerCertificateSelector = (_, _) => RedLocal.Certificado()));
});

// Los datos de conexión salen del archivo cifrado, que pide la clave al arrancar, o de la clase Credenciales. Ninguno se sube
// a GitHub: sin ellos se compila la plantilla vacía y el sistema arranca en Memoria con el correo simulado.
var cofre = new CofreCredenciales(Path.Combine(raiz, "Conexion"));
if (args is ["proteger"])                                    // lo usa proteger-credenciales.bat
{
    Environment.ExitCode = cofre.Proteger() ? 0 : 1;
    return;
}
var credenciales = cofre.Obtener();
static string? Valor(string credencial, string? alternativa) => credencial != "" ? credencial : alternativa;

// BRIDGE: ConexionDatos elige dónde se guardan los datos ("Memoria", "Excel" o "SqlServer").
// Servicios, controles, fachada y pantallas no cambian.
var conexion = new ConexionDatos(
    Valor(credenciales.Repositorio, config["Repositorio"]),
    Path.Combine(raiz, config["ArchivoExcel"]!),
    Valor(credenciales.CadenaSqlServer, config.GetConnectionString("SqlServer")),
    Path.Combine(raiz, "Datos", "SCA_RBG_BaseDatos.sql"));

// Un servicio por cada tipo de dato.
Servicio<T> Crear<T>() where T : IEntidad, new() => new ServicioBasico<T>(conexion.Crear<T>());
var datos = new Almacen
{
    Personal = Crear<PersonalObra>(), Obras = Crear<Obra>(), Configuraciones = Crear<ConfiguracionObra>(), Horarios = Crear<HorarioObra>(),
    Asignaciones = Crear<AsignacionObra>(), CodigosQR = Crear<CodigoQR>(), Jornadas = Crear<Jornada>(), Marcaciones = Crear<MarcacionAsistencia>(),
    Novedades = Crear<Novedad>(), Evidencias = Crear<Evidencia>(), Roles = Crear<Rol>(), Usuarios = Crear<CuentaUsuario>(), Bitacora = Crear<EventoBitacora>()
};
string carpetaEvidencias = Path.Combine(raiz, "Evidencias");
var archivos = new ArchivoEvidencias(carpetaEvidencias);
var buzon = new BuzonCorreo(Path.Combine(raiz, "CorreosEnviados"), config["DominiosCorreo"] ?? "",
    Valor(credenciales.CorreoUsuario, config["Correo:Usuario"]), Valor(credenciales.CorreoClaveAplicacion, config["Correo:ClaveAplicacion"]));   // vacíos = correo simulado
builder.Services.AddSingleton(new FachadaSCA(datos, buzon, archivos));

// Respaldo diario cifrado (RNF-12). La carpeta puede estar en otro disco o en la red: se cambia en appsettings.json.
builder.Services.AddSingleton(s =>
{
    var protector = s.GetRequiredService<IDataProtectionProvider>().CreateProtector("Respaldos");
    return new Respaldo(datos, carpetaEvidencias, Path.Combine(raiz, config["CarpetaRespaldos"] ?? "Respaldos"), protector.Protect, protector.Unprotect);
});
builder.Services.AddHostedService<RespaldoDiario>();

var app = builder.Build();

// "dotnet run -- restaurar archivo.respaldo" recupera un respaldo en un repositorio vacío y termina.
if (args is ["restaurar", var archivo])
{
    Console.WriteLine(app.Services.GetRequiredService<Respaldo>().Restaurar(archivo));
    return;
}
CargaInicial.Ejecutar(datos, conexion.Tipo);

app.UseExceptionHandler("/Error");
app.Use(async (contexto, siguiente) =>
{
    // Desde otro equipo, siempre HTTPS
    if (!contexto.Request.IsHttps && contexto.Request.Host.Host is not ("localhost" or "127.0.0.1"))
    {
        contexto.Response.Redirect($"https://{contexto.Request.Host.Host}:{puertoHttps}{contexto.Request.Path}{contexto.Request.QueryString}");
        return;
    }
    await siguiente();
});
// La sesión abierta en otro equipo de la red viaja solo cifrada
app.UseCookiePolicy(new CookiePolicyOptions { OnAppendCookie = c => c.CookieOptions.Secure |= !RedLocal.EsEstaComputadora(c.Context) });
app.UseStaticFiles();
app.UseSession();
app.UseMiddleware<SesionActiva>();
app.MapGet("/salud", () => Results.Text("OK"));      // para el monitoreo de disponibilidad (RNF-19)
// Foto de una persona: /Foto?id=… La lógica revisa quién puede verla
app.MapGet("/Foto", (HttpContext contexto, FachadaSCA fachada, string? id) =>
    fachada.LeerFoto((Actor)contexto.Items["Actor"]!, id) is { } foto ? Results.File(foto, "image/jpeg") : Results.NotFound());
app.MapMarcacion();
app.MapRazorPages();
app.Run();
