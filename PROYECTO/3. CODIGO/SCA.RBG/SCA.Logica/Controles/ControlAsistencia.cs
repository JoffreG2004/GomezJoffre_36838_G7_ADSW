using SCA.Datos.Entidades;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Registro de asistencia en sus tres modalidades: QR, ubicación y Supervisor.
/// Valida el QR, el estado de la persona, su obra vigente y el orden de las marcaciones.
/// Cada marcación válida suma puntos. Al terminar cada check-in avisa a los suscritos.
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
    public const int RadioPermitido = 200;                 // metros alrededor de la obra para marcar por ubicación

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

    // Suscripción a los avisos de check-in
    public void Suscribir(IObservadorCheckIn observador) => observadores.Add(observador);
    public void Desuscribir(IObservadorCheckIn observador) => observadores.Remove(observador);
    public void Notificar(EventoCheckIn evento)
    {
        foreach (var observador in observadores.ToList()) observador.Actualizar(evento);
    }

    // ---------------- Las tres modalidades de marcación del SRS ----------------

    /// <summary>Modalidad 1: el Supervisor escanea el QR del colaborador.</summary>
    public Resultado<MarcacionAsistencia> RegistrarConQR(string token)
    {
        var qr = codigos.Filtrar(c => c.Token == token?.Trim()).FirstOrDefault();
        Resultado<MarcacionAsistencia> resultado =
            qr == null ? Resultado<MarcacionAsistencia>.Error("El código QR no existe.")
            : qr.Estado != "Activo" ? Resultado<MarcacionAsistencia>.Error("El código QR está inactivo.")
            : Procesar(qr.IdPersonal, "QR");
        return Avisar(resultado, qr?.IdPersonal);
    }

    /// <summary>Modalidad 2: el colaborador marca desde su celular y se revisa que esté dentro de la obra.</summary>
    public Resultado<MarcacionAsistencia> RegistrarPorUbicacion(string idPersonal, double latitud, double longitud)
    {
        var obra = ObraVigente(idPersonal);
        Resultado<MarcacionAsistencia> resultado;
        if (obra != null && obra.Latitud == 0 && obra.Longitud == 0)
            resultado = Resultado<MarcacionAsistencia>.Error("La obra " + obra.Nombre + " todavía no tiene ubicación registrada.");
        else if (obra != null && DistanciaEnMetros(latitud, longitud, obra.Latitud, obra.Longitud) > RadioPermitido)
            resultado = Resultado<MarcacionAsistencia>.Error(
                $"Estás a {DistanciaEnMetros(latitud, longitud, obra.Latitud, obra.Longitud):0} m de la obra. Debes estar a menos de {RadioPermitido} m.");
        else
            resultado = Procesar(idPersonal, "Ubicación");
        return Avisar(resultado, idPersonal);
    }

    /// <summary>Modalidad 3: el Supervisor registra la marcación de un colaborador de su misma obra (por ejemplo, si olvidó su QR).</summary>
    public Resultado<MarcacionAsistencia> RegistrarPorSupervisor(string idSupervisor, string idColaborador)
    {
        var supervisor = personal.Buscar(idSupervisor);
        var obraSupervisor = ObraVigente(idSupervisor);
        Resultado<MarcacionAsistencia> resultado =
            supervisor == null || supervisor.TipoPersonal != "Supervisor" || supervisor.Estado != "Activo"
                ? Resultado<MarcacionAsistencia>.Error("Solo un Supervisor activo puede registrar asistencia por otra persona.")
            : obraSupervisor == null || ObraVigente(idColaborador)?.Id != obraSupervisor.Id
                ? Resultado<MarcacionAsistencia>.Error("El colaborador no trabaja en la obra del Supervisor.")
            : Procesar(idColaborador, "Supervisor");
        return Avisar(resultado, idColaborador);
    }

    // ---------------- Pasos comunes ----------------

    // Avisa a los observadores cómo terminó el check-in (Observer).
    private Resultado<MarcacionAsistencia> Avisar(Resultado<MarcacionAsistencia> resultado, string? idPersonal)
    {
        Notificar(new EventoCheckIn(
            Interlocked.Increment(ref numeroCheckIn),
            idPersonal,
            resultado.Exito ? EventoCheckIn.Registrado : EventoCheckIn.NoRegistrado,
            resultado.Mensaje,
            resultado.Dato,
            DateTime.Now));
        return resultado;
    }

    private Obra? ObraVigente(string idPersonal)
    {
        var asignacion = asignaciones.Filtrar(a => a.IdPersonal == idPersonal && a.Estado == "Vigente").FirstOrDefault();
        var obra = asignacion == null ? null : obras.Buscar(asignacion.IdObra);
        return obra?.Estado == "Activa" ? obra : null;
    }

    // Validaciones comunes a las tres modalidades y guardado de la marcación.
    private Resultado<MarcacionAsistencia> Procesar(string idPersonal, string modalidad)
    {
        // 1. La persona debe estar activa
        var persona = personal.Buscar(idPersonal);
        if (persona == null || persona.Estado != "Activo")
            return Resultado<MarcacionAsistencia>.Error("El colaborador está inactivo.");

        // 2. Debe tener una obra vigente
        var obra = ObraVigente(persona.Id);
        if (obra == null)
            return Resultado<MarcacionAsistencia>.Error(persona.Nombres + " no tiene una obra vigente.");

        // 3. Las marcaciones van en orden y son máximo 4 por día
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
            Puntos = CalcularPuntos(hoy.Count, ahora, ControlObras.HoraDelDia(obra, ahora))
        };
        marcaciones.Agregar(marcacion);
        return Resultado<MarcacionAsistencia>.Ok($"{marcacion.Tipo} aprobada para {persona.Nombres} ({modalidad}).", marcacion);
    }

    // Distancia entre dos puntos GPS con la fórmula de Haversine (radio de la Tierra: 6 371 km).
    public static double DistanciaEnMetros(double lat1, double lon1, double lat2, double lon2)
    {
        double Rad(double g) => g * Math.PI / 180;
        double dLat = Rad(lat2 - lat1), dLon = Rad(lon2 - lon1);
        double a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    // Entrada puntual: 15 puntos, entrada tarde: 5, descansos: 5, salida que cierra la jornada: 15.
    private static int CalcularPuntos(int posicion, DateTime hora, string horaEntrada)
    {
        if (posicion == 0)
            return TimeOnly.FromDateTime(hora) <= TimeOnly.Parse(horaEntrada).AddMinutes(5) ? 15 : 5;
        return posicion == 3 ? 15 : 5;
    }
}
