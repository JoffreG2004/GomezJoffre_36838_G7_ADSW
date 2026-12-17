using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Novedades y correcciones.</summary>
public class NovedadesModel : PaginaBase
{
    public NovedadesModel(FachadaSCA fachada) : base(fachada) { }

    public bool PuedeDecidir => IdRolSesion == Permisos.Gerente;

    // El colaborador solo ve y reporta sus propias novedades.
    public List<SCA.Datos.Entidades.PersonalObra> Personas =>
        fachada.ListarPersonal().Where(p => !EsColaborador || p.Id == IdPersonalSesion).ToList();
    public List<SCA.Datos.Entidades.Novedad> Solicitudes =>
        fachada.ListarNovedades().Where(n => !EsColaborador || n.IdPersonal == IdPersonalSesion).ToList();

    public IActionResult OnPostReportar(string idPersonal, string tipo, string descripcion)
    {
        if (EsColaborador) idPersonal = IdPersonalSesion;
        var r = fachada.ReportarNovedad(idPersonal, tipo, descripcion);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostDecidir(string idNovedad, bool aprobar)
    {
        if (!PuedeDecidir) return Avisar(false, "Solo el Gerente General aprueba o rechaza novedades.");
        var r = fachada.DecidirNovedad(idNovedad, aprobar);
        return Avisar(r.Exito, r.Mensaje);
    }
}
