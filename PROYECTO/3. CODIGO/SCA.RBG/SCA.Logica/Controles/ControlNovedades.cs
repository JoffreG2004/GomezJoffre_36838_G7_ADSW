using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Novedades y correcciones: reportar y aprobar o rechazar. Nada se elimina.
/// RF-07.02: una Corrección señala la marcación exacta y la hora correcta; al aprobarla se ajusta esa marcación.
/// RF-07.03: una Marcación omitida pide agregar la marcación que no se hizo con el QR; al aprobarla se agrega.
/// En los dos casos la marcación guarda una observación con la novedad que la cambió.
/// </summary>
public class ControlNovedades
{
    public const string Correccion = "Corrección";
    public const string Omitida = "Marcación omitida";

    private readonly Servicio<Novedad> novedades;
    private readonly Servicio<PersonalObra> personal;
    private readonly Servicio<MarcacionAsistencia> marcaciones;
    private readonly Servicio<AsignacionObra> asignaciones;

    public ControlNovedades(Servicio<Novedad> novedades, Servicio<PersonalObra> personal,
        Servicio<MarcacionAsistencia> marcaciones, Servicio<AsignacionObra> asignaciones)
    {
        this.novedades = novedades;
        this.personal = personal;
        this.marcaciones = marcaciones;
        this.asignaciones = asignaciones;
    }

    public List<Novedad> Listar() => novedades.Listar().OrderByDescending(n => n.Fecha).ToList();

    /// <summary>Marcaciones de los últimos 30 días que se pueden corregir.</summary>
    public List<MarcacionAsistencia> MarcacionesCorregibles() =>
        marcaciones.Filtrar(m => m.FechaHora >= DateTime.Today.AddDays(-30)).OrderByDescending(m => m.FechaHora).ToList();

    public Resultado<Novedad> Reportar(string idPersonal, string tipo, string descripcion,
        string? idMarcacion = null, string? tipoMarcacion = null, DateTime? fechaHora = null)
    {
        if (personal.Buscar(idPersonal) == null) return Resultado<Novedad>.Error("Selecciona a la persona.");
        if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Trim().Length < 10)
            return Resultado<Novedad>.Error("Describe la novedad con al menos 10 caracteres.");

        var novedad = new Novedad { Id = "", IdPersonal = idPersonal, Tipo = tipo, Descripcion = descripcion.Trim() };

        if (tipo == Correccion)
        {
            var marcacion = marcaciones.Buscar(idMarcacion ?? "");
            if (marcacion == null || marcacion.IdPersonal != idPersonal)
                return Resultado<Novedad>.Error("Selecciona la marcación de la persona que quieres corregir.");
            if (fechaHora == null || fechaHora.Value.Date != marcacion.FechaHora.Date)
                return Resultado<Novedad>.Error("La hora correcta debe ser del mismo día de la marcación.");
            novedad.IdMarcacion = marcacion.Id;
            novedad.FechaHoraPropuesta = fechaHora.Value;
        }
        else if (tipo == Omitida)
        {
            if (!ControlAsistencia.Secuencia.Contains(tipoMarcacion))
                return Resultado<Novedad>.Error("Selecciona qué marcación se omitió.");
            if (fechaHora == null || fechaHora.Value > DateTime.Now)
                return Resultado<Novedad>.Error("Indica la fecha y hora de la marcación omitida (no puede ser futura).");
            if (ObraDelDia(idPersonal, fechaHora.Value) == null)
                return Resultado<Novedad>.Error("La persona no tenía una obra asignada ese día.");
            novedad.TipoMarcacion = tipoMarcacion!;
            novedad.FechaHoraPropuesta = fechaHora.Value;
        }
        else if (tipo != "Novedad") return Resultado<Novedad>.Error("Tipo de solicitud no válido.");

        novedad.Id = novedades.SiguienteId("NOV");
        novedades.Agregar(novedad);
        return Resultado<Novedad>.Ok(tipo + " enviada. Queda pendiente de aprobación.", novedad);
    }

    /// <summary>Aprueba o rechaza. En correcciones y marcaciones omitidas la observación es obligatoria.</summary>
    public Resultado<Novedad> Decidir(string idNovedad, bool aprobar, string? observacion)
    {
        var novedad = novedades.Buscar(idNovedad);
        if (novedad == null) return Resultado<Novedad>.Error("No se encontró la novedad.");
        if (novedad.Estado != "Pendiente") return Resultado<Novedad>.Error("La novedad ya fue decidida.");
        bool cambiaMarcacion = novedad.Tipo == Correccion || novedad.Tipo == Omitida;
        if (cambiaMarcacion && string.IsNullOrWhiteSpace(observacion))
            return Resultado<Novedad>.Error("Escribe una observación para decidir la " + novedad.Tipo.ToLower() + ".");

        string detalle = "";
        if (aprobar && novedad.Tipo == Correccion)
        {
            var marcacion = marcaciones.Buscar(novedad.IdMarcacion);
            if (marcacion == null) return Resultado<Novedad>.Error("La marcación ya no existe.");
            var anterior = marcacion.FechaHora;
            marcacion.FechaHora = novedad.FechaHoraPropuesta;
            marcacion.Observacion = $"Corregida con {novedad.Id}: antes {anterior:HH:mm}. {observacion!.Trim()}";
            marcaciones.Actualizar(marcacion);
            detalle = $" La {marcacion.Tipo.ToLower()} {marcacion.Id} pasó de {anterior:HH:mm} a {marcacion.FechaHora:HH:mm}.";
        }
        else if (aprobar && novedad.Tipo == Omitida)
        {
            var fecha = novedad.FechaHoraPropuesta;
            if (marcaciones.Filtrar(m => m.IdPersonal == novedad.IdPersonal && m.FechaHora.Date == fecha.Date && m.Tipo == novedad.TipoMarcacion).Any())
                return Resultado<Novedad>.Error("Ese día ya tiene la marcación de " + novedad.TipoMarcacion.ToLower() + ".");
            var obra = ObraDelDia(novedad.IdPersonal, fecha);
            if (obra == null) return Resultado<Novedad>.Error("La persona no tenía una obra asignada ese día.");
            var marcacion = new MarcacionAsistencia
            {
                Id = marcaciones.SiguienteId("MAR"),
                IdPersonal = novedad.IdPersonal,
                IdObra = obra,
                Tipo = novedad.TipoMarcacion,
                FechaHora = fecha,
                Modalidad = "Corrección",
                Puntos = 0,                                    // una marcación agregada no suma puntos
                Observacion = $"Agregada con {novedad.Id}. {observacion!.Trim()}"
            };
            marcaciones.Agregar(marcacion);
            detalle = $" Se agregó la marcación {marcacion.Id} ({marcacion.Tipo}, {fecha:dd/MM/yyyy HH:mm}).";
        }

        novedad.Estado = aprobar ? "Aprobada" : "Rechazada";
        novedad.Observacion = observacion?.Trim() ?? "";
        novedades.Actualizar(novedad);
        return Resultado<Novedad>.Ok("Novedad " + novedad.Estado.ToLower() + "." + detalle, novedad);
    }

    // Obra en la que estaba asignada la persona en esa fecha (vigente o ya retirada).
    private string? ObraDelDia(string idPersonal, DateTime fecha) =>
        asignaciones.Filtrar(a => a.IdPersonal == idPersonal && a.FechaInicio.Date <= fecha.Date
                                  && (a.Estado == "Vigente" || a.FechaRetiro.Date >= fecha.Date))
                    .Select(a => a.IdObra).FirstOrDefault();
}
