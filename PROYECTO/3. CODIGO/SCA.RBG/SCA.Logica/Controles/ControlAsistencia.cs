using SCA.Datos.Entidades;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// CU-01 Registrar asistencia con el QR del colaborador.
/// Valida el QR, el estado de la persona, su obra vigente y el orden de las marcaciones.
/// Cada marcación válida suma puntos (parte gamificada).
/// OBSERVER - Concrete Subject: al terminar cada check-in avisa a sus observadores
/// si quedó "Registrado" o "No registrado".
/// </summary>
public class ControlAsistencia : ISujetoCheckIn
{
    public static readonly string[] Secuencia = { "Entrada", "Inicio de descanso", "Fin de descanso", "Salida" };

    private readonly Servicio<CodigoQR> codigos;
    private readonly Servicio<PersonalObra> personal;
    private readonly Servicio<AsignacionObra> asignaciones;
    private readonly Servicio<Obra> obras;
    private readonly Servicio<MarcacionAsistencia> marcaciones;
    private readonly List<IObservadorCheckIn> observadores = new();
    private int numeroCheckIn = 0;

    public ControlAsistencia(Servicio<CodigoQR> codigos, Servicio<PersonalObra> personal,
        Servicio<AsignacionObra> asignaciones, Servicio<Obra> obras, Servicio<MarcacionAsistencia> marcaciones)
    {
        this.codigos = codigos;
        this.personal = personal;
        this.asignaciones = asignaciones;
        this.obras = obras;
        this.marcaciones = marcaciones;
    }

    public List<MarcacionAsistencia> MarcacionesDeHoy(string idPersonal) =>
        marcaciones.Filtrar(m => m.IdPersonal == idPersonal && m.FechaHora.Date == DateTime.Today)
                   .OrderBy(m => m.FechaHora).ToList();

    // ---------------- OBSERVER: Subject ----------------
    public void Suscribir(IObservadorCheckIn observador) => observadores.Add(observador);
    public void Desuscribir(IObservadorCheckIn observador) => observadores.Remove(observador);
    public void Notificar(EventoCheckIn evento)
    {
        foreach (var observador in observadores.ToList()) observador.Actualizar(evento);
    }

    /// <summary>Registra el check-in y avisa a los observadores cómo terminó.</summary>
    public Resultado<MarcacionAsistencia> RegistrarConQR(string token, string modalidad = "QR")
    {
        var resultado = Procesar(token, modalidad);
        string? idPersonal = resultado.Dato?.IdPersonal
                             ?? codigos.Filtrar(c => c.Token == token?.Trim()).FirstOrDefault()?.IdPersonal;
        Notificar(new EventoCheckIn(
            Interlocked.Increment(ref numeroCheckIn),
            idPersonal,
            resultado.Exito ? EventoCheckIn.Registrado : EventoCheckIn.NoRegistrado,
            resultado.Mensaje,
            resultado.Dato,
            DateTime.Now));
        return resultado;
    }

    private Resultado<MarcacionAsistencia> Procesar(string token, string modalidad)
    {
        // 1. El QR debe existir y estar activo
        var qr = codigos.Filtrar(c => c.Token == token?.Trim()).FirstOrDefault();
        if (qr == null) return Resultado<MarcacionAsistencia>.Error("El código QR no existe.");
        if (qr.Estado != "Activo") return Resultado<MarcacionAsistencia>.Error("El código QR está inactivo.");

        // 2. La persona debe estar activa
        var persona = personal.Buscar(qr.IdPersonal);
        if (persona == null || persona.Estado != "Activo")
            return Resultado<MarcacionAsistencia>.Error("El colaborador está inactivo.");

        // 3. Debe tener una obra vigente
        var asignacion = asignaciones.Filtrar(a => a.IdPersonal == persona.Id && a.Estado == "Vigente").FirstOrDefault();
        var obra = asignacion == null ? null : obras.Buscar(asignacion.IdObra);
        if (obra == null || obra.Estado != "Activa")
            return Resultado<MarcacionAsistencia>.Error(persona.Nombres + " no tiene una obra vigente.");

        // 4. Las marcaciones van en orden y son máximo 4 por día
        var hoy = MarcacionesDeHoy(persona.Id);
        if (hoy.Count >= Secuencia.Length)
            return Resultado<MarcacionAsistencia>.Error("La jornada de hoy ya tiene sus 4 marcaciones.");

        var ahora = DateTime.Now;
        var marcacion = new MarcacionAsistencia
        {
            Id = marcaciones.SiguienteId("MAR"),
            IdPersonal = persona.Id,
            IdObra = obra.Id,
            Tipo = Secuencia[hoy.Count],
            FechaHora = ahora,
            Modalidad = modalidad,
            Puntos = CalcularPuntos(hoy.Count, ahora, obra.HoraEntrada)
        };
        marcaciones.Agregar(marcacion);
        return Resultado<MarcacionAsistencia>.Ok($"{marcacion.Tipo} aprobada para {persona.Nombres}.", marcacion);
    }

    // Entrada puntual: 15 puntos, entrada tarde: 5, descansos: 5, salida que cierra la jornada: 15.
    private static int CalcularPuntos(int posicion, DateTime hora, string horaEntrada)
    {
        if (posicion == 0)
            return TimeOnly.FromDateTime(hora) <= TimeOnly.Parse(horaEntrada).AddMinutes(5) ? 15 : 5;
        return posicion == 3 ? 15 : 5;
    }
}
