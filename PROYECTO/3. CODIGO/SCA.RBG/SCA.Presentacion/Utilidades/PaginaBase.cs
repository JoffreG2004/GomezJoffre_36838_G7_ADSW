using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SCA.Logica.Fachada;

namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Base de todas las pantallas. Guarda la fachada del sistema
/// y el mensaje que se muestra después de cada operación.
/// </summary>
public abstract class PaginaBase : PageModel
{
    protected readonly FachadaSCA fachada;

    protected PaginaBase(FachadaSCA fachada) => this.fachada = fachada;

    public FachadaSCA Fachada => fachada;

    [TempData] public string? Mensaje { get; set; }
    [TempData] public bool MensajeOk { get; set; }

    // Datos de la sesión iniciada
    public string? RolSesion => HttpContext.Session.GetString("Rol");          // nombre, para mostrar
    public string? IdRolSesion => HttpContext.Session.GetString("IdRol");      // Id, para reglas por actor
    public string? PantallasSesion => HttpContext.Session.GetString("Pantallas");   // permisos del rol (RF-08.04)
    public string IdPersonalSesion => HttpContext.Session.GetString("IdPersonal") ?? "";
    public bool EsColaborador => IdRolSesion == Permisos.Colaborador;

    /// <summary>Dirección del sitio, para armar los enlaces que se envían por correo.</summary>
    protected string UrlBase => $"{Request.Scheme}://{Request.Host}";

    /// <summary>Antes de cada pedido revisa que el rol de la sesión tenga permiso para esta pantalla.</summary>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext contexto)
    {
        if (!Permisos.Puede(PantallasSesion, Request.Path.Value ?? "/"))
        {
            TempData["Mensaje"] = "Tu rol (" + RolSesion + ") no tiene permiso para abrir esa pantalla.";
            TempData["MensajeOk"] = false;
            contexto.Result = Redirect("/");
        }
    }

    // Lee un número con punto decimal (como lo envía el navegador), sin importar el idioma de Windows.
    protected static double Numero(string? texto) =>
        double.TryParse(texto, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;

    protected IActionResult Avisar(bool exito, string mensaje)
    {
        Mensaje = mensaje;
        MensajeOk = exito;
        return RedirectToPage();
    }
}
