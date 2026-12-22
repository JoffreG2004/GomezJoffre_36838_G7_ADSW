using SCA.Datos;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Inicio: las opciones del rol, el resumen del día y los puntos. Cada persona ve solo lo que su rol permite.</summary>
public class IndexModel : PaginaBase
{
    public IndexModel(FachadaSCA fachada) : base(fachada) { }

    public List<(int Numero, string Texto)> Cifras { get; } = new();
    public List<Puntaje> Puntajes { get; private set; } = new();
    public bool SoloPropio { get; private set; }

    protected override void Cargar()
    {
        bool verPersonal = Actor.Puede(Permisos.ConsultarPersonal) || Actor.Puede(Permisos.ConsultarObra);
        if (verPersonal)
        {
            var hoy = fachada.JornadasDeHoy(Actor);
            Cifras.Add((hoy.Count, "jornadas hoy"));
            Cifras.Add((hoy.Count(ReglasObra.Abierta), "personas en obra ahora"));
        }
        if (Actor.Puede(Permisos.ValidarNovedades)) Cifras.Add((fachada.ListarNovedades(Actor, "Pendiente").Count + fachada.AdicionalesPendientes(Actor).Count, "solicitudes por decidir"));

        SoloPropio = !verPersonal;
        var visibles = fachada.PersonasFiltro(Actor).Select(p => p.Id).ToHashSet();
        Puntajes = fachada.Ranking().Where(r => SoloPropio ? r.IdPersonal == Actor.IdPersonal : visibles.Contains(r.IdPersonal)).ToList();
    }

    public static int Porcentaje(int puntos) => puntos switch
    {
        >= 300 => 100,
        >= 150 => (puntos - 150) * 100 / 150,
        >= 60 => (puntos - 60) * 100 / 90,
        _ => puntos * 100 / 60
    };
}
