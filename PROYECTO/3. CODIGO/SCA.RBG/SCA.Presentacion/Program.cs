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

// Dónde se guardan los datos: en appsettings.json, "Repositorio" puede ser "Memoria" o "Excel".
bool usarExcel = builder.Configuration["Repositorio"] == "Excel";
string rutaExcel = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["ArchivoExcel"]!);

IRepositorio<T> CrearRepositorio<T>() where T : IEntidad, new() =>
    usarExcel ? new RepositorioExcel<T>(rutaExcel)
              : new RepositorioMemoria<T>(DatosIniciales.De<T>());

// Un servicio por cada tipo de dato.
var fachada = new FachadaSCA(
    new ServicioBasico<PersonalObra>(CrearRepositorio<PersonalObra>()),
    new ServicioBasico<Obra>(CrearRepositorio<Obra>()),
    new ServicioBasico<AsignacionObra>(CrearRepositorio<AsignacionObra>()),
    new ServicioBasico<CodigoQR>(CrearRepositorio<CodigoQR>()),
    new ServicioBasico<MarcacionAsistencia>(CrearRepositorio<MarcacionAsistencia>()),
    new ServicioBasico<Novedad>(CrearRepositorio<Novedad>()),
    new ServicioBasico<CuentaUsuario>(CrearRepositorio<CuentaUsuario>()),
    new ServicioBasico<Rol>(CrearRepositorio<Rol>()));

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
    await siguiente();
});

// La pantalla de asistencia lo consulta para refrescarse cuando hay un check-in nuevo.
app.MapGet("/api/ultimo-checkin", (FachadaSCA f) => Results.Text(f.UltimoCheckIn().ToString()));

app.MapRazorPages();
app.Run();
