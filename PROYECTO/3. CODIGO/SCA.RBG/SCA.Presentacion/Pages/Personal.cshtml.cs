using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-04 Gestionar personal de obra.</summary>
public class PersonalModel : PaginaBase
{
    public PersonalModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPostRegistrar(string nombres, string documento, string tipo, string funcion)
    {
        var r = fachada.RegistrarPersonal(nombres, documento, tipo, funcion);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostEstado(string idPersonal)
    {
        var r = fachada.CambiarEstadoPersonal(idPersonal);
        return Avisar(r.Exito, r.Mensaje);
    }
}
