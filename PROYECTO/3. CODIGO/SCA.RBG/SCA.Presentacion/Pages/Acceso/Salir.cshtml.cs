using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SCA.Presentacion.Pages.Acceso;

/// <summary>CU-06: cierra la sesión.</summary>
public class SalirModel : PageModel
{
    public IActionResult OnGet()
    {
        HttpContext.Session.Clear();
        return Redirect("/Acceso");
    }
}
