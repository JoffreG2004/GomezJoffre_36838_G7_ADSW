using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>Cambiar la contraseña.</summary>
public class ClaveModel : PaginaBase
{
    public ClaveModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPost(string actual, string nueva)
    {
        string idUsuario = HttpContext.Session.GetString("IdUsuario")!;
        var r = fachada.CambiarContrasena(idUsuario, actual ?? "", nueva ?? "");
        if (r.Exito) HttpContext.Session.SetString("Sello", fachada.SelloSesion(fachada.BuscarCuenta(idUsuario)!));   // esta sesión sigue abierta
        return Avisar(r.Exito, r.Mensaje);
    }
}
