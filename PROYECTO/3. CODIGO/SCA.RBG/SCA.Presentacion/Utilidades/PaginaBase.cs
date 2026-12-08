using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SCA.Logica.Fachada;

namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Base de todas las pantallas. Solo guarda la fachada (la única clase de lógica que conocen)
/// y el mensaje que se muestra después de cada operación.
/// </summary>
public abstract class PaginaBase : PageModel
{
    protected readonly FachadaSCA fachada;

    protected PaginaBase(FachadaSCA fachada) => this.fachada = fachada;

    public FachadaSCA Fachada => fachada;

    [TempData] public string? Mensaje { get; set; }
    [TempData] public bool MensajeOk { get; set; }

    protected IActionResult Avisar(bool exito, string mensaje)
    {
        Mensaje = mensaje;
        MensajeOk = exito;
        return RedirectToPage();
    }
}
