using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>CU-06 Acceder al sistema: cambiar la contraseña.</summary>
public class ClaveModel : PaginaBase
{
    public ClaveModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPost(string actual, string nueva)
    {
        var r = fachada.CambiarContrasena(HttpContext.Session.GetString("IdUsuario")!, actual ?? "", nueva ?? "");
        return Avisar(r.Exito, r.Mensaje);
    }
}
