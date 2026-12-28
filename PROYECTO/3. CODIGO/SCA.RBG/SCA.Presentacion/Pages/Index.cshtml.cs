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

    public List<(string Icono, int Numero, string Texto)> Cifras { get; } = new();
    public List<Puntaje> Puntajes { get; private set; } = new();
    public List<(string Obra, int Personas)> PorObra { get; private set; } = new();
    public int EnObra { get; private set; }
    public bool SoloPropio { get; private set; }

    protected override void Cargar()
    {
        bool verPersonal = Actor.Puede(Permisos.ConsultarPersonal) || Actor.Puede(Permisos.ConsultarObra);
        if (verPersonal)
        {
            var hoy = fachada.JornadasDeHoy(Actor);
            var abiertas = hoy.Where(ReglasObra.Abierta).ToList();
            var nombres = fachada.ObrasFiltro(Actor).ToDictionary(o => o.Id, o => o.Nombre);
            EnObra = abiertas.Count;
            PorObra = abiertas.GroupBy(j => j.IdObra).Select(g => (nombres.GetValueOrDefault(g.Key, g.Key), g.Count())).OrderByDescending(x => x.Item2).ToList();
            Cifras.Add(("kpi-jornadas", hoy.Count, "Jornadas de hoy"));
            Cifras.Add(("kpi-obra", EnObra, "Personas en obra"));
        }
        if (Actor.Puede(Permisos.ValidarNovedades)) Cifras.Add(("kpi-solicitudes", fachada.ListarNovedades(Actor, "Pendiente").Count + fachada.AdicionalesPendientes(Actor).Count, "Solicitudes por decidir"));

        SoloPropio = !verPersonal;
        var visibles = fachada.PersonasFiltro(Actor).Select(p => p.Id).ToHashSet();
        Puntajes = fachada.Ranking().Where(r => SoloPropio ? r.IdPersonal == Actor.IdPersonal : visibles.Contains(r.IdPersonal)).ToList();
    }

}
