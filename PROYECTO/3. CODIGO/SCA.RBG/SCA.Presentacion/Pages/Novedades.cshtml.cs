using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Novedades y correcciones.</summary>
public class NovedadesModel : PaginaBase
{
    public NovedadesModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPostReportar(string idPersonal, string tipo, string descripcion)
    {
        var r = fachada.ReportarNovedad(idPersonal, tipo, descripcion);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostDecidir(string idNovedad, bool aprobar)
    {
        var r = fachada.DecidirNovedad(idNovedad, aprobar);
        return Avisar(r.Exito, r.Mensaje);
    }
}
