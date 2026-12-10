using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>Cierra la sesión.</summary>
public class SalirModel : PageModel
{
    public IActionResult OnGet()
    {
        HttpContext.Session.Clear();
        return Redirect("/Acceso");
    }
}
