using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>RF-06.04: pedir el enlace para restablecer la contraseña.</summary>
public class RecuperarModel : PaginaBase
{
    public RecuperarModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPost(string correo)
    {
        var r = fachada.SolicitarRecuperacion(correo ?? "", UrlBase);
        return Avisar(r.Exito, r.Mensaje);
    }
}
