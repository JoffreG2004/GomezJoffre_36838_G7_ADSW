using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SCA.Presentacion.Pages.Acceso;

public class SalirModel : PageModel
{
    public IActionResult OnGet() => Redirect("/");
    public IActionResult OnPost()
    {
        HttpContext.Session.Clear();
        return Redirect("/Acceso");
    }
}
