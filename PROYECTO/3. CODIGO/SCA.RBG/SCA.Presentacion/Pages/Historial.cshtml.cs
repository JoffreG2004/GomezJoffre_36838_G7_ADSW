using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-09 Consultar asistencia e historial.</summary>
public class HistorialModel : PaginaBase
{
    public HistorialModel(FachadaSCA fachada) : base(fachada) { }

    [BindProperty(SupportsGet = true)] public string? IdPersonal { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? Fecha { get; set; }
    public List<MarcacionAsistencia> Marcaciones { get; private set; } = new();

    public void OnGet() => Marcaciones = fachada.ConsultarHistorial(IdPersonal, Fecha);
}
