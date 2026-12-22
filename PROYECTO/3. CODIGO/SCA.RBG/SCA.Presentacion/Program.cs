using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;
using SCA.Logica.Fachada;
using SCA.Logica.Servicios;

var builder = WebApplication.CreateBuilder(args);
// Muestra las tildes y la ñ tal cual en el HTML.
builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddRazorPages();
builder.Services.AddSession(o => o.IdleTimeout = TimeSpan.FromHours(4));

// BRIDGE: aquí se elige dónde se guardan los datos.
// En appsettings.json, "Repositorio" puede ser "Memoria" (ArrayList), "Excel" o "SqlServer".
// Es el único lugar que cambia: servicios, controles, fachada y pantallas no se tocan.
string tipoRepositorio = builder.Configuration["Repositorio"] ?? "Memoria";
string rutaExcel = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["ArchivoExcel"]!);
string cadenaSql = builder.Configuration.GetConnectionString("SqlServer")!;

if (tipoRepositorio == "SqlServer")   // crea la base y sus tablas la primera vez
    BaseDatosSql.Preparar(cadenaSql, Path.Combine(builder.Environment.ContentRootPath, "Datos", "SCA_RBG_BaseDatos.sql"));

IRepositorio<T> CrearRepositorio<T>() where T : IEntidad, new() => tipoRepositorio switch
{
    "Excel" => new RepositorioExcel<T>(rutaExcel),
    "SqlServer" => new RepositorioSqlServer<T>(cadenaSql),
    _ => new RepositorioMemoria<T>(DatosIniciales.De<T>())
};

// Un servicio por cada tipo de dato.
var fachada = new FachadaSCA(
    new ServicioBasico<PersonalObra>(CrearRepositorio<PersonalObra>()),
    new ServicioBasico<Obra>(CrearRepositorio<Obra>()),
    new ServicioBasico<AsignacionObra>(CrearRepositorio<AsignacionObra>()),
    new ServicioBasico<CodigoQR>(CrearRepositorio<CodigoQR>()),
    new ServicioBasico<MarcacionAsistencia>(CrearRepositorio<MarcacionAsistencia>()),
    new ServicioBasico<Novedad>(CrearRepositorio<Novedad>()),
    new ServicioBasico<CuentaUsuario>(CrearRepositorio<CuentaUsuario>()),
    new ServicioBasico<Rol>(CrearRepositorio<Rol>()),
    new BuzonCorreo(Path.Combine(builder.Environment.ContentRootPath, "CorreosEnviados"),
        builder.Configuration["Correo:Usuario"], builder.Configuration["Correo:ClaveAplicacion"]));   // vacíos = correo simulado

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
