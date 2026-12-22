using SCA.Logica.Fachada;

namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Revisa la sesión en cada pedido y deja al actor listo para la página. Si cambió la contraseña, el rol, sus permisos
/// o el estado de la cuenta, el sello ya no coincide y la sesión se cierra (RNF-20).
/// </summary>
public class SesionActiva
{
    private static readonly string[] libres = { "/Acceso", "/CrearClave", "/Error", "/salud" };

    private readonly RequestDelegate siguiente;
    public SesionActiva(RequestDelegate siguiente) => this.siguiente = siguiente;

    public async Task InvokeAsync(HttpContext contexto, FachadaSCA fachada)
    {
        string? id = contexto.Session.GetString("IdCuenta");
        if (id != null)
        {
            string sello = fachada.SelloSesion(id);
            if (sello != "" && sello == contexto.Session.GetString("Sello")) contexto.Items["Actor"] = fachada.CrearActor(id);
            else contexto.Session.Clear();
        }

        var ruta = contexto.Request.Path;
        if (contexto.Items["Actor"] == null && !libres.Any(l => ruta.StartsWithSegments(l, StringComparison.OrdinalIgnoreCase)))
        {
            if (ruta.StartsWithSegments("/api")) contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else contexto.Response.Redirect("/Acceso?volver=" + Uri.EscapeDataString(ruta + contexto.Request.QueryString));
            return;
        }
        // Las páginas con datos personales no se guardan en el navegador
        contexto.Response.Headers.CacheControl = "no-store";
        await siguiente(contexto);
    }

    public static void Abrir(HttpContext contexto, FachadaSCA fachada, string idCuenta)
    {
        contexto.Session.SetString("IdCuenta", idCuenta);
        contexto.Session.SetString("Sello", fachada.SelloSesion(idCuenta));
    }
}
