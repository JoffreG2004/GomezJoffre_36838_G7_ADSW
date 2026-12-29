using Microsoft.AspNetCore.Mvc.Filters;
using SCA.Logica.Archivos;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>Muestra la dirección del sistema y su QR para abrirlo en un celular de la misma red. Solo se ve en la computadora del sistema.</summary>
public class CelularModel : PaginaBase
{
    public CelularModel(FachadaSCA fachada) : base(fachada) { }

    public string? Direccion { get; } = RedLocal.Direccion();
    public string Qr => "data:image/png;base64," + Convert.ToBase64String(ImagenQR.Png(Direccion!));

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext contexto)
    {
        if (!RedLocal.EsEstaComputadora(HttpContext)) contexto.Result = Redirect("/Acceso");
    }
}
