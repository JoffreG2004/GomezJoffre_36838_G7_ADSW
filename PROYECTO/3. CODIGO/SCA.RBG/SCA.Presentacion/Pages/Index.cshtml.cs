using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Tablero gamificado: resumen del día y puntos de cada colaborador.</summary>
public class IndexModel : PaginaBase
{
    public IndexModel(FachadaSCA fachada) : base(fachada) { }

    public List<Puntaje> Ranking { get; private set; } = new();
    public int MarcacionesHoy { get; private set; }
    public int PersonalActivo { get; private set; }
    public int NovedadesPendientes { get; private set; }

    public void OnGet()
    {
        Ranking = fachada.Ranking();
        MarcacionesHoy = fachada.ConsultarHistorial(null, DateTime.Today).Count;
        PersonalActivo = fachada.ListarPersonal().Count(p => p.Estado == "Activo");
        NovedadesPendientes = fachada.ListarNovedades().Count(n => n.Estado == "Pendiente");
    }

    public static int Porcentaje(int puntos) => puntos switch
    {
        >= 300 => 100,
        >= 150 => (puntos - 150) * 100 / 150,
        >= 60 => (puntos - 60) * 100 / 90,
        _ => puntos * 100 / 60
    };
}
