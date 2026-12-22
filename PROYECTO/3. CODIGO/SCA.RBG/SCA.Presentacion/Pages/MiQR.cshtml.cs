using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>RF-03.04 El Colaborador ve y descarga su propio QR.</summary>
public class MiQRModel : PaginaBase
{
    public MiQRModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.VerQRPropio };

    public EstadoQR? QR { get; private set; }

    protected override void Cargar()
    {
        var r = fachada.ConsultarQRPropio(Actor);
        if (r.Exito) QR = r.Dato; else Error = r.Mensaje;
    }

    public IActionResult OnGetDescargar(string? formato) => Descargar(fachada.ExportarQRPropio(Actor, formato));
}
