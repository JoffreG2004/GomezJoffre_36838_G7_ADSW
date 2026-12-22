using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Novedades y correcciones (CU-07).</summary>
public class NovedadesModel : PaginaBase
{
    public NovedadesModel(FachadaSCA fachada) : base(fachada) { }

    public bool PuedeDecidir => IdRolSesion == Permisos.Gerente;
    // RF-07.03: el Supervisor (y el Gerente) pide agregar la marcación que no se hizo con el QR.
    public bool PuedePedirOmitida => IdRolSesion == Permisos.Supervisor || IdRolSesion == Permisos.Gerente;

    // El colaborador solo ve y reporta sus propias novedades.
    public List<PersonalObra> Personas =>
        fachada.ListarPersonal().Where(p => !EsColaborador || p.Id == IdPersonalSesion).ToList();
    public List<Novedad> Solicitudes =>
        fachada.ListarNovedades().Where(n => !EsColaborador || n.IdPersonal == IdPersonalSesion).ToList();
    public List<MarcacionAsistencia> Marcaciones =>
        fachada.MarcacionesCorregibles().Where(m => !EsColaborador || m.IdPersonal == IdPersonalSesion).ToList();

    public IActionResult OnPostReportar(string idPersonal, string tipo, string descripcion,
        string? idMarcacion, string? tipoMarcacion, DateTime? fechaHora)
    {
        if (EsColaborador) idPersonal = IdPersonalSesion;
        if (tipo == SCA.Logica.Controles.ControlNovedades.Omitida && !PuedePedirOmitida)
            return Avisar(false, "Solo el Supervisor o el Gerente piden agregar una marcación omitida.");
        var r = fachada.ReportarNovedad(idPersonal, tipo, descripcion, idMarcacion, tipoMarcacion, fechaHora);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostDecidir(string idNovedad, bool aprobar, string? observacion)
    {
        if (!PuedeDecidir) return Avisar(false, "Solo el Gerente General aprueba o rechaza novedades.");
        var r = fachada.DecidirNovedad(idNovedad, aprobar, observacion);
        return Avisar(r.Exito, r.Mensaje);
    }
}
