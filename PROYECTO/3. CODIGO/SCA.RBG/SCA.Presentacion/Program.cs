using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Fachada;
using SCA.Logica.Servicios;
using SCA.Presentacion.Conexion;

var builder = WebApplication.CreateBuilder(args);
// Muestra las tildes y la ñ tal cual en el HTML.
builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddRazorPages();
builder.Services.AddSession(o => o.IdleTimeout = TimeSpan.FromHours(4));

// Los datos de conexión están en la clase Credenciales. La real no se sube a GitHub; si no existe,
// se compila la plantilla vacía y el sistema arranca en Memoria con el correo simulado.
static string? Valor(string credencial, string? alternativa) => credencial != "" ? credencial : alternativa;

// BRIDGE: ConexionDatos elige dónde se guardan los datos ("Memoria", "Excel" o "SqlServer").
// Servicios, controles, fachada y pantallas no cambian.
string raiz = builder.Environment.ContentRootPath;
var conexion = new ConexionDatos(
    Valor(Credenciales.Repositorio, builder.Configuration["Repositorio"]),
    Path.Combine(raiz, builder.Configuration["ArchivoExcel"]!),
    Credenciales.CadenaSqlServer,
    Path.Combine(raiz, "Datos", "SCA_RBG_BaseDatos.sql"));

// Un servicio por cada tipo de dato.
var fachada = new FachadaSCA(
    new ServicioBasico<PersonalObra>(conexion.Crear<PersonalObra>()),
    new ServicioBasico<Obra>(conexion.Crear<Obra>()),
    new ServicioBasico<AsignacionObra>(conexion.Crear<AsignacionObra>()),
    new ServicioBasico<CodigoQR>(conexion.Crear<CodigoQR>()),
    new ServicioBasico<MarcacionAsistencia>(conexion.Crear<MarcacionAsistencia>()),
    new ServicioBasico<Novedad>(conexion.Crear<Novedad>()),
    new ServicioBasico<CuentaUsuario>(conexion.Crear<CuentaUsuario>()),
    new ServicioBasico<Rol>(conexion.Crear<Rol>()),
    new BuzonCorreo(Path.Combine(builder.Environment.ContentRootPath, "CorreosEnviados"),
        Valor(Credenciales.CorreoUsuario, builder.Configuration["Correo:Usuario"]),
        Valor(Credenciales.CorreoClaveAplicacion, builder.Configuration["Correo:ClaveAplicacion"])));   // vacíos = correo simulado

builder.Services.AddSingleton(fachada);

var app = builder.Build();
app.UseStaticFiles();
app.UseSession();

// Si no hay sesión iniciada, se envía a la pantalla de acceso.
app.Use(async (contexto, siguiente) =>
{
    var ruta = contexto.Request.Path.Value ?? "";
    bool libre = ruta.StartsWith("/Acceso") || ruta.StartsWith("/css") || ruta.StartsWith("/api") || ruta.StartsWith("/favicon");
    if (!libre && string.IsNullOrEmpty(contexto.Session.GetString("IdUsuario")))
    {
        contexto.Response.Redirect("/Acceso?volver=" + Uri.EscapeDataString(ruta + contexto.Request.QueryString));
        return;
    }

    // Si cambió la contraseña (RF-06.04), el rol de la cuenta (RF-08.02) o los permisos del rol (RF-08.04),
    // o la cuenta ya no está Activa, la sesión abierta antes deja de servir y se vuelve a pedir el acceso.
    string? idUsuario = contexto.Session.GetString("IdUsuario");
    if (!libre && idUsuario != null)
    {
        var fachadaSca = contexto.RequestServices.GetRequiredService<FachadaSCA>();
        var cuenta = fachadaSca.BuscarCuenta(idUsuario);
        if (cuenta == null || cuenta.Estado != "Activa" || fachadaSca.SelloSesion(cuenta) != contexto.Session.GetString("Sello"))
        {
            contexto.Session.Clear();
            contexto.Response.Redirect("/Acceso");
            return;
        }
        contexto.Session.SetString("Rol", cuenta.Rol);   // si el rol cambió de nombre (RF-08.08), se muestra el nuevo
    }
    await siguiente();
});

// La pantalla de asistencia lo consulta para refrescarse cuando hay un check-in nuevo.
app.MapGet("/api/ultimo-checkin", (FachadaSCA f) => Results.Text(f.UltimoCheckIn().ToString()));

app.MapRazorPages();
app.Run();
