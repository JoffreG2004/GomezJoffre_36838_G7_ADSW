using SCA.Datos;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;

namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Pedido que envía la pantalla al marcar. Captura y VersionDatos solo llegan cuando se marcó sin conexión.
/// </summary>
public record PedidoMarcacion(string? Id, string? Modalidad, string? IdObra, string? Token, double? Latitud, double? Longitud, double? Precision,
    int? Antiguedad, DateTimeOffset? Captura, DateTimeOffset? VersionDatos);

/// <summary>Direcciones internas que usan los scripts de marcación. Piden la misma sesión que las pantallas.</summary>
public static class ApiMarcacion
{
    public static void MapMarcacion(this WebApplication app)
    {
        app.MapPost("/api/marcar", (HttpContext contexto, FachadaSCA f, PedidoMarcacion p) =>
        {
            var actor = (Actor)contexto.Items["Actor"]!;
            var envio = new Envio(p.Id, p.Captura is { } c ? Reloj.DesdeNavegador(c) : null, p.VersionDatos is { } v ? Reloj.DesdeNavegador(v) : null);
            var lugar = p is { Latitud: { } lat, Longitud: { } lon, Precision: { } pre } ? new Ubicacion(lat, lon, pre, p.Antiguedad ?? -1) : null;
            var r = p.Modalidad switch
            {
                "qr" => f.MarcarConQR(actor, p.IdObra ?? "", p.Token, envio),
                "enlace" => f.MarcarPorEnlace(actor, lugar, envio),
                "supervisor" => f.MarcarSupervisor(actor, p.IdObra ?? "", lugar, envio),
                _ => Resultado<SCA.Datos.Entidades.MarcacionAsistencia>.Error("Modalidad de marcación no válida.")
            };
            return Results.Json(new { exito = r.Exito, titulo = r.Dato?.Tipo ?? "No registrada", mensaje = r.Mensaje, hora = r.Dato?.FechaHora.ToString("HH:mm") ?? "", puntos = r.Dato?.Puntos ?? 0 });
        });

        // Datos mínimos que el dispositivo guarda cifrados para marcar sin conexión
        app.MapGet("/api/datos-locales", (HttpContext contexto, FachadaSCA f) => Results.Json(f.ParaSinConexion((Actor)contexto.Items["Actor"]!)));

        // La pantalla de escaneo lo consulta para refrescarse cuando hay un check-in nuevo
        app.MapGet("/api/ultimo-checkin", (HttpContext contexto, FachadaSCA f) => Results.Text((f.UltimosCheckIn((Actor)contexto.Items["Actor"]!).FirstOrDefault()?.Numero ?? 0).ToString()));
    }
}
