using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>RF-06.01 Iniciar sesión.</summary>
public class IndexModel : PaginaBase
{
    public IndexModel(FachadaSCA fachada, IConfiguration config) : base(fachada) => Demostracion = config.GetValue<bool>("ModoDemostracion");

    public bool Demostracion { get; }
    public string? Correo { get; private set; }
    [FromQuery] public string? Volver { get; set; }

    public IActionResult OnPost(string? correo, string? clave)
    {
        Correo = correo;
        var r = fachada.IniciarSesion(correo, clave);
        if (!r.Exito) return Terminar(r);
        HttpContext.Session.Clear();
        SesionActiva.Abrir(HttpContext, fachada, r.Dato!.Id);
        return Url.IsLocalUrl(Volver) ? LocalRedirect(Volver) : Redirect("/");
    }
}
