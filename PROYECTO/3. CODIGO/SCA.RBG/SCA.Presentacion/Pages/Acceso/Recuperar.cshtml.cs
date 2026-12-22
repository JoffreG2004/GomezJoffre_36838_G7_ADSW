using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>RF-06.04 Solicitar la recuperación de la contraseña.</summary>
public class RecuperarModel : PaginaBase
{
    public RecuperarModel(FachadaSCA fachada) : base(fachada) { }
    public IActionResult OnPost(string? correo) => Terminar(fachada.SolicitarRecuperacion(correo, UrlBase));
}
