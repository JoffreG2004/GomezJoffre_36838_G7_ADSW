using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Obras y asignaciones (CU-05).</summary>
public class ObrasModel : PaginaBase
{
    public ObrasModel(FachadaSCA fachada) : base(fachada) { }

    // Obra que se está editando (llega en la dirección: /Obras?editar=OBR-001)
    [BindProperty(SupportsGet = true)] public string? Editar { get; set; }

    public IActionResult OnPostObra(string nombre, string ubicacion, string horaEntrada, string? latitud, string? longitud)
    {
        var r = fachada.RegistrarObra(nombre, ubicacion, horaEntrada, Numero(latitud), Numero(longitud));
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostActualizar(string idObra, string nombre, string ubicacion, string horaEntrada, DateTime rigeDesde, string? latitud, string? longitud)
    {
        var r = fachada.ActualizarObra(idObra, nombre, ubicacion, horaEntrada, rigeDesde, Numero(latitud), Numero(longitud));
        Mensaje = r.Mensaje;
        MensajeOk = r.Exito;
        return r.Exito ? RedirectToPage() : RedirectToPage(new { editar = idObra });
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

    public IActionResult OnPostReasignar(string idAsignacion, string idObraNueva)
    {
        var r = fachada.ReasignarPersonal(idAsignacion, idObraNueva);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostRetirar(string idAsignacion, DateTime fechaRetiro, string motivo)
    {
        var r = fachada.RetirarAsignacion(idAsignacion, fechaRetiro, motivo);
        return Avisar(r.Exito, r.Mensaje);
    }
}
