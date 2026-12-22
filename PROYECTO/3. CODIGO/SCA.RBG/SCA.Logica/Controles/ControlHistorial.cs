using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Una de las cuatro marcaciones esperadas. Original y Ajuste son null si no existen.</summary>
public record MarcaVista(string Tipo, DateTime Esperada, MarcacionAsistencia? Original, MarcacionAsistencia? Ajuste, string Responsable)
{
    public MarcacionAsistencia? Vale => Ajuste ?? Original;
}

/// <summary>Detalle de una jornada: explica cómo se obtuvieron sus horas (RF-09).</summary>
public record DetalleJornada(Jornada Jornada, PersonalObra Persona, string Obra, HorarioObra Horario, int VersionConfiguracion, List<MarcaVista> Marcas,
    List<string> Faltantes, List<Novedad> Novedades, bool Definitiva, bool VerCoordenadas)
{
    public int MinutosDescanso => (int)(Turno.De(Horario, Jornada.Fecha).RegresoDescanso - Turno.De(Horario, Jornada.Fecha).SalidaDescanso).TotalMinutes;
    public int MinutosProgramados => (int)(Turno.De(Horario, Jornada.Fecha).Fin - Turno.De(Horario, Jornada.Fecha).Inicio).TotalMinutes - MinutosDescanso;
    /// <summary>Por qué todavía no hay horas definitivas.</summary>
    public string Pendiente => Definitiva ? "" : Faltantes.Count > 0 ? "Falta: " + string.Join(", ", Faltantes) : "Tiene una solicitud pendiente de decisión";
}

/// <summary>Filtros de RF-09.02. Los vacíos no filtran.</summary>
public class FiltroHistorial
{
    public string? IdPersonal { get; set; }
    public string? Tipo { get; set; }
    public string? IdObra { get; set; }
    public string? IdHorario { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Modalidad { get; set; }
    public string? Estado { get; set; }
}

/// <summary>Puntos acumulados por persona, para el tablero gamificado.</summary>
public record Puntaje(string IdPersonal, string Nombres, int Puntos, string Nivel);

/// <summary>CU-09 Consultar Asistencia e Historial. Solo lee: no cambia ningún registro.</summary>
public class ControlHistorial
{
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;

    public ControlHistorial(Almacen datos, ReglasObra reglas, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
    }

    // ---------------- RF-09.01 Asistencia propia ----------------
    public Resultado<List<DetalleJornada>> ConsultarPropia(Actor actor, DateTime? desde, DateTime? hasta, string? estado)
    {
        if (bitacora.SinPermiso<List<DetalleJornada>>(actor, Permisos.ConsultarPropia) is { } error) return error;
        if (datos.Personal.Buscar(actor.IdPersonal) == null) return bitacora.Rechazar<List<DetalleJornada>>(actor, Permisos.ConsultarPropia, actor.Correo, "Tu cuenta no está vinculada con personal de obra.");
        if (RevisarFiltros(desde, hasta, estado) is { Count: > 0 } errores) return Resultado<List<DetalleJornada>>.Error(errores);
        return Resultado<List<DetalleJornada>>.Ok("", Detallar(j => j.IdPersonal == actor.IdPersonal, desde, hasta, estado, false));
    }

    // ---------------- RF-09.02 Registros del personal ----------------
    public Resultado<List<DetalleJornada>> ConsultarPersonal(Actor actor, FiltroHistorial f)
    {
        bool todo = actor.Puede(Permisos.ConsultarPersonal);
        if (!todo && bitacora.SinPermiso<List<DetalleJornada>>(actor, Permisos.ConsultarObra) is { } error) return error;
        var errores = RevisarFiltros(f.Desde, f.Hasta, f.Estado);
        errores.AddRange(Validar.Errores(
            string.IsNullOrEmpty(f.Tipo) ? null : Validar.Catalogo("Tipo de personal", f.Tipo, Catalogos.TiposPersonal),
            string.IsNullOrEmpty(f.Modalidad) ? null : Validar.Catalogo("Modalidad", f.Modalidad, Catalogos.Modalidades),
            string.IsNullOrEmpty(f.IdPersonal) || datos.Personal.Buscar(f.IdPersonal) != null ? null : "Persona: no existe.",
            string.IsNullOrEmpty(f.IdObra) || datos.Obras.Buscar(f.IdObra) != null ? null : "Obra: no existe.",
            string.IsNullOrEmpty(f.IdHorario) || datos.Horarios.Filtrar(h => h.IdHorario == f.IdHorario).Count > 0 ? null : "Horario: no existe."));
        if (errores.Count > 0) return Resultado<List<DetalleJornada>>.Error(errores);

        // El Supervisor solo llega a las obras que supervisa o supervisó
        if (!todo && ((!string.IsNullOrEmpty(f.IdObra) && !Obras(actor).Any(o => o.Id == f.IdObra)) || (!string.IsNullOrEmpty(f.IdPersonal) && !Personas(actor).Any(p => p.Id == f.IdPersonal))))
            return bitacora.Rechazar<List<DetalleJornada>>(actor, Permisos.ConsultarObra, datos.NombreDe(f.IdPersonal ?? ""), "Solo puedes consultar personas y obras bajo tu responsabilidad.");

        bool coordenadas = actor.Puede(Permisos.AuditarUbicacion);
        var lista = Detallar(j => (todo || reglas.Superviso(actor.IdPersonal, j.IdObra, j.Fecha))
                && (string.IsNullOrEmpty(f.IdPersonal) || j.IdPersonal == f.IdPersonal) && (string.IsNullOrEmpty(f.IdObra) || j.IdObra == f.IdObra)
                && (string.IsNullOrEmpty(f.Tipo) || datos.Personal.Buscar(j.IdPersonal)?.TipoPersonal == f.Tipo)
                && (string.IsNullOrEmpty(f.IdHorario) || datos.Horarios.Buscar(j.IdVersionHorario)?.IdHorario == f.IdHorario), f.Desde, f.Hasta, f.Estado, coordenadas)
            .Where(d => string.IsNullOrEmpty(f.Modalidad) || d.Marcas.Any(m => m.Vale?.Modalidad == f.Modalidad)).ToList();
        bitacora.Registrar(actor, todo ? Permisos.ConsultarPersonal : Permisos.ConsultarObra, string.IsNullOrEmpty(f.IdPersonal) ? "Personal de obra" : datos.NombreDe(f.IdPersonal),
            $"Consulta de {lista.Count} jornadas{(coordenadas ? " con coordenadas" : "")}.");
        return Resultado<List<DetalleJornada>>.Ok("", lista);
    }

    private static List<string> RevisarFiltros(DateTime? desde, DateTime? hasta, string? estado) => Validar.Errores(
        desde > hasta ? "Fechas: la inicial no puede ser posterior a la final." : null,
        string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, Catalogos.EstadosJornada));

    private List<DetalleJornada> Detallar(Func<Jornada, bool> alcance, DateTime? desde, DateTime? hasta, string? estado, bool coordenadas)
    {
        var marcaciones = datos.Marcaciones.Listar().ToLookup(m => m.IdJornada);       // una sola lectura para todas las jornadas
        return datos.Jornadas.Filtrar(j => (desde == null || j.Fecha >= desde) && (hasta == null || j.Fecha <= hasta) && (string.IsNullOrEmpty(estado) || j.Estado == estado) && alcance(j))
            .OrderByDescending(j => j.Fecha).ThenBy(j => datos.NombreDe(j.IdPersonal)).Select(j => Detalle(j, marcaciones[j.Id].ToList(), coordenadas)).ToList();
    }

    private DetalleJornada Detalle(Jornada j, List<MarcacionAsistencia> todas, bool coordenadas)
    {
        var turno = reglas.TurnoDe(j);
        var marcas = Catalogos.Marcaciones.Select(tipo =>
        {
            var original = todas.FirstOrDefault(m => m.Tipo == tipo && m.Estado != "Ajustada");
            var ajuste = todas.Where(m => m.Tipo == tipo && m.Estado == "Ajustada").OrderBy(m => m.FechaRegistro).LastOrDefault();
            string responsable = (ajuste ?? original) is { } m ? datos.NombreCuenta(m.IdResponsable) : "";
            return new MarcaVista(tipo, turno.HoraDe(tipo), Proteger(original), Proteger(ajuste), responsable);
        }).ToList();
        return new DetalleJornada(j, datos.Personal.Buscar(j.IdPersonal)!, reglas.NombreObra(j.IdObra), turno.Horario, datos.Configuraciones.Buscar(j.IdConfiguracion)?.Version ?? 1,
            marcas, marcas.Where(m => m.Vale == null).Select(m => m.Tipo).ToList(), reglas.NovedadesDe(j).OrderBy(n => n.FechaRegistro).ToList(), reglas.Definitiva(j), coordenadas);

        // Sin el permiso de auditoría, las coordenadas no salen de la lógica
        MarcacionAsistencia? Proteger(MarcacionAsistencia? m)
        {
            if (m != null && !coordenadas) { m.Latitud = null; m.Longitud = null; m.Precision = null; }
            return m;
        }
    }

    // ---------------- Listas para los filtros, según el alcance ----------------
    public List<(string Id, string Nombre)> Obras(Actor actor) =>
        datos.Obras.Listar().Where(o => actor.Puede(Permisos.ConsultarPersonal) || actor.Puede(Permisos.GenerarReporte)
                || datos.Asignaciones.Filtrar(a => a.IdPersonal == actor.IdPersonal && a.IdObra == o.Id && reglas.EsSupervisor(a.IdPersonal)).Count > 0)
            .Select(o => (o.Id, reglas.NombreObra(o.Id))).OrderBy(o => o.Item2).ToList();

    public List<PersonalObra> Personas(Actor actor)
    {
        if (actor.Puede(Permisos.ConsultarPersonal) || actor.Puede(Permisos.GenerarReporte)) return datos.Personal.Listar().OrderBy(p => p.NombreCompleto).ToList();
        var obras = Obras(actor).Select(o => o.Id).ToList();
        var ids = datos.Asignaciones.Filtrar(a => obras.Contains(a.IdObra)).Select(a => a.IdPersonal).ToHashSet();
        return datos.Personal.Filtrar(p => ids.Contains(p.Id)).OrderBy(p => p.NombreCompleto).ToList();
    }

    public List<(string IdHorario, string Texto)> Horarios(Actor actor)
    {
        var obras = Obras(actor).ToDictionary(o => o.Id, o => o.Nombre);
        return datos.Horarios.Filtrar(h => obras.ContainsKey(h.IdObra)).GroupBy(h => h.IdHorario).Select(g => g.OrderBy(h => h.Version).Last())
            .Select(h => (h.IdHorario, $"{obras[h.IdObra]}: {h.HoraInicio} a {h.HoraFin}")).OrderBy(h => h.Item2).ToList();
    }

    /// <summary>Jornadas de hoy dentro del alcance del actor, para el resumen del inicio.</summary>
    public List<Jornada> DeHoy(Actor actor) => datos.Jornadas.Filtrar(j => (j.Fecha == Reloj.Hoy || ReglasObra.Abierta(j))
        && (actor.Puede(Permisos.ConsultarPersonal) || (actor.Puede(Permisos.ConsultarObra) && reglas.Superviso(actor.IdPersonal, j.IdObra, j.Fecha))));

    // ---------------- Puntos ----------------
    public List<Puntaje> Ranking()
    {
        var puntos = datos.Marcaciones.Listar().GroupBy(m => m.IdPersonal).ToDictionary(g => g.Key, g => g.Sum(m => m.Puntos));
        return datos.Personal.Filtrar(p => p.TipoPersonal == Catalogos.Colaborador && p.Estado == "Activo")
            .Select(p => new Puntaje(p.Id, p.NombreCompleto, puntos.GetValueOrDefault(p.Id), Nivel(puntos.GetValueOrDefault(p.Id)))).OrderByDescending(r => r.Puntos).ToList();
    }

    public static string Nivel(int puntos) => puntos switch
    {
        >= 300 => "Maestro de obra",
        >= 150 => "Capataz",
        >= 60 => "Oficial",
        _ => "Aprendiz"
    };
}
