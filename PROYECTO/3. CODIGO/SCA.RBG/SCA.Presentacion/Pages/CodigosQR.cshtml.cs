using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// CU-03 Generar (RF-03.01), exportar (RF-03.02), desactivar (RF-03.03) y consultar (RF-03.05) los QR.
/// Primero se busca al Colaborador; el QR solo se dibuja para la persona elegida.
/// </summary>
public class CodigosQRModel : PaginaBase
{
    public const int PorPagina = 10;
    public CodigosQRModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarQR };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public string? Persona { get; set; }
    [FromQuery] public int Pagina { get; set; } = 1;

    public bool Buscando => !string.IsNullOrWhiteSpace(Nombre) || !string.IsNullOrEmpty(Estado);
    public int Total { get; private set; }
    public List<EstadoQR> Lista { get; private set; } = new();
    public EstadoQR? Elegido { get; private set; }
    public Dictionary<string, int> Cuantos { get; private set; } = new();

    protected override void Cargar()
    {
        Cuantos = fachada.ContarQR(Actor);
        if (Buscando)
        {
            var r = fachada.ConsultarQR(Actor, Nombre, Estado);
            if (r.Exito)
            {
                Total = r.Dato!.Count;
                Pagina = Math.Clamp(Pagina, 1, Math.Max(1, (Total + PorPagina - 1) / PorPagina));
                Lista = r.Dato.Skip((Pagina - 1) * PorPagina).Take(PorPagina).ToList();
                if (Total == 1) Persona ??= Lista[0].Persona.Id;
            }
            else Error ??= r.Mensaje;
        }
        if (!string.IsNullOrEmpty(Persona)) Elegido = fachada.ConsultarQRDe(Actor, Persona).Dato;
    }

    /// <summary>Dirección de esta misma búsqueda con otra persona elegida.</summary>
    public string Ver(string idPersonal) => Url.Page("/CodigosQR", null, new { nombre = Nombre, estado = Estado, pagina = Pagina > 1 ? Pagina : (int?)null, persona = idPersonal })!;

    public IActionResult OnPostGenerar(string idPersonal) => Terminar(fachada.GenerarQR(Actor, idPersonal), "/CodigosQR?persona=" + Uri.EscapeDataString(idPersonal));
    public IActionResult OnPostDesactivar(string idPersonal, string? motivo) => Terminar(fachada.DesactivarQR(Actor, idPersonal, motivo), "/CodigosQR?persona=" + Uri.EscapeDataString(idPersonal));
    public IActionResult OnGetDescargar(string idPersonal, string? formato) => Descargar(fachada.ExportarQR(Actor, idPersonal, formato));
}
