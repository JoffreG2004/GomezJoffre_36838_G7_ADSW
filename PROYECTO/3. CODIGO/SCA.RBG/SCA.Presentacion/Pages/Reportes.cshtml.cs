using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SCA.Datos;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-02 Generar (RF-02.01) y exportar (RF-02.02) el reporte de horas para nómina.</summary>
[BindProperties(SupportsGet = true)]
public class ReportesModel : PaginaBase
{
    public ReportesModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.GenerarReporte };

    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? IdPersonal { get; set; }
    public string? Tipo { get; set; }
    public string? IdObra { get; set; }
    [BindNever] public Reporte? Reporte { get; private set; }

    // Al abrir la pantalla propone el mes en curso
    protected override void Cargar()
    {
        Desde ??= new DateTime(Reloj.Hoy.Year, Reloj.Hoy.Month, 1);
        Hasta ??= Reloj.Hoy;
    }

    public void OnGetGenerar()
    {
        var r = fachada.GenerarReporte(Actor, Desde, Hasta, IdPersonal, Tipo, IdObra);
        if (r.Exito) Reporte = r.Dato; else Error = r.Mensaje;
    }

    public IActionResult OnGetExportar(string? idReporte, string? formato) => Descargar(fachada.ExportarReporte(Actor, idReporte, formato));
}
