using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-03 Gestionar códigos QR: generar o reemplazar, consultar y desactivar.</summary>
public class CodigosQRModel : PaginaBase
{
    public CodigosQRModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPostGenerar(string idPersonal)
    {
        var r = fachada.GenerarQR(idPersonal);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostDesactivar(string idQR)
    {
        var r = fachada.DesactivarQR(idQR);
        return Avisar(r.Exito, r.Mensaje);
    }
}
