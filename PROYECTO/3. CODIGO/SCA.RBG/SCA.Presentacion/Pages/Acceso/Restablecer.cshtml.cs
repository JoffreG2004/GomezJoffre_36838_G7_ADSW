using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>
/// Pantalla que abre el enlace del correo. Sirve para los dos casos:
/// activar una cuenta Pendiente (RF-06.02) y restablecer la contraseña (RF-06.04).
/// </summary>
public class RestablecerModel : PaginaBase
{
    public RestablecerModel(FachadaSCA fachada) : base(fachada) { }

    [BindProperty(SupportsGet = true)] public string? Token { get; set; }
    public CuentaUsuario? Cuenta { get; set; }
    public string? Error { get; set; }

    public void OnGet() => Cuenta = fachada.BuscarCuentaPorToken(Token);

    public IActionResult OnPost(string nueva, string confirmacion)
    {
        var r = fachada.DefinirClave(Token ?? "", nueva ?? "", confirmacion ?? "");
        if (!r.Exito)
        {
            Cuenta = fachada.BuscarCuentaPorToken(Token);
            Error = r.Mensaje;
            return Page();
        }
        HttpContext.Session.Clear();                // se cierra cualquier sesión abierta en este navegador
        TempData["Mensaje"] = r.Mensaje;
        TempData["MensajeOk"] = true;
        return Redirect("/Acceso");
    }
}
