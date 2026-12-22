using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Lectura puntual de ubicación que envía el navegador en el momento de marcar.</summary>
public record Ubicacion(double Latitud, double Longitud, double Precision, int SegundosAntiguedad);

/// <summary>
/// Datos del envío. El Id lo genera el dispositivo y evita guardar dos veces la misma marcación.
/// Captura y VersionDatos solo llegan cuando se marcó sin conexión y se sincroniza después.
/// </summary>
public record Envio(string? Id = null, DateTime? Captura = null, DateTime? VersionDatos = null)
{
    public bool SinConexion => Captura != null;
}

/// <summary>Lo que la persona ve antes de marcar: su obra, su jornada y la siguiente marcación válida.</summary>
public record SituacionMarcacion(string IdObra, string Obra, string Modalidad, Turno? Turno, Jornada? Jornada, string? Siguiente, string Aviso, List<MarcacionAsistencia> Marcas);

// Datos que el dispositivo guarda cifrados para poder marcar sin conexión (RNF-05). No llevan documentos ni teléfonos.
// Del QR solo va su huella SHA-256: sirve para reconocerlo, pero no para fabricar otro.
public record ObraLocal(string Id, string Nombre, double Latitud, double Longitud, double Radio, string? Siguiente, string Aviso);
public record PersonaLocal(string IdObra, string HuellaQR, string Nombre, string Estado);
public record DatosLocales(string IdCuenta, string Titular, string Modalidad, string Version, List<ObraLocal> Obras, List<PersonaLocal> Personas);

/// <summary>
/// CU-01 Registrar Asistencia. Registra las cuatro marcaciones en sus tres modalidades: QR por Supervisor (RF-01.05),
/// enlace personal (RF-01.06) y cuenta del Supervisor (RF-01.07). La fecha y hora siempre la pone el sistema.
/// OBSERVER - Sujeto: al terminar cada check-in avisa a los suscritos.
/// </summary>
public class ControlAsistencia : ISujetoCheckIn
{
    public const double PrecisionMaxima = 50;           // metros
    public const int AntiguedadMaxima = 30;             // segundos
    private const int SegundosDuplicado = 30;           // dos lecturas seguidas de la misma persona son un duplicado
    public const int HorasSinConexion = 4;              // antigüedad máxima de los datos para marcar sin conexión (RNF-05)

    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;
    private readonly List<IObservadorCheckIn> observadores = new();
    private int numeroCheckIn = 0;

    public ControlAsistencia(Almacen datos, ReglasObra reglas, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
    }

    // ---------------- Observer: suscripción y avisos ----------------
    public void Suscribir(IObservadorCheckIn observador) => observadores.Add(observador);
    public void Desuscribir(IObservadorCheckIn observador) => observadores.Remove(observador);
    public void Notificar(EventoCheckIn evento)
    {
        foreach (var observador in observadores.ToList()) observador.Actualizar(evento);
    }

    // ---------------- Las tres modalidades ----------------

    /// <summary>RF-01.05: el Supervisor escanea el QR de un Colaborador de la obra que tiene asignada.</summary>
    public Resultado<MarcacionAsistencia> MarcarConQR(Actor actor, string idObra, string? token, Envio envio)
    {
        const string accion = Permisos.ProcesarQR;
        if (bitacora.SinPermiso<MarcacionAsistencia>(actor, accion) is { } error) return error;
        string t = Validar.Limpiar(token);
        lock (datos.Candado)
        {
            if (YaRegistrada(actor, envio) is { } repetida) return repetida;
            var qr = Regex.IsMatch(t, "^RBG-SCA-[0-9a-f]{32}$") ? datos.CodigosQR.Filtrar(c => c.Token == t).FirstOrDefault() : null;
            var persona = datos.Personal.Buscar(qr?.IdPersonal);
            var momento = envio.Captura ?? Reloj.Ahora;

            string? causa = RevisarEnvio(envio)
                ?? (!reglas.VigentesDe(actor.IdPersonal, momento).Any(a => a.IdObra == idObra) ? "Obra no autorizada: no tienes una asignación vigente en esta obra."
                : qr == null ? "Código no válido: no es un código QR de RBG. Pide al Colaborador su QR vigente."
                : !ActivoEn(qr, momento) ? "QR inactivo: este código fue desactivado o reemplazado. El Colaborador debe presentar su QR vigente."
                : persona is not { TipoPersonal: Catalogos.Colaborador } ? "Código no válido: el QR solo se usa para Colaboradores."
                : null);
            return Terminar(actor, accion, persona?.Id ?? "", idObra, causa, () =>
                Registrar(actor, persona!, idObra, Catalogos.ModalidadQR, null, momento, envio));
        }
    }

    /// <summary>RF-01.06: el Colaborador marca con su enlace personal. La identidad sale de su cuenta, no de la pantalla.</summary>
    public Resultado<MarcacionAsistencia> MarcarPorEnlace(Actor actor, Ubicacion? ubicacion, Envio envio) =>
        MarcarPropia(actor, Permisos.MarcarEnlace, Catalogos.Colaborador, Catalogos.ModalidadEnlace, null, ubicacion, envio);

    /// <summary>RF-01.07: el Supervisor registra su propia asistencia desde su cuenta, en una de sus obras vigentes.</summary>
    public Resultado<MarcacionAsistencia> MarcarSupervisor(Actor actor, string idObra, Ubicacion? ubicacion, Envio envio) =>
        MarcarPropia(actor, Permisos.MarcarSupervisor, Catalogos.Supervisor, Catalogos.ModalidadSupervisor, idObra, ubicacion, envio);

    private Resultado<MarcacionAsistencia> MarcarPropia(Actor actor, string permiso, string tipoPersonal, string modalidad, string? idObra, Ubicacion? ubicacion, Envio envio)
    {
        if (bitacora.SinPermiso<MarcacionAsistencia>(actor, permiso) is { } error) return error;
        lock (datos.Candado)
        {
            if (YaRegistrada(actor, envio) is { } repetida) return repetida;
            var momento = envio.Captura ?? Reloj.Ahora;
            var persona = datos.Personal.Buscar(actor.IdPersonal);
            var asignacion = reglas.VigentesDe(actor.IdPersonal, momento).FirstOrDefault(a => idObra == null || a.IdObra == idObra);
            string obra = asignacion?.IdObra ?? idObra ?? "";

            string? causa = RevisarEnvio(envio)
                ?? (persona == null || persona.TipoPersonal != tipoPersonal ? $"Tu cuenta no está vinculada con un {tipoPersonal}."
                : asignacion == null ? "No tienes una asignación vigente en una obra Activa. Comunícate con el Jefe de Logística."
                : modalidad == Catalogos.ModalidadEnlace && reglas.ModalidadColaboradores(obra, momento) == Catalogos.ModalidadQR
                    ? "Tu obra tiene un Supervisor asignado: la modalidad que corresponde es QR. Presenta tu código QR al Supervisor."
                : RevisarUbicacion(ubicacion, reglas.Configuracion(obra, momento)));
            return Terminar(actor, permiso, actor.IdPersonal, obra, causa, () =>
                Registrar(actor, persona!, obra, modalidad, ubicacion, momento, envio));
        }
    }

    // ---------------- Revisiones ----------------

    private static bool ActivoEn(CodigoQR qr, DateTime momento) =>
        qr.FechaGeneracion <= momento && (qr.Estado == "Activo" || qr.FechaDesactivacion > momento);

    /// <summary>Si el dispositivo reenvía una marcación ya guardada, se devuelve la misma: no se crea otra.</summary>
    private Resultado<MarcacionAsistencia>? YaRegistrada(Actor actor, Envio envio) =>
        datos.Marcaciones.Buscar(envio.Id) is not { } m ? null
        : m.IdResponsable == actor.IdCuenta ? Resultado<MarcacionAsistencia>.Ok("Esta marcación ya estaba registrada.", m)
        : Resultado<MarcacionAsistencia>.Error("El identificador de la marcación no es válido. Vuelve a marcar.");

    private static string? RevisarEnvio(Envio envio)
    {
        if (envio.Id != null && !Guid.TryParse(envio.Id, out _)) return "El identificador de la marcación no es válido. Vuelve a marcar.";
        if (envio.Captura is not { } captura) return null;
        if (envio.Id == null) return "La marcación sin conexión no tiene identificador.";
        if (captura > Reloj.Ahora.AddMinutes(1)) return "La hora de captura es posterior a la hora del sistema. Revisa la hora del dispositivo.";
        if (envio.VersionDatos is not { } version || version > captura || captura - version > TimeSpan.FromHours(HorasSinConexion))
            return $"Los datos guardados en el dispositivo tenían más de {HorasSinConexion} horas. Solicita una corrección para esta marcación.";
        return null;
    }

    /// <summary>La lectura debe ser reciente, precisa y estar dentro del radio de la obra (RNF-22).</summary>
    public static string? RevisarUbicacion(Ubicacion? u, ConfiguracionObra obra)
    {
        if (u == null) return "Permiso denegado: activa el permiso de ubicación en el navegador y vuelve a intentar.";
        if (double.IsNaN(u.Latitud) || double.IsNaN(u.Longitud) || Math.Abs(u.Latitud) > 90 || Math.Abs(u.Longitud) > 180) return "La ubicación recibida no es válida. Vuelve a intentar.";
        if (u.SegundosAntiguedad is < 0 or > AntiguedadMaxima) return $"La lectura de ubicación es antigua (máximo {AntiguedadMaxima} segundos). Vuelve a intentar.";
        if (double.IsNaN(u.Precision) || u.Precision < 0 || u.Precision > PrecisionMaxima)
            return $"Precisión mayor a {PrecisionMaxima:0} m: la lectura fue de {u.Precision:0} m. Sal a un lugar abierto y vuelve a intentar.";
        double distancia = Distancia(u.Latitud, u.Longitud, obra.Latitud, obra.Longitud);
        return distancia <= obra.Radio ? null : $"Fuera del radio: estás a {distancia:0} m de la obra y el máximo es {obra.Radio:0.##} m. Acércate y vuelve a intentar.";
    }

    /// <summary>Distancia en metros entre dos puntos con la fórmula de Haversine (radio de la Tierra: 6 371 km).</summary>
    public static double Distancia(double lat1, double lon1, double lat2, double lon2)
    {
        double Rad(double g) => g * Math.PI / 180;
        double dLat = Rad(lat2 - lat1), dLon = Rad(lon2 - lon1);
        double a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    // ---------------- Secuencia y registro ----------------

    /// <summary>
    /// Siguiente marcación válida según el estado de la jornada. Si faltó marcar el descanso y ya pasó la mitad del
    /// segundo periodo de trabajo, se espera la Salida final: así se conserva y la jornada queda Cerrada incompleta (RF-01.04).
    /// </summary>
    private static string Siguiente(Jornada? j, Turno t, DateTime momento)
    {
        if (j == null) return Catalogos.Entrada;
        if (j.Estado == Catalogos.Reanudada) return Catalogos.SalidaFinal;
        if (momento >= t.RegresoDescanso + (t.Fin - t.RegresoDescanso) / 2) return Catalogos.SalidaFinal;
        return j.Estado == Catalogos.EnCurso ? Catalogos.SalidaDescanso : Catalogos.RegresoDescanso;
    }

    // Busca la jornada abierta o el turno para una Entrada. Devuelve la causa si no se puede marcar.
    private string? Ubicar(string idPersonal, string idObra, DateTime momento, out Jornada? jornada, out Turno? turno)
    {
        turno = null;
        jornada = reglas.Abiertas(j => j.IdPersonal == idPersonal).FirstOrDefault();
        if (jornada != null)
        {
            turno = reglas.TurnoDe(jornada);
            if (jornada.IdObra != idObra) return $"Hay otra jornada abierta del {ReglasObra.Fecha(jornada.Fecha)} en {reglas.NombreObra(jornada.IdObra)}. Debe cerrarse antes de marcar aquí.";
            if (momento > turno.Fin.AddHours(ReglasObra.HorasDespues))
                return $"La jornada del {ReglasObra.Fecha(jornada.Fecha)} sigue abierta porque falta su salida. Solicita incorporar la marcación en Novedades.";
            return null;
        }
        turno = reglas.TurnoPara(idObra, momento);
        // Si el turno en curso ya se completó, otra lectura no abre el turno siguiente antes de hora
        var terminado = new[] { -1, 0 }.SelectMany(d => reglas.Turnos(idObra, momento.Date.AddDays(d))).FirstOrDefault(t => momento >= t.Inicio && momento < t.Fin && Existe(t));
        if (terminado != null) turno = terminado;
        if (turno == null) return "La obra no tiene un horario vigente a esta hora.";
        return Existe(turno) ? $"Marcación duplicada: la jornada del {ReglasObra.Fecha(turno.Fecha)} ya está cerrada." : null;

        bool Existe(Turno t) => datos.Jornadas.Filtrar(j => j.IdPersonal == idPersonal && j.IdObra == idObra && j.Fecha == t.Fecha
            && datos.Horarios.Buscar(j.IdVersionHorario)?.IdHorario == t.Horario.IdHorario).Count > 0;
    }

    private Resultado<MarcacionAsistencia> Registrar(Actor actor, PersonalObra persona, string idObra, string modalidad, Ubicacion? ubicacion, DateTime momento, Envio envio)
    {
        if (persona.Estado != "Activo") return Resultado<MarcacionAsistencia>.Error($"{persona.TipoPersonal} inactivo: no puede registrar asistencia.");
        var asignacion = reglas.VigentesDe(persona.Id, momento).FirstOrDefault(a => a.IdObra == idObra);
        if (asignacion == null) return Resultado<MarcacionAsistencia>.Error("Colaborador no asignado a la obra: no tiene una asignación vigente aquí.");

        var ultima = datos.Marcaciones.Filtrar(m => m.IdPersonal == persona.Id && m.Estado != "Ajustada").OrderBy(m => m.FechaHora).LastOrDefault();
        if (ultima != null && momento < ultima.FechaHora) return Resultado<MarcacionAsistencia>.Error($"Fuera de secuencia: ya existe una marcación posterior ({ultima.Tipo}, {ultima.FechaHora:HH:mm}).");
        if (ultima != null && (momento - ultima.FechaHora).TotalSeconds < SegundosDuplicado)
            return Resultado<MarcacionAsistencia>.Error($"Marcación duplicada: {ultima.Tipo} se registró hace {(momento - ultima.FechaHora).TotalSeconds:0} segundos.");

        if (Ubicar(persona.Id, idObra, momento, out var jornada, out var turno) is { } causa) return Resultado<MarcacionAsistencia>.Error(causa);
        string tipo = Siguiente(jornada, turno!, momento);

        // La Entrada abre la jornada y guarda las versiones de horario y perímetro que se aplican
        bool nueva = jornada == null;
        jornada ??= new Jornada
        {
            Id = Servicio<Jornada>.NuevoId(), IdPersonal = persona.Id, IdObra = idObra, IdAsignacion = asignacion.Id, Fecha = turno!.Fecha,
            IdVersionHorario = turno.Horario.Id, IdConfiguracion = reglas.Configuracion(idObra, momento).Id
        };
        var marcacion = new MarcacionAsistencia
        {
            Id = envio.Id ?? Servicio<MarcacionAsistencia>.NuevoId(), IdJornada = jornada.Id, IdPersonal = persona.Id, IdObra = idObra, Tipo = tipo,
            FechaHora = momento, FechaRegistro = Reloj.Ahora, Modalidad = modalidad, IdResponsable = actor.IdCuenta,
            Estado = envio.SinConexion ? "Sincronizada" : "Registrada", Origen = envio.SinConexion ? "Sin conexión" : "En línea",
            ResultadoUbicacion = ubicacion == null ? "" : Catalogos.Validada,
            Latitud = ubicacion == null ? null : Math.Round(ubicacion.Latitud, 6), Longitud = ubicacion == null ? null : Math.Round(ubicacion.Longitud, 6),
            Precision = ubicacion == null ? null : Math.Round(ubicacion.Precision, 2), FechaUbicacion = ubicacion == null ? null : momento.AddSeconds(-ubicacion.SegundosAntiguedad)
        };
        var marcas = reglas.Efectivas(jornada.Id);
        marcas[tipo] = marcacion;
        jornada.Estado = EstadoSegun(marcas);
        CalculoHoras.Aplicar(jornada, turno!, marcas);
        marcacion.Puntos = Puntos(tipo, jornada);

        if (nueva) datos.Jornadas.Agregar(jornada);
        datos.Marcaciones.Agregar(marcacion);
        if (!nueva) datos.Jornadas.Actualizar(jornada);
        return Resultado<MarcacionAsistencia>.Ok(Mensaje(persona, jornada, marcacion), marcacion);
    }

    /// <summary>Estado de la jornada según las marcaciones que tiene.</summary>
    public static string EstadoSegun(Dictionary<string, MarcacionAsistencia> marcas)
    {
        if (marcas.ContainsKey(Catalogos.SalidaFinal)) return marcas.Count == 4 ? Catalogos.Cerrada : Catalogos.Incompleta;
        if (!marcas.ContainsKey(Catalogos.Entrada)) return Catalogos.Incompleta;
        if (marcas.ContainsKey(Catalogos.RegresoDescanso)) return Catalogos.Reanudada;
        return marcas.ContainsKey(Catalogos.SalidaDescanso) ? Catalogos.EnDescanso : Catalogos.EnCurso;
    }

    private static string Mensaje(PersonalObra persona, Jornada j, MarcacionAsistencia m)
    {
        string texto = $"{m.Tipo} {(m.Tipo == Catalogos.RegresoDescanso ? "registrado" : "registrada")} para {persona.NombreCompleto} a las {m.FechaHora:HH:mm}. ";
        return texto + m.Tipo switch
        {
            Catalogos.Entrada => j.MinutosAtraso == 0 ? "Sin atraso." : $"Atraso: {j.MinutosAtraso} min; descuento: {j.DescuentoAtraso} min.",
            Catalogos.SalidaDescanso => j.SalidaDescansoAnticipada == 0 ? "Jornada en descanso." : $"Jornada en descanso. Salió {j.SalidaDescansoAnticipada} min antes de lo configurado.",
            Catalogos.RegresoDescanso => j.RegresoTardio == 0 ? "Jornada reanudada." : $"Jornada reanudada. Regresó {j.RegresoTardio} min tarde.",
            _ when j.Estado == Catalogos.Incompleta => "Faltan marcaciones: la jornada quedó Cerrada incompleta y no genera horas hasta una corrección aprobada.",
            _ => $"Jornada cerrada: {ReglasObra.Horas(j.MinutosNomina ?? 0)} horas." + (j.MinutosFueraHorario > 0 ? $" {j.MinutosFueraHorario} min fuera del horario esperan aprobación." : "")
        };
    }

    // Parte gamificada: entrada sin descuento 15 puntos (con descuento, 5), descansos 5 y salida que completa la jornada 15
    private static int Puntos(string tipo, Jornada j) => tipo switch
    {
        Catalogos.Entrada => j.DescuentoAtraso == 0 ? 15 : 5,
        Catalogos.SalidaFinal => j.Estado == Catalogos.Cerrada ? 15 : 5,
        _ => 5
    };

    // Paso común: registra o rechaza, deja el evento en la bitácora y avisa a los observadores
    private Resultado<MarcacionAsistencia> Terminar(Actor actor, string accion, string idPersonal, string idObra, string? causa, Func<Resultado<MarcacionAsistencia>> registrar)
    {
        var resultado = causa == null ? registrar() : Resultado<MarcacionAsistencia>.Error(causa);
        string titular = idPersonal == "" ? "Sin identificar" : datos.NombreDe(idPersonal);
        string obra = datos.Obras.Buscar(idObra) == null ? "sin obra" : reglas.NombreObra(idObra);
        if (resultado.Dato is { } m)
        {
            var j = datos.Jornadas.Buscar(m.IdJornada)!;
            bitacora.Registrar(actor, accion, titular,
                $"Obra: {obra}. Marcación {m.Id}. Horario versión {datos.Horarios.Buscar(j.IdVersionHorario)?.Version}, configuración versión {datos.Configuraciones.Buscar(j.IdConfiguracion)?.Version}. {m.Origen}.",
                new[] { new Cambio(m.Tipo, "Sin registro", Reloj.Iso(m.FechaHora)) });
        }
        else bitacora.Registrar(actor, accion, titular, $"Obra: {obra}. {resultado.Mensaje}", null, ControlBitacora.Rechazado);

        Notificar(new EventoCheckIn(Interlocked.Increment(ref numeroCheckIn), idPersonal, idObra,
            resultado.Exito ? EventoCheckIn.Registrado : EventoCheckIn.NoRegistrado, resultado.Mensaje, resultado.Dato?.Tipo ?? "", resultado.Dato?.Modalidad ?? "", Reloj.Ahora));
        return resultado;
    }

    // ---------------- Lo que muestra la pantalla antes de marcar ----------------

    /// <summary>Situación de la persona en cada obra donde tiene una asignación vigente. La pantalla muestra solo la siguiente marcación (RNF-27).</summary>
    public List<SituacionMarcacion> Situacion(Actor actor)
    {
        var ahora = Reloj.Ahora;
        return reglas.VigentesDe(actor.IdPersonal, ahora).Select(a =>
        {
            string modalidad = actor.TipoTitular == Catalogos.Supervisor ? Catalogos.ModalidadSupervisor : reglas.ModalidadColaboradores(a.IdObra, ahora);
            string? causa = Ubicar(actor.IdPersonal, a.IdObra, ahora, out var jornada, out var turno);
            if (jornada?.IdObra != a.IdObra) jornada = null;
            jornada ??= turno == null ? null : datos.Jornadas.Filtrar(j => j.IdPersonal == actor.IdPersonal && j.IdObra == a.IdObra && j.Fecha == turno.Fecha && j.IdVersionHorario == turno.Horario.Id).FirstOrDefault();
            var marcas = jornada == null ? new() : reglas.Efectivas(jornada.Id).Values.OrderBy(m => m.FechaHora).ToList();
            return new SituacionMarcacion(a.IdObra, reglas.NombreObra(a.IdObra), modalidad, turno, jornada,
                causa == null ? Siguiente(jornada, turno!, ahora) : null, causa ?? "", marcas);
        }).ToList();
    }

    /// <summary>Datos mínimos para marcar sin conexión. El servidor vuelve a revisar todo al sincronizar.</summary>
    public DatosLocales ParaSinConexion(Actor actor)
    {
        var ahora = Reloj.Ahora;
        bool supervisor = actor.Puede(Permisos.MarcarSupervisor);
        // El Colaborador con Supervisor vigente no marca por enlace: su obra no se guarda en el dispositivo
        var obras = Situacion(actor).Where(s => supervisor || s.Modalidad == Catalogos.ModalidadEnlace).Select(s =>
        {
            var c = reglas.Configuracion(s.IdObra, ahora);
            return new ObraLocal(s.IdObra, s.Obra, c.Latitud, c.Longitud, c.Radio, s.Siguiente, s.Aviso);
        }).ToList();
        var personas = !actor.Puede(Permisos.ProcesarQR) ? new() : obras.SelectMany(o =>
            datos.Asignaciones.Filtrar(a => a.IdObra == o.Id && ReglasObra.VigenteEn(a, ahora) && !reglas.EsSupervisor(a.IdPersonal))
                .SelectMany(a => datos.CodigosQR.Filtrar(q => q.IdPersonal == a.IdPersonal)
                    .Select(q => new PersonaLocal(o.Id, Huella(q.Token), datos.NombreDe(a.IdPersonal), q.Estado)))).ToList();
        return new DatosLocales(actor.IdCuenta, datos.NombreDe(actor.IdPersonal), supervisor ? Catalogos.ModalidadSupervisor : Catalogos.ModalidadEnlace, Reloj.Iso(ahora), obras, personas);
    }

    private static string Huella(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
