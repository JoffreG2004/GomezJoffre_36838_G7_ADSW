using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SCA.Logica;
using SCA.Logica.Fachada;

namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Base de todas las pantallas. Tiene la fachada, el actor de la sesión y el manejo común de los resultados:
/// mensaje de éxito, error conservando lo escrito y confirmación con valores anteriores y nuevos.
/// </summary>
public abstract class PaginaBase : PageModel
{
    protected readonly FachadaSCA fachada;
    protected PaginaBase(FachadaSCA fachada) => this.fachada = fachada;

    public FachadaSCA Fachada => fachada;
    public Actor Actor => (Actor)HttpContext.Items["Actor"]!;

    [TempData] public string? Mensaje { get; set; }

    /// <summary>Por qué no se guardó. Se muestra arriba del formulario, que conserva lo escrito.</summary>
    public string? Error { get; protected set; }

    /// <summary>Cambios que esperan confirmación. Mientras exista, todavía no se guardó nada.</summary>
    public (string Texto, List<Cambio> Cambios)? PorConfirmar { get; private set; }

    /// <summary>Permisos que abren la pantalla: basta con uno. Vacío = cualquier cuenta con sesión.</summary>
    protected virtual string[] Requiere => Array.Empty<string>();

    /// <summary>Carga las listas de la pantalla. Se llama al abrirla y cuando hay que volver a mostrarla.</summary>
    protected virtual void Cargar() { }

    public void OnGet() => Cargar();

    /// <summary>
    /// Dirección del sitio para los enlaces que se envían por correo. Es la de la red, para que abran también en el celular.
    /// No se toma del pedido: así nadie puede hacer que el sistema envíe un enlace que lleve a otro sitio.
    /// </summary>
    protected string UrlBase => RedLocal.Direccion() ?? $"{Request.Scheme}://localhost:{HttpContext.Connection.LocalPort}";

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext contexto)
    {
        if (Requiere.Length > 0 && !Requiere.Any(Actor.Puede))
        {
            contexto.Result = Redirect("/?sinPermiso=1");      // la lógica vuelve a revisarlo en cada operación
            return;
        }
        // Un valor que no es una fecha, una hora o un número (31 de febrero, 25:00, "abc") no llega a la operación
        var mal = ModelState.FirstOrDefault(x => x.Value!.Errors.Count > 0 && !string.IsNullOrWhiteSpace(x.Value.AttemptedValue));
        if (mal.Key == null) return;
        Error = $"{NombreCampo(mal.Key)}: «{mal.Value!.AttemptedValue}» no es un valor válido. Corrígelo y vuelve a intentar.";
        Cargar();
        contexto.Result = Page();
    }

    private static string NombreCampo(string clave) => clave.Split('.').Last().ToLowerInvariant() switch
    {
        "desde" or "fechainicio" => "Fecha inicial", "hasta" or "fechafin" => "Fecha final", "vigentedesde" or "vigentehasta" => "Vigencia", "fecha" => "Fecha", "fechahora" => "Fecha y hora",
        "latitud" => "Latitud", "longitud" => "Longitud", "radio" => "Radio", "minutos" => "Minutos", _ => "Formulario"
    };

    /// <summary>Termina una operación: confirma, muestra el error o vuelve a la pantalla con el mensaje.</summary>
    protected IActionResult Terminar<T>(Resultado<T> r, string? volver = null)
    {
        if (r.Exito)
        {
            Mensaje = r.Mensaje;
            return Redirect(volver ?? Request.Path);
        }
        if (r.PideConfirmacion) PorConfirmar = (r.Mensaje, r.Cambios); else Error = r.Mensaje;
        Cargar();
        return Page();
    }

    /// <summary>Descarga un archivo o, si no se pudo generar, muestra el motivo.</summary>
    protected IActionResult Descargar(Resultado<SCA.Logica.Controles.ArchivoGenerado> r)
    {
        if (r.Dato is { } a) return File(a.Contenido, a.TipoMime, a.Nombre);
        Error = r.Mensaje;
        Cargar();
        return Page();
    }

    /// <summary>Valor de un campo: lo que la persona escribió si ese formulario no se guardó, o el valor actual.</summary>
    public string Campo(string manejador, string nombre, string? actual = "") =>
        Request.HasFormContentType && string.Equals(Request.Query["handler"], manejador, StringComparison.OrdinalIgnoreCase) && Request.Form.TryGetValue(nombre, out var valor)
            ? valor.ToString() : actual ?? "";
}
