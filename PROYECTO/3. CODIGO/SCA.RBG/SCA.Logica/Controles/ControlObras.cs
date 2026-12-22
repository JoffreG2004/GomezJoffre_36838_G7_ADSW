using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Obras: registrar, actualizar (RF-05.03) y finalizar obras (RF-05.06);
/// asignar, reasignar (RF-05.04) y retirar personal (RF-05.05).
/// </summary>
public class ControlObras
{
    private readonly Servicio<Obra> obras;
    private readonly Servicio<AsignacionObra> asignaciones;
    private readonly Servicio<PersonalObra> personal;
    private readonly Servicio<MarcacionAsistencia> marcaciones;
    private readonly Servicio<Novedad> novedades;

    public ControlObras(Servicio<Obra> obras, Servicio<AsignacionObra> asignaciones, Servicio<PersonalObra> personal,
        Servicio<MarcacionAsistencia> marcaciones, Servicio<Novedad> novedades)
    {
        this.obras = obras;
        this.asignaciones = asignaciones;
        this.personal = personal;
        this.marcaciones = marcaciones;
        this.novedades = novedades;
    }

    public List<Obra> ListarObras() => obras.Listar();
    public List<AsignacionObra> ListarAsignaciones() => asignaciones.Filtrar(a => a.Estado == "Vigente");
    public List<AsignacionObra> ListarRetiros() =>
        asignaciones.Filtrar(a => a.Estado == "Retirada").OrderByDescending(a => a.FechaRetiro).ToList();

    /// <summary>Obra activa en la que trabaja hoy la persona, o null si no tiene.</summary>
    public Obra? ObraVigenteDe(string idPersonal)
    {
        var asignacion = ListarAsignaciones().FirstOrDefault(a => a.IdPersonal == idPersonal);
        var obra = asignacion == null ? null : obras.Buscar(asignacion.IdObra);
        return obra?.Estado == "Activa" ? obra : null;
    }

    // ---------------- Obras ----------------

    public Resultado<Obra> RegistrarObra(string nombre, string ubicacion, string horaEntrada, double latitud = 0, double longitud = 0)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Obra>.Error("El nombre de la obra es obligatorio.");
        if (!TimeOnly.TryParse(horaEntrada, out _)) return Resultado<Obra>.Error("La hora de entrada debe tener el formato HH:mm.");

        var obra = new Obra { Id = obras.SiguienteId("OBR"), Nombre = nombre.Trim(), Ubicacion = ubicacion?.Trim() ?? "", HoraEntrada = horaEntrada, Latitud = latitud, Longitud = longitud };
        obras.Agregar(obra);
        return Resultado<Obra>.Ok("Obra registrada: " + obra.Nombre + ".", obra);
    }

    /// <summary>
    /// RF-05.03: cambia los datos, el horario y el perímetro de una obra Activa.
    /// Si cambia la hora de entrada, la nueva rige desde la fecha indicada y la anterior se conserva
    /// para los días previos, así no se alteran las jornadas ya registradas.
    /// </summary>
    public Resultado<Obra> ActualizarObra(string idObra, string nombre, string ubicacion, string horaEntrada, DateTime rigeDesde, double latitud, double longitud)
    {
        var obra = obras.Buscar(idObra);
        if (obra == null) return Resultado<Obra>.Error("No se encontró la obra.");
        if (obra.Estado != "Activa") return Resultado<Obra>.Error("Solo se actualizan obras Activas.");
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Obra>.Error("El nombre de la obra es obligatorio.");
        if (!TimeOnly.TryParse(horaEntrada, out _)) return Resultado<Obra>.Error("La hora de entrada debe tener el formato HH:mm.");

        if (horaEntrada != obra.HoraEntrada)
        {
            if (rigeDesde.Date < DateTime.Today) return Resultado<Obra>.Error("El nuevo horario no puede regir desde una fecha pasada.");
            obra.HoraAnterior = HoraDelDia(obra, rigeDesde.Date.AddDays(-1));   // la que regía justo antes del cambio
            obra.HoraEntrada = horaEntrada;
            obra.HorarioDesde = rigeDesde.Date;
        }
        obra.Nombre = nombre.Trim();
        obra.Ubicacion = ubicacion?.Trim() ?? "";
        obra.Latitud = latitud;
        obra.Longitud = longitud;
        obras.Actualizar(obra);
        return Resultado<Obra>.Ok("Obra " + obra.Id + " actualizada.", obra);
    }

    /// <summary>Hora de entrada que rige en una fecha: la anterior hasta el día del cambio y la nueva desde ese día.</summary>
    public static string HoraDelDia(Obra obra, DateTime fecha) =>
        obra.HoraAnterior != "" && fecha.Date < obra.HorarioDesde ? obra.HoraAnterior : obra.HoraEntrada;

    /// <summary>RF-05.06: finaliza la obra si no tiene personal asignado, jornadas abiertas ni novedades pendientes.</summary>
    public Resultado<Obra> FinalizarObra(string idObra)
    {
        var obra = obras.Buscar(idObra);
        if (obra == null) return Resultado<Obra>.Error("No se encontró la obra.");
        if (ListarAsignaciones().Any(a => a.IdObra == idObra))
            return Resultado<Obra>.Error("Primero retira al personal asignado a la obra.");

        // Jornada abierta: alguien marcó hoy en la obra y todavía no marca la salida.
        var abiertas = marcaciones.Filtrar(m => m.IdObra == idObra && m.FechaHora.Date == DateTime.Today)
            .GroupBy(m => m.IdPersonal)
            .Count(g => g.OrderBy(m => m.FechaHora).Last().Tipo != "Salida");
        if (abiertas > 0)
            return Resultado<Obra>.Error($"La obra tiene {abiertas} jornada(s) abierta(s) hoy. Espera a que se marque la salida.");

        // Novedades pendientes del personal que trabajó en la obra.
        var personasDeLaObra = asignaciones.Filtrar(a => a.IdObra == idObra).Select(a => a.IdPersonal).ToHashSet();
        int pendientes = novedades.Filtrar(n => n.Estado == "Pendiente" && personasDeLaObra.Contains(n.IdPersonal)).Count;
        if (pendientes > 0)
            return Resultado<Obra>.Error($"Hay {pendientes} novedad(es) pendiente(s) del personal de la obra. Decídelas primero.");

        obra.Estado = "Finalizada";
        obras.Actualizar(obra);
        return Resultado<Obra>.Ok("Obra finalizada: " + obra.Nombre + ".", obra);
    }

    // ---------------- Asignaciones ----------------

    public Resultado<AsignacionObra> Asignar(string idPersonal, string idObra)
    {
        var persona = personal.Buscar(idPersonal);
        var obra = obras.Buscar(idObra);
        if (persona == null || obra == null) return Resultado<AsignacionObra>.Error("Selecciona una persona y una obra.");
        if (persona.Estado != "Activo") return Resultado<AsignacionObra>.Error(persona.Nombres + " está inactivo.");
        if (obra.Estado != "Activa") return Resultado<AsignacionObra>.Error("La obra ya está finalizada.");
        if (ListarAsignaciones().Any(a => a.IdPersonal == idPersonal))
            return Resultado<AsignacionObra>.Error(persona.Nombres + " ya tiene una obra vigente. Usa Reasignar para cambiarlo de obra.");

        var asignacion = new AsignacionObra { Id = asignaciones.SiguienteId("ASG"), IdPersonal = idPersonal, IdObra = idObra };
        asignaciones.Agregar(asignacion);
        return Resultado<AsignacionObra>.Ok(persona.Nombres + " asignado a " + obra.Nombre + ".", asignacion);
    }

    /// <summary>
    /// RF-05.04: cambia a la persona de obra en una sola acción.
    /// La asignación anterior se cierra el día anterior y la nueva empieza hoy.
    /// </summary>
    public Resultado<AsignacionObra> Reasignar(string idAsignacion, string idObraNueva)
    {
        var actual = asignaciones.Buscar(idAsignacion);
        var nueva = obras.Buscar(idObraNueva);
        if (actual == null || actual.Estado != "Vigente") return Resultado<AsignacionObra>.Error("La asignación ya no está vigente.");
        if (nueva == null || nueva.Estado != "Activa") return Resultado<AsignacionObra>.Error("Selecciona una obra Activa.");
        if (nueva.Id == actual.IdObra) return Resultado<AsignacionObra>.Error("La persona ya trabaja en esa obra.");
        var bloqueo = UltimoSupervisor(actual);
        if (bloqueo != null) return Resultado<AsignacionObra>.Error(bloqueo);

        actual.Estado = "Retirada";
        actual.FechaRetiro = DateTime.Today.AddDays(-1);
        actual.Motivo = "Reasignado a " + nueva.Nombre;
        asignaciones.Actualizar(actual);

        var asignacion = new AsignacionObra { Id = asignaciones.SiguienteId("ASG"), IdPersonal = actual.IdPersonal, IdObra = nueva.Id, FechaInicio = DateTime.Today };
        asignaciones.Agregar(asignacion);
        string nombre = personal.Buscar(actual.IdPersonal)?.Nombres ?? actual.IdPersonal;
        return Resultado<AsignacionObra>.Ok($"{nombre} reasignado a {nueva.Nombre} desde hoy.", asignacion);
    }

    /// <summary>
    /// RF-05.05: retira a la persona de la obra con fecha y motivo. La persona sigue Activa
    /// y queda libre para otra asignación. No se puede dejar sin Supervisor a una obra con colaboradores.
    /// </summary>
    public Resultado<AsignacionObra> Retirar(string idAsignacion, DateTime fechaRetiro, string motivo)
    {
        var asignacion = asignaciones.Buscar(idAsignacion);
        if (asignacion == null || asignacion.Estado != "Vigente") return Resultado<AsignacionObra>.Error("La asignación ya no está vigente.");
        if (string.IsNullOrWhiteSpace(motivo)) return Resultado<AsignacionObra>.Error("Escribe el motivo del retiro.");
        if (fechaRetiro.Date < asignacion.FechaInicio.Date || fechaRetiro.Date > DateTime.Today)
            return Resultado<AsignacionObra>.Error("La fecha de retiro debe estar entre el inicio de la asignación y hoy.");
        var bloqueo = UltimoSupervisor(asignacion);
        if (bloqueo != null) return Resultado<AsignacionObra>.Error(bloqueo);

        asignacion.Estado = "Retirada";
        asignacion.FechaRetiro = fechaRetiro.Date;
        asignacion.Motivo = motivo.Trim();
        asignaciones.Actualizar(asignacion);
        string nombre = personal.Buscar(asignacion.IdPersonal)?.Nombres ?? asignacion.IdPersonal;
        return Resultado<AsignacionObra>.Ok(nombre + " retirado de la obra. Sigue activo y puede asignarse a otra obra.", asignacion);
    }

    // Devuelve un mensaje si la asignación es del único Supervisor de una obra que todavía tiene colaboradores.
    private string? UltimoSupervisor(AsignacionObra asignacion)
    {
        if (personal.Buscar(asignacion.IdPersonal)?.TipoPersonal != "Supervisor") return null;
        var otros = ListarAsignaciones().Where(a => a.IdObra == asignacion.IdObra && a.Id != asignacion.Id)
                                         .Select(a => personal.Buscar(a.IdPersonal)).ToList();
        bool quedanColaboradores = otros.Any(p => p?.TipoPersonal == "Colaborador");
        bool hayOtroSupervisor = otros.Any(p => p?.TipoPersonal == "Supervisor");
        return quedanColaboradores && !hayOtroSupervisor
            ? "Es el único Supervisor de la obra y aún hay colaboradores asignados. Asigna otro Supervisor primero."
            : null;
    }
}
