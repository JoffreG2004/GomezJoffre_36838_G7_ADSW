using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Personal de obra (CU-04).</summary>
public class PersonalModel : PaginaBase
{
    public PersonalModel(FachadaSCA fachada) : base(fachada) { }

    // Persona que se está editando (llega en la dirección: /Personal?editar=PER-001)
    [BindProperty(SupportsGet = true)] public string? Editar { get; set; }

    public IActionResult OnPostRegistrar(string nombres, string documento, string tipo, string funcion)
    {
        var r = fachada.RegistrarPersonal(nombres, documento, tipo, funcion);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostActualizar(string idPersonal, string nombres, string documento, string funcion)
    {
        var r = fachada.ActualizarPersonal(idPersonal, nombres, documento, funcion);
        Mensaje = r.Mensaje;
        MensajeOk = r.Exito;
        return RedirectToPage(new { editar = r.Exito ? null : idPersonal });   // si hay error, sigue abierto el formulario
    }

    public IActionResult OnPostEstado(string idPersonal)
    {
        var r = fachada.CambiarEstadoPersonal(idPersonal);
        return Avisar(r.Exito, r.Mensaje);
    }
}
