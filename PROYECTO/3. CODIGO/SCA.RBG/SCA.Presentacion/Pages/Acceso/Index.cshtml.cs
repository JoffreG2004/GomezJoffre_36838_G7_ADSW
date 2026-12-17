using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>Inicio de sesión.</summary>
public class IndexModel : PaginaBase
{
    public IndexModel(FachadaSCA fachada) : base(fachada) { }

    [BindProperty] public string Correo { get; set; } = "";
    [BindProperty] public string Clave { get; set; } = "";
    public string? Error { get; set; }

    public IActionResult OnPost(string? volver)
    {
        var resultado = fachada.IniciarSesion(Correo, Clave);
        if (!resultado.Exito) { Error = resultado.Mensaje; return Page(); }

        HttpContext.Session.SetString("IdUsuario", resultado.Dato!.Id);
        HttpContext.Session.SetString("Correo", resultado.Dato.Correo);
        HttpContext.Session.SetString("Rol", resultado.Dato.Rol);
        HttpContext.Session.SetString("IdRol", fachada.RolPorNombre(resultado.Dato.Rol)?.Id ?? "");
        HttpContext.Session.SetString("Sello", resultado.Dato.ClaveHash);   // si la clave cambia, esta sesión se cierra
        HttpContext.Session.SetString("IdPersonal", resultado.Dato.IdPersonal);
        return LocalRedirect(string.IsNullOrEmpty(volver) ? "/" : volver);
    }
}
