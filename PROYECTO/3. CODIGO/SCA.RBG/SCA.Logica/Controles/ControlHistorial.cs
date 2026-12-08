using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Puntos acumulados por persona, para el tablero gamificado.</summary>
public record Puntaje(string IdPersonal, string Nombres, int Puntos, string Nivel);

/// <summary>CU-09 Consultar asistencia e historial de marcaciones, con filtros.</summary>
public class ControlHistorial
{
    private readonly Servicio<MarcacionAsistencia> marcaciones;
    private readonly Servicio<PersonalObra> personal;

    public ControlHistorial(Servicio<MarcacionAsistencia> marcaciones, Servicio<PersonalObra> personal)
    {
        this.marcaciones = marcaciones;
        this.personal = personal;
    }

    public List<MarcacionAsistencia> Consultar(string? idPersonal, DateTime? fecha) =>
        marcaciones.Filtrar(m => (string.IsNullOrEmpty(idPersonal) || m.IdPersonal == idPersonal)
                              && (fecha == null || m.FechaHora.Date == fecha.Value.Date))
                   .OrderByDescending(m => m.FechaHora).ToList();

    public List<Puntaje> Ranking() =>
        personal.Filtrar(p => p.TipoPersonal == "Colaborador")
                .Select(p =>
                {
                    int puntos = marcaciones.Filtrar(m => m.IdPersonal == p.Id).Sum(m => m.Puntos);
                    return new Puntaje(p.Id, p.Nombres, puntos, Nivel(puntos));
                })
                .OrderByDescending(r => r.Puntos).ToList();

    public static string Nivel(int puntos) => puntos switch
    {
        >= 300 => "Maestro de obra",
        >= 150 => "Capataz",
        >= 60 => "Oficial",
        _ => "Aprendiz"
    };

    public string UltimaMarcacionId() =>
        marcaciones.Listar().OrderByDescending(m => m.FechaHora).FirstOrDefault()?.Id ?? "";
}
