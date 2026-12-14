using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Obras y asignaciones.</summary>
public class ObrasModel : PaginaBase
{
    public ObrasModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPostObra(string nombre, string ubicacion, string horaEntrada, string? latitud, string? longitud)
    {
        var r = fachada.RegistrarObra(nombre, ubicacion, horaEntrada, Numero(latitud), Numero(longitud));
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostFinalizar(string idObra)
    {
        var r = fachada.FinalizarObra(idObra);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostAsignar(string idPersonal, string idObra)
    {
        var r = fachada.AsignarPersonal(idPersonal, idObra);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostRetirar(string idAsignacion)
    {
        var r = fachada.RetirarAsignacion(idAsignacion);
        return Avisar(r.Exito, r.Mensaje);
    }
}
