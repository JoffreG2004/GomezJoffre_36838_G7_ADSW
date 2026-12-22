using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-03 Generar (RF-03.01), exportar (RF-03.02), desactivar (RF-03.03) y consultar (RF-03.05) los QR.</summary>
public class CodigosQRModel : PaginaBase
{
    public CodigosQRModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarQR };

    [BindProperty(SupportsGet = true)] public string? Nombre { get; set; }
    public List<EstadoQR> Lista { get; private set; } = new();

    protected override void Cargar()
    {
        var r = fachada.ConsultarQR(Actor, Nombre);
        if (r.Exito) Lista = r.Dato!; else Error = r.Mensaje;
    }

    public IActionResult OnPostGenerar(string idPersonal) => Terminar(fachada.GenerarQR(Actor, idPersonal));
    public IActionResult OnPostDesactivar(string idPersonal, string? motivo) => Terminar(fachada.DesactivarQR(Actor, idPersonal, motivo));
    public IActionResult OnGetDescargar(string idPersonal, string? formato) => Descargar(fachada.ExportarQR(Actor, idPersonal, formato));
}
