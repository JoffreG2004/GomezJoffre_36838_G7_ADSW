using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>RF-06.02 Activar la cuenta y RF-06.04 Restablecer la contraseña, con el enlace que llegó al correo.</summary>
public class CrearClaveModel : PaginaBase
{
    public CrearClaveModel(FachadaSCA fachada) : base(fachada) { }

    [BindProperty(SupportsGet = true)] public string? Token { get; set; }
    public string? Correo { get; private set; }

    protected override void Cargar() => Correo = fachada.BuscarPorToken(Token)?.Correo;
    public IActionResult OnPost(string? nueva, string? confirmacion)
    {
        var r = fachada.DefinirClave(Token, nueva, confirmacion);
        if (r.Exito) HttpContext.Session.Clear();      // si había otra cuenta abierta en este navegador, se cierra
        return Terminar(r, "/Acceso");
    }
}
