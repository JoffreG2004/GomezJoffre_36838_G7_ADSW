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

// ------------------------------------------------------------------
// BRIDGE: aquí se elige CÓMO se guardan los datos.
// En appsettings.json, "Repositorio" puede ser "Memoria" (ArrayList) o "Excel".
// Es el único lugar que cambia para pasar de un repositorio a otro:
// los servicios, los controles, la fachada y las pantallas no se tocan.
// ------------------------------------------------------------------
bool usarExcel = builder.Configuration["Repositorio"] == "Excel";
string rutaExcel = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["ArchivoExcel"]!);

IRepositorio<T> CrearRepositorio<T>() where T : IEntidad, new() =>
    usarExcel ? new RepositorioExcel<T>(rutaExcel)
              : new RepositorioMemoria<T>(DatosIniciales.De<T>());

// FACHADA: se arma una sola vez con un servicio (abstracción del Bridge) por cada tipo de dato.
var fachada = new FachadaSCA(
    new ServicioBasico<PersonalObra>(CrearRepositorio<PersonalObra>()),
    new ServicioBasico<Obra>(CrearRepositorio<Obra>()),
    new ServicioBasico<AsignacionObra>(CrearRepositorio<AsignacionObra>()),
    new ServicioBasico<CodigoQR>(CrearRepositorio<CodigoQR>()),
    new ServicioBasico<MarcacionAsistencia>(CrearRepositorio<MarcacionAsistencia>()),
    new ServicioBasico<Novedad>(CrearRepositorio<Novedad>()),
    new ServicioBasico<CuentaUsuario>(CrearRepositorio<CuentaUsuario>()),
    new ServicioBasico<Rol>(CrearRepositorio<Rol>()));

builder.Services.AddSingleton(fachada);   // las pantallas reciben solo la fachada

var app = builder.Build();
app.UseStaticFiles();
app.UseSession();

// Si no hay sesión iniciada, se envía a la pantalla de acceso (CU-06).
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

// Lo usa la pantalla de asistencia para refrescarse cuando hay un check-in nuevo, registrado o no.
// El número lo mantiene el TableroSupervisor, que es un observador del check-in (patrón Observer).
app.MapGet("/api/ultimo-checkin", (FachadaSCA f) => Results.Text(f.UltimoCheckIn().ToString()));

app.MapRazorPages();
app.Run();
