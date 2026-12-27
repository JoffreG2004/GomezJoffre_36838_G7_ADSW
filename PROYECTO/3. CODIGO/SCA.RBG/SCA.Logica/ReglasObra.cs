using System.Globalization;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica;

/// <summary>Un horario aplicado a un día concreto, con sus cuatro horas ya convertidas en fecha y hora.</summary>
public record Turno(HorarioObra Horario, DateTime Fecha, DateTime Inicio, DateTime SalidaDescanso, DateTime RegresoDescanso, DateTime Fin)
{
    public DateTime HoraDe(string tipo) => tipo switch
    {
        Catalogos.Entrada => Inicio,
        Catalogos.SalidaDescanso => SalidaDescanso,
        Catalogos.RegresoDescanso => RegresoDescanso,
        _ => Fin
    };

    /// <summary>Arma el turno: si una hora es menor que la anterior, pertenece al día siguiente (turno nocturno).</summary>
    public static Turno De(HorarioObra h, DateTime fecha)
    {
        var inicio = fecha.Date + TimeSpan.Parse(h.HoraInicio);
        DateTime Siguiente(string hora, DateTime anterior)
        {
            var f = fecha.Date + TimeSpan.Parse(hora);
            return f <= anterior && h.FinalizaDiaSiguiente ? f.AddDays(1) : f;
        }
        var salida = Siguiente(h.HoraSalidaDescanso, inicio);
        var regreso = Siguiente(h.HoraRegresoDescanso, salida);
        return new Turno(h, fecha.Date, inicio, salida, regreso, Siguiente(h.HoraFin, regreso));
    }
}

/// <summary>
/// Reglas de obras y asignaciones que dependen de la fecha (ANX-ASISTENCIA). Las usan los controles
/// de asistencia, obras, novedades e historial, para que todos respondan lo mismo.
/// </summary>
public class ReglasObra
{
    public const int HorasAntes = 2;       // se puede marcar la Entrada hasta 2 horas antes del inicio
    public const int HorasDespues = 6;     // y la Salida final hasta 6 horas después del fin

    private readonly Almacen datos;
    public ReglasObra(Almacen datos) => this.datos = datos;

    // ---------------- Asignaciones ----------------

    /// <summary>true si la asignación cubre ese día (sin importar si después se cerró).</summary>
    public static bool Cubre(AsignacionObra a, DateTime dia) => a.FechaInicio.Date <= dia.Date && (a.FechaFin == null || a.FechaFin.Value.Date >= dia.Date);

    /// <summary>true si la asignación permite trabajar en ese momento.</summary>
    public static bool VigenteEn(AsignacionObra a, DateTime momento) =>
        Cubre(a, momento) && !(a.FechaCierre != null && a.FechaFin == momento.Date && a.FechaCierre.Value.Date == momento.Date && a.FechaCierre <= momento);

    public const string Programada = "Programada", Vigente = "Vigente", Cerrada = "Cerrada";
    public static readonly string[] EstadosAsignacion = { Programada, Vigente, Cerrada };

    /// <summary>Estado de la asignación hoy: Programada, Vigente o Cerrada.</summary>
    public string Estado(AsignacionObra a)
    {
        var ahora = Reloj.Ahora;
        if (VigenteEn(a, ahora)) return Vigente;
        return a.FechaInicio.Date > ahora.Date && datos.Obras.Buscar(a.IdObra)?.Estado == "Activa" ? Programada : Cerrada;
    }

    public List<AsignacionObra> VigentesDe(string idPersonal, DateTime momento) =>
        datos.Asignaciones.Filtrar(a => a.IdPersonal == idPersonal && VigenteEn(a, momento) && datos.Obras.Buscar(a.IdObra)?.Estado == "Activa");

    /// <summary>Asignaciones de Supervisor que están vigentes en la obra en ese momento.</summary>
    public List<AsignacionObra> Supervisores(string idObra, DateTime momento) =>
        datos.Asignaciones.Filtrar(a => a.IdObra == idObra && VigenteEn(a, momento) && EsSupervisor(a.IdPersonal));

    public bool EsSupervisor(string idPersonal) => datos.Personal.Buscar(idPersonal)?.TipoPersonal == Catalogos.Supervisor;

    /// <summary>true si esa persona supervisó la obra ese día. Define el alcance de un Supervisor (RF-07.01 y RF-09.02).</summary>
    public bool Superviso(string idPersonal, string idObra, DateTime dia) =>
        EsSupervisor(idPersonal) && datos.Asignaciones.Filtrar(a => a.IdPersonal == idPersonal && a.IdObra == idObra && Cubre(a, dia)).Count > 0;

    public bool Asignado(string idPersonal, string idObra, DateTime dia) =>
        datos.Asignaciones.Filtrar(a => a.IdPersonal == idPersonal && a.IdObra == idObra && Cubre(a, dia)).Count > 0;

    /// <summary>Modalidad de los Colaboradores: QR si la obra tiene al menos un Supervisor vigente; si no, enlace personal.</summary>
    public string ModalidadColaboradores(string idObra, DateTime momento) =>
        Supervisores(idObra, momento).Count > 0 ? Catalogos.ModalidadQR : Catalogos.ModalidadEnlace;

    // ---------------- Configuración y horarios por versión ----------------

    /// <summary>Todas las obras con su configuración. Una obra que otra persona está registrando en este instante aparece cuando termina de guardarse.</summary>
    public List<Obra> Obras()
    {
        var guardadas = datos.Configuraciones.Listar().Select(c => c.IdObra).ToHashSet();
        return datos.Obras.Listar().Where(o => guardadas.Contains(o.Id)).ToList();
    }

    /// <summary>Versión de la obra que rige ese día. Si la obra todavía no empieza, la primera.</summary>
    public ConfiguracionObra Configuracion(string idObra, DateTime dia)
    {
        var versiones = Versiones(idObra);
        return versiones.LastOrDefault(c => c.VigenteDesde.Date <= dia.Date) ?? versiones.First();
    }

    public List<ConfiguracionObra> Versiones(string idObra) => datos.Configuraciones.Filtrar(c => c.IdObra == idObra).OrderBy(c => c.Version).ToList();

    /// <summary>Última versión registrada, aunque empiece a regir en el futuro. Es la que se compara al actualizar.</summary>
    public ConfiguracionObra UltimaVersion(string idObra) => Versiones(idObra).Last();

    public string NombreObra(string idObra) => datos.Obras.Buscar(idObra) == null ? "Sin registro" : Configuracion(idObra, Reloj.Hoy).Nombre;

    public static bool Rige(HorarioObra h, DateTime dia) => h.VigenteDesde.Date <= dia.Date && (h.VigenteHasta == null || h.VigenteHasta.Value.Date >= dia.Date);

    private static string NombreDia(DateTime dia) => Catalogos.Dias[((int)dia.DayOfWeek + 6) % 7];

    /// <summary>Turnos de la obra que empiezan ese día, con la versión del horario que rige ese día.</summary>
    public List<Turno> Turnos(string idObra, DateTime dia) =>
        datos.Horarios.Filtrar(h => h.IdObra == idObra && Rige(h, dia) && h.Dias.Split(',').Contains(NombreDia(dia)))
            .Select(h => Turno.De(h, dia)).OrderBy(t => t.Inicio).ToList();

    /// <summary>
    /// Turno al que corresponde una Entrada en ese momento: el que está en curso o empieza en menos de 2 horas.
    /// Si hay dos posibles, el que empieza más cerca. Null si la obra no trabaja a esa hora.
    /// </summary>
    public Turno? TurnoPara(string idObra, DateTime momento) =>
        new[] { -1, 0, 1 }.SelectMany(d => Turnos(idObra, momento.Date.AddDays(d)))
            .Where(t => momento >= t.Inicio.AddHours(-HorasAntes) && momento < t.Fin)
            .OrderBy(t => (t.Inicio - momento).Duration()).FirstOrDefault();

    public Turno TurnoDe(Jornada j) => Turno.De(datos.Horarios.Buscar(j.IdVersionHorario)!, j.Fecha);

    public static string Texto(HorarioObra h) =>
        $"{h.HoraInicio} a {h.HoraFin}{(h.FinalizaDiaSiguiente ? " (día siguiente)" : "")}, descanso {h.HoraSalidaDescanso} a {h.HoraRegresoDescanso}";

    // ---------------- Jornadas ----------------

    public static bool Abierta(Jornada j) => j.Estado is Catalogos.EnCurso or Catalogos.EnDescanso or Catalogos.Reanudada;

    public List<Jornada> Abiertas(Func<Jornada, bool> condicion) => datos.Jornadas.Filtrar(j => Abierta(j) && condicion(j));

    /// <summary>Describe la jornada para los mensajes: persona, fecha y obra.</summary>
    public string Texto(Jornada j) => $"{datos.NombreDe(j.IdPersonal)}, {Fecha(j.Fecha)}, {NombreObra(j.IdObra)}";

    /// <summary>
    /// Marcación que vale para cada tipo: el último ajuste aprobado o, si no hay, la original (ANX-CALCULO-HORAS-NOMINA, regla 8).
    /// </summary>
    public Dictionary<string, MarcacionAsistencia> Efectivas(string idJornada) =>
        datos.Marcaciones.Filtrar(m => m.IdJornada == idJornada).GroupBy(m => m.Tipo)
            .ToDictionary(g => g.Key, g => g.OrderBy(m => m.Estado == "Ajustada" ? 1 : 0).ThenBy(m => m.FechaRegistro).Last());

    /// <summary>
    /// Horas definitivas: la jornada tiene las 4 marcaciones y ninguna novedad ni corrección pendiente de esa fecha.
    /// </summary>
    public bool Definitiva(Jornada j) => j.Estado == Catalogos.Cerrada && j.MinutosNomina != null && Pendientes(j).Count == 0;

    public List<Novedad> Pendientes(Jornada j) => NovedadesDe(j).Where(n => n.Estado == "Pendiente").ToList();

    public List<Novedad> NovedadesDe(Jornada j) => datos.Novedades.Filtrar(n =>
        n.IdJornada == j.Id || (n.IdJornada == "" && n.IdPersonal == j.IdPersonal && n.IdObra == j.IdObra && n.FechaJornada.Date == j.Fecha.Date));

    // ---------------- Textos ----------------
    public static string Fecha(DateTime f) => f.ToString("yyyy-MM-dd");
    public static string Horas(int minutos) => Math.Round(minutos / 60m, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.GetCultureInfo("es-EC"));
    public static string Coordenada(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
}
