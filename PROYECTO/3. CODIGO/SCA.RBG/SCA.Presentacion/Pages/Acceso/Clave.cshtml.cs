using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>RF-06.03 Cambiar la contraseña con la sesión iniciada.</summary>
public class ClaveModel : PaginaBase
{
    public ClaveModel(FachadaSCA fachada) : base(fachada) { }

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext contexto)
    {
        if (HttpContext.Items["Actor"] == null) contexto.Result = Redirect("/Acceso?volver=/Acceso/Clave");
    }

    public IActionResult OnPost(string? actual, string? nueva, string? confirmacion)
    {
        var r = fachada.CambiarClave(Actor, actual, nueva, confirmacion);
        if (r.Exito) SesionActiva.Abrir(HttpContext, fachada, Actor.IdCuenta);     // esta sesión sigue; las demás se cierran
        return Terminar(r);
    }
}
