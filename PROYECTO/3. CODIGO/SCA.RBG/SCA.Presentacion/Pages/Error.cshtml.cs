using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace SCA.Presentacion.Pages;

/// <summary>Muestra qué hacer cuando algo falla, sin detalles técnicos (RNF-28).</summary>
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string Detalle { get; private set; } = "";

    public void OnGet() => Explicar();
    public void OnPost() => Explicar();

    private void Explicar() => Detalle = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error switch
    {
        IOException => "El archivo de datos está abierto en otro programa. Cierra el archivo de Excel y vuelve a intentar. No se guardó ningún cambio incompleto.",
        SqlException => "No hay conexión con la base de datos. Revisa que SQL Server esté encendido y vuelve a intentar.",
        _ => "Vuelve al inicio e intenta otra vez. Si se repite, comunícalo al administrador del sistema."
    };
}
