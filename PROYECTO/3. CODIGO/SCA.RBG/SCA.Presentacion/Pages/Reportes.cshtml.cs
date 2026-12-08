using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-02 Generar reportes de horas por persona y exportarlos a Excel.</summary>
public class ReportesModel : PaginaBase
{
    public ReportesModel(FachadaSCA fachada) : base(fachada) { }

    [BindProperty(SupportsGet = true)] public DateTime Desde { get; set; } = DateTime.Today.AddDays(-6);
    [BindProperty(SupportsGet = true)] public DateTime Hasta { get; set; } = DateTime.Today;
    public List<FilaReporte> Filas { get; private set; } = new();
    public string? Error { get; private set; }

    public void OnGet()
    {
        var r = fachada.GenerarReporte(Desde, Hasta);
        if (r.Exito) Filas = r.Dato!; else Error = r.Mensaje;
    }

    public IActionResult OnGetExportar()
    {
        var r = fachada.GenerarReporte(Desde, Hasta);
        if (!r.Exito) return Avisar(false, r.Mensaje);
        var archivo = fachada.ExportarReporte(r.Dato!, Desde, Hasta);
        return File(archivo, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Reporte_horas_{Desde:yyyyMMdd}_{Hasta:yyyyMMdd}.xlsx");
    }
}
