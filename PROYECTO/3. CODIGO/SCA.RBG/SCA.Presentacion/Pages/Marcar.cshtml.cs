using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// RF-01.06 (enlace personal del Colaborador) y RF-01.07 (cuenta del Supervisor). La identidad sale de la sesión.
/// Muestra solo la siguiente marcación válida (RNF-27).
/// </summary>
public class MarcarModel : PaginaBase
{
    public MarcarModel(FachadaSCA fachada, IConfiguration config) : base(fachada) => Demostracion = config.GetValue<bool>("ModoDemostracion");
    protected override string[] Requiere => new[] { Permisos.MarcarEnlace, Permisos.MarcarSupervisor };

    [BindProperty(SupportsGet = true)] public string? IdObra { get; set; }
    public bool Demostracion { get; }
    public List<SituacionMarcacion> Obras { get; private set; } = new();
    public SituacionMarcacion? Actual { get; private set; }
    public double Latitud { get; private set; }
    public double Longitud { get; private set; }

    protected override void Cargar()
    {
        Obras = fachada.Situacion(Actor);
        // La obra elegida; si no eligió, donde tiene una jornada abierta
        Actual = Obras.FirstOrDefault(o => o.IdObra == IdObra) ?? Obras.FirstOrDefault(o => o.Jornada != null && ReglasObra.Abierta(o.Jornada)) ?? Obras.FirstOrDefault();
        var lugar = fachada.ParaSinConexion(Actor).Obras.FirstOrDefault(o => o.Id == Actual?.IdObra);
        (Latitud, Longitud) = (lugar?.Latitud ?? 0, lugar?.Longitud ?? 0);
    }
}
