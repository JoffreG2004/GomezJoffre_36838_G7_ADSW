using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Archivos;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Datos del formulario de novedad (RF-07.01) o de corrección (RF-07.02).</summary>
public class DatosNovedad
{
    public string Tipo { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public DateTime? Fecha { get; set; }                  // día de la jornada
    public string? IdJornada { get; set; }
    public string? IdMarcacion { get; set; }
    public string? Justificacion { get; set; }
    // Solo en correcciones
    public string? TipoMarcacion { get; set; }
    public DateTime? FechaHora { get; set; }
    public string? Modalidad { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

/// <summary>Una solicitud con todo lo que el Gerente General necesita para decidir.</summary>
public record DetalleNovedad(Novedad Novedad, string Persona, string Obra, string Reporta, MarcacionAsistencia? Original, List<Evidencia> Evidencias, bool EvidenciasDisponibles, string Decisor);

/// <summary>CU-07 Gestionar Novedades y Correcciones. La marcación original nunca se cambia ni se borra.</summary>
public class ControlNovedades
{
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;
    private readonly ArchivoEvidencias archivos;

    public ControlNovedades(Almacen datos, ReglasObra reglas, ControlBitacora bitacora, ArchivoEvidencias archivos)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
        this.archivos = archivos;
    }

    // ---------------- RF-07.01 Reportar novedad ----------------
    public Resultado<Novedad> Reportar(Actor actor, DatosNovedad d, List<ArchivoSubido> subidos)
    {
        const string accion = Permisos.ReportarNovedad;
        if (bitacora.SinPermiso<Novedad>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var errores = Comunes(d, Catalogos.Novedades.Keys);
            if (errores.Count > 0) return Resultado<Novedad>.Error(errores);
            if (!EnAlcance(actor, d)) return bitacora.Rechazar<Novedad>(actor, accion, datos.NombreDe(d.IdPersonal), "Solo puedes reportar novedades propias o, si eres Supervisor, de los Colaboradores de tu obra en esa fecha.");
            if (!string.IsNullOrEmpty(d.IdMarcacion) && datos.Marcaciones.Buscar(d.IdMarcacion)?.IdPersonal != d.IdPersonal) return Resultado<Novedad>.Error("Marcación relacionada: elige una marcación de esa persona.");

            var repetida = datos.Novedades.Filtrar(n => n.Clase == "Novedad" && n.Estado == "Pendiente" && n.IdPersonal == d.IdPersonal && n.FechaJornada == d.Fecha!.Value.Date && n.Tipo == d.Tipo).FirstOrDefault();
            if (repetida != null) return Resultado<Novedad>.Error($"Ya existe esa novedad Pendiente, reportada el {repetida.FechaRegistro:yyyy-MM-dd HH:mm}: \"{repetida.Justificacion}\". No se creó otra.");

            return Guardar(actor, accion, "Novedad", d, subidos, Catalogos.Novedades[d.Tipo]);
        }
    }

    // ---------------- RF-07.02 Solicitar corrección ----------------
    public Resultado<Novedad> SolicitarCorreccion(Actor actor, DatosNovedad d, List<ArchivoSubido> subidos)
    {
        const string accion = Permisos.SolicitarCorreccion;
        if (bitacora.SinPermiso<Novedad>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var original = datos.Marcaciones.Buscar(d.IdMarcacion);
            if (d.Tipo != Catalogos.Incorporar && original != null)
            {
                // La persona, la obra y la jornada salen de la marcación elegida
                d.IdPersonal = original.IdPersonal; d.IdObra = original.IdObra; d.IdJornada = original.IdJornada; d.TipoMarcacion = original.Tipo;
                d.Fecha = datos.Jornadas.Buscar(original.IdJornada)!.Fecha;
            }
            var errores = Comunes(d, Catalogos.Correcciones.Keys);
            if (d.Tipo != Catalogos.Incorporar && original == null) errores.Add("Marcación: elige la marcación que quieres corregir.");
            if (d.Tipo == Catalogos.Incorporar && !Catalogos.Marcaciones.Contains(d.TipoMarcacion)) errores.Add("Tipo de marcación: elige la marcación omitida.");
            if (d.Tipo is Catalogos.Modificar or Catalogos.Incorporar && d.FechaHora == null) errores.Add("Fecha y hora solicitada: es obligatoria.");
            if (d.Tipo == Catalogos.CorregirModalidad && (!Catalogos.Modalidades.Contains(d.Modalidad) || d.Modalidad == original?.Modalidad)) errores.Add("Modalidad: elige una modalidad distinta de la registrada.");
            if (d.Tipo == Catalogos.CorregirUbicacion && (d.Latitud is null or < -90 or > 90 || d.Longitud is null or < -180 or > 180)) errores.Add("Ubicación: escribe una latitud entre -90 y 90 y una longitud entre -180 y 180.");
            if (errores.Count > 0) return Resultado<Novedad>.Error(errores);

            bool propia = d.IdPersonal == actor.IdPersonal;
            bool qrOmitido = d.Tipo == Catalogos.Incorporar && EnAlcance(actor, d) && !reglas.EsSupervisor(d.IdPersonal);
            if (!propia && !qrOmitido)
                return bitacora.Rechazar<Novedad>(actor, accion, datos.NombreDe(d.IdPersonal), "Solo puedes corregir tu propia asistencia. El Supervisor puede además incorporar una marcación QR omitida de un Colaborador de su obra.");

            var n = Armar(actor, "Corrección", d);
            if (RevisarSecuencia(n) is { } causa) return Resultado<Novedad>.Error(causa);
            var repetida = datos.Novedades.Filtrar(x => x.Clase == "Corrección" && x.Estado == "Pendiente" && x.IdPersonal == n.IdPersonal && x.FechaJornada == n.FechaJornada
                && x.Tipo == n.Tipo && x.TipoMarcacion == n.TipoMarcacion).FirstOrDefault();
            if (repetida != null) return Resultado<Novedad>.Error($"Ya existe esa solicitud Pendiente, registrada el {repetida.FechaRegistro:yyyy-MM-dd HH:mm}: \"{repetida.Justificacion}\". No se creó otra.");

            return Guardar(actor, accion, "Corrección", d, subidos, Catalogos.Correcciones[d.Tipo]);
        }
    }

    private List<string> Comunes(DatosNovedad d, IEnumerable<string> tipos)
    {
        var errores = Validar.Errores(Validar.Catalogo("Tipo", d.Tipo, tipos), Validar.Texto("Justificación", d.Justificacion, 10, 500));
        if (datos.Personal.Buscar(d.IdPersonal) == null) errores.Add("Persona: elige una persona registrada.");
        if (datos.Obras.Buscar(d.IdObra) == null) errores.Add("Obra: elige una obra registrada.");
        if (d.Fecha == null) errores.Add("Fecha: es obligatoria.");
        else if (d.Fecha.Value.Date > Reloj.Hoy) errores.Add("Fecha: no puede ser futura.");
        else if (errores.Count == 0 && !reglas.Asignado(d.IdPersonal, d.IdObra, d.Fecha.Value)) errores.Add("Obra: la persona no estaba asignada a esa obra en esa fecha.");
        return errores;
    }

    /// <summary>Una persona actúa sobre lo suyo. El Supervisor, además, sobre los Colaboradores de la obra que supervisó ese día.</summary>
    private bool EnAlcance(Actor actor, DatosNovedad d) =>
        actor.IdPersonal != "" && (d.IdPersonal == actor.IdPersonal
            || (!reglas.EsSupervisor(d.IdPersonal) && reglas.Superviso(actor.IdPersonal, d.IdObra, d.Fecha!.Value)));

    private Novedad Armar(Actor actor, string clase, DatosNovedad d)
    {
        return new Novedad
        {
            Id = Servicio<Novedad>.NuevoId(), Clase = clase, Tipo = d.Tipo, IdPersonal = d.IdPersonal, IdObra = d.IdObra, FechaJornada = d.Fecha!.Value.Date,
            IdJornada = JornadaPara(d.IdPersonal, d.IdObra, d.Fecha.Value.Date, d.IdJornada, d.TipoMarcacion, d.FechaHora)?.Id ?? "",
            Justificacion = Validar.Limpiar(d.Justificacion), FechaRegistro = Reloj.Ahora, IdResponsable = actor.IdCuenta, IdMarcacion = d.IdMarcacion ?? "",
            TipoMarcacion = clase == "Corrección" ? d.TipoMarcacion ?? "" : "",
            FechaHoraPropuesta = d.Tipo is Catalogos.Modificar or Catalogos.Incorporar ? d.FechaHora : null,
            ModalidadPropuesta = d.Tipo == Catalogos.CorregirModalidad ? d.Modalidad! : "",
            LatitudPropuesta = d.Tipo == Catalogos.CorregirUbicacion ? d.Latitud : null, LongitudPropuesta = d.Tipo == Catalogos.CorregirUbicacion ? d.Longitud : null
        };
    }

    private Resultado<Novedad> Guardar(Actor actor, string accion, string clase, DatosNovedad d, List<ArchivoSubido> subidos, bool evidenciaObligatoria)
    {
        // Solo se rechazan los archivos que no cumplen; los demás se conservan
        var avisos = new List<string>();
        var validos = new List<ArchivoSubido>();
        foreach (var archivo in subidos)
        {
            string? falla = validos.Count == ArchivoEvidencias.MaximoArchivos ? $"Evidencia {archivo.Nombre}: solo se admiten 3 archivos." : ArchivoEvidencias.Revisar(archivo);
            if (falla == null) validos.Add(archivo); else avisos.Add(falla);
        }
        if (evidenciaObligatoria && validos.Count == 0)
            return Resultado<Novedad>.Error(avisos.Prepend($"Evidencia: {d.Tipo} necesita al menos un archivo PDF, JPG o PNG de hasta 10 MB."));

        var n = Armar(actor, clase, d);
        datos.Novedades.Agregar(n);
        foreach (var archivo in validos)
        {
            var e = new Evidencia { Id = Servicio<Evidencia>.NuevoId(), IdNovedad = n.Id, Nombre = archivo.Nombre.Trim(), TipoMime = archivo.TipoMime, Bytes = archivo.Contenido.Length };
            archivos.Guardar(e, archivo.Contenido);
            datos.Evidencias.Agregar(e);
        }
        bitacora.Registrar(actor, accion, datos.NombreDe(n.IdPersonal), $"{clase} {n.Tipo} del {ReglasObra.Fecha(n.FechaJornada)} en {reglas.NombreObra(n.IdObra)}. Evidencias: {validos.Count}.");
        string mensaje = clase == "Novedad" ? "Novedad registrada. Queda Pendiente de validación del Gerente General." : "Solicitud de corrección registrada. La marcación original no cambia hasta que el Gerente General la apruebe.";
        return Resultado<Novedad>.Ok(string.Join(" ", avisos.Prepend(mensaje)), n);
    }

    // ---------------- Secuencia con el cambio propuesto ----------------

    // Marcaciones que quedarían si se aprueba la corrección
    private (Jornada? Jornada, Turno? Turno, Dictionary<string, MarcacionAsistencia> Marcas) Proponer(Novedad n)
    {
        var jornada = JornadaPara(n.IdPersonal, n.IdObra, n.FechaJornada, n.IdJornada, n.TipoMarcacion, n.FechaHoraPropuesta);
        var turno = jornada != null ? reglas.TurnoDe(jornada)
            : reglas.Turnos(n.IdObra, n.FechaJornada).FirstOrDefault(t => EnRango(n.FechaHoraPropuesta, t));   // ese día no quedó ninguna marcación
        var marcas = jornada == null ? new() : reglas.Efectivas(jornada.Id);
        var actual = marcas.GetValueOrDefault(n.TipoMarcacion);
        marcas[n.TipoMarcacion] = new MarcacionAsistencia
        {
            Tipo = n.TipoMarcacion, FechaHora = n.FechaHoraPropuesta ?? actual?.FechaHora ?? default,
            Modalidad = n.ModalidadPropuesta != "" ? n.ModalidadPropuesta : actual?.Modalidad ?? "",
            ResultadoUbicacion = actual?.ResultadoUbicacion ?? "", Latitud = actual?.Latitud, Longitud = actual?.Longitud, Precision = actual?.Precision, FechaUbicacion = actual?.FechaUbicacion
        };
        return (jornada, turno, marcas);
    }

    /// <summary>
    /// Jornada a la que se refiere la solicitud. Una persona puede tener dos el mismo día (por ejemplo, diurna y nocturna):
    /// si no eligió una, es la que tiene esa marcación programada más cerca de la hora solicitada.
    /// </summary>
    private Jornada? JornadaPara(string idPersonal, string idObra, DateTime fecha, string? idJornada, string? tipoMarcacion, DateTime? hora)
    {
        var delDia = datos.Jornadas.Filtrar(j => j.IdPersonal == idPersonal && j.IdObra == idObra && j.Fecha == fecha);
        if (delDia.FirstOrDefault(j => j.Id == idJornada) is { } elegida) return elegida;
        if (hora == null || string.IsNullOrEmpty(tipoMarcacion)) return delDia.FirstOrDefault();
        return delDia.Where(j => EnRango(hora, reglas.TurnoDe(j))).OrderBy(j => (reglas.TurnoDe(j).HoraDe(tipoMarcacion) - hora.Value).Duration()).FirstOrDefault();
    }

    private static bool EnRango(DateTime? f, Turno t) => f >= t.Inicio.AddHours(-ReglasObra.HorasAntes) && f <= t.Fin.AddHours(ReglasObra.HorasDespues);

    /// <summary>Entrada, Salida al descanso, Regreso y Salida final deben quedar en ese orden y dentro del turno.</summary>
    private string? RevisarSecuencia(Novedad n)
    {
        var (jornada, turno, marcas) = Proponer(n);
        if (turno == null) return "Fecha y hora solicitada: no corresponde a ningún horario de la obra en esa fecha.";
        if (n.Tipo == Catalogos.Incorporar && jornada != null && reglas.Efectivas(jornada.Id).ContainsKey(n.TipoMarcacion)) return $"La jornada ya tiene {n.TipoMarcacion}. Usa Modificar marcación.";
        if (n.FechaHoraPropuesta > Reloj.Ahora) return "Fecha y hora solicitada: no puede ser futura.";
        if (n.FechaHoraPropuesta != null && !EnRango(n.FechaHoraPropuesta, turno)) return "Fecha y hora solicitada: está fuera del horario de esa jornada.";
        var horas = Catalogos.Marcaciones.Where(marcas.ContainsKey).Select(t => marcas[t].FechaHora).ToList();
        for (int i = 1; i < horas.Count; i++)
            if (horas[i] <= horas[i - 1]) return "El cambio rompe la secuencia Entrada, Salida al descanso, Regreso del descanso y Salida final. Corrige la hora.";
        return null;
    }

    // ---------------- RF-07.03 Validar solicitudes ----------------
    public Resultado<Novedad> Decidir(Actor actor, string idNovedad, string? decision, string? observacion)
    {
        const string accion = Permisos.ValidarNovedades;
        if (bitacora.SinPermiso<Novedad>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var n = datos.Novedades.Buscar(idNovedad);
            if (n == null) return Resultado<Novedad>.Error("La solicitud no existe.");
            if (n.Estado != "Pendiente") return Resultado<Novedad>.Error($"La solicitud ya fue {n.Estado.ToLower()} el {n.FechaDecision:yyyy-MM-dd HH:mm}. No se puede decidir otra vez.");
            var errores = Validar.Errores(Validar.Catalogo("Decisión", decision, new[] { "Aprobar", "Rechazar" }), Validar.Texto("Observación", observacion, 5, 500));
            if (errores.Count > 0) return Resultado<Novedad>.Error(errores);

            string persona = datos.NombreDe(n.IdPersonal);
            bool aprobar = decision == "Aprobar", correccion = n.Clase == "Corrección";
            if (aprobar && EvidenciasDe(n.Id).Any(e => archivos.Leer(e) == null))
                return bitacora.Rechazar<Novedad>(actor, accion, persona, "No se puede aprobar: una evidencia no está disponible. La solicitud queda Pendiente para revisión.");
            if (aprobar && correccion && RevisarSecuencia(n) is { } causa) return bitacora.Rechazar<Novedad>(actor, accion, persona, "No se puede aprobar. " + causa);

            var cambios = new List<Cambio> { new("Estado", "Pendiente", aprobar ? "Aprobada" : "Rechazada") };
            if (aprobar && correccion) cambios.AddRange(Ajustar(actor, n));
            n.Estado = aprobar ? "Aprobada" : "Rechazada";
            n.Observacion = Validar.Limpiar(observacion);
            n.FechaDecision = Reloj.Ahora;
            n.IdDecisor = actor.IdCuenta;
            datos.Novedades.Actualizar(n);
            bitacora.Registrar(actor, accion, persona, $"{n.Clase} {n.Tipo} del {ReglasObra.Fecha(n.FechaJornada)}. Observación: {n.Observacion}", cambios);
            return Resultado<Novedad>.Ok(!aprobar ? "Solicitud rechazada. La asistencia no cambió."
                : correccion ? "Corrección aprobada. Se creó el ajuste, se conservó la marcación original y se recalculó la jornada."
                : "Novedad aprobada. Las marcaciones no cambiaron.", n);
        }
    }

    // Agrega la marcación ajustada y recalcula la jornada. La original queda como estaba.
    private List<Cambio> Ajustar(Actor actor, Novedad n)
    {
        var (jornada, turno, marcas) = Proponer(n);
        bool nueva = jornada == null;
        jornada ??= new Jornada
        {
            Id = Servicio<Jornada>.NuevoId(), IdPersonal = n.IdPersonal, IdObra = n.IdObra, Fecha = n.FechaJornada, IdVersionHorario = turno!.Horario.Id,
            IdAsignacion = datos.Asignaciones.Filtrar(a => a.IdPersonal == n.IdPersonal && a.IdObra == n.IdObra && ReglasObra.Cubre(a, n.FechaJornada)).First().Id,
            IdConfiguracion = reglas.Configuracion(n.IdObra, n.FechaJornada).Id
        };
        var original = datos.Marcaciones.Filtrar(m => m.IdJornada == jornada.Id && m.Tipo == n.TipoMarcacion && m.Estado != "Ajustada").FirstOrDefault();
        var antes = nueva ? null : reglas.Efectivas(jornada.Id).GetValueOrDefault(n.TipoMarcacion);
        var ajuste = marcas[n.TipoMarcacion];
        ajuste.Id = Servicio<MarcacionAsistencia>.NuevoId();
        ajuste.IdJornada = jornada.Id; ajuste.IdPersonal = n.IdPersonal; ajuste.IdObra = n.IdObra;
        ajuste.Estado = "Ajustada"; ajuste.Origen = "Corrección"; ajuste.IdResponsable = actor.IdCuenta; ajuste.FechaRegistro = Reloj.Ahora;
        ajuste.IdMarcacionOriginal = original?.Id ?? ""; ajuste.IdNovedad = n.Id;
        if (ajuste.Modalidad == "")
            ajuste.Modalidad = reglas.EsSupervisor(n.IdPersonal) ? Catalogos.ModalidadSupervisor : reglas.ModalidadColaboradores(n.IdObra, n.FechaJornada);
        if (n.LatitudPropuesta != null)
        {
            ajuste.Latitud = Math.Round(n.LatitudPropuesta.Value, 6); ajuste.Longitud = Math.Round(n.LongitudPropuesta!.Value, 6);
            var obra = datos.Configuraciones.Buscar(jornada.IdConfiguracion)!;
            ajuste.ResultadoUbicacion = ControlAsistencia.Distancia(ajuste.Latitud.Value, ajuste.Longitud.Value, obra.Latitud, obra.Longitud) <= obra.Radio ? Catalogos.Validada : Catalogos.FueraRadio;
        }

        int? minutosAntes = jornada.MinutosNomina;
        string estadoAntes = nueva ? "No iniciada" : jornada.Estado;
        jornada.Estado = ControlAsistencia.EstadoSegun(marcas);
        if (nueva && ReglasObra.Abierta(jornada)) jornada.Estado = Catalogos.Incompleta;       // es una jornada pasada: le faltan marcaciones
        CalculoHoras.Aplicar(jornada, turno!, marcas);

        if (nueva) datos.Jornadas.Agregar(jornada);
        datos.Marcaciones.Agregar(ajuste);
        if (!nueva) datos.Jornadas.Actualizar(jornada);
        n.IdJornada = jornada.Id;

        string Describir(MarcacionAsistencia? m) => m == null ? "Sin registro" : $"{Reloj.Iso(m.FechaHora)}, {m.Modalidad}{(m.ResultadoUbicacion == "" ? "" : ", ubicación " + m.ResultadoUbicacion)}";
        return new()
        {
            new(n.TipoMarcacion, Describir(antes), Describir(ajuste)),
            new("Jornada", estadoAntes, jornada.Estado),
            new("Minutos para nómina", minutosAntes?.ToString() ?? "Sin cálculo", jornada.MinutosNomina?.ToString() ?? "Sin cálculo")
        };
    }

    // ---------------- Horas adicionales (ANX-CALCULO-HORAS-NOMINA, regla 7) ----------------
    public Resultado<Jornada> DecidirAdicionales(Actor actor, string idJornada, string? decision, int? minutos, string? observacion)
    {
        const string accion = "Novedades.HorasAdicionales";
        if (bitacora.SinPermiso<Jornada>(actor, Permisos.ValidarNovedades) is { } error) return error;
        lock (datos.Candado)
        {
            var j = datos.Jornadas.Buscar(idJornada);
            if (j == null || j.EstadoAdicionales != "Pendiente") return Resultado<Jornada>.Error("La jornada no tiene horas adicionales pendientes.");
            var errores = Validar.Errores(Validar.Catalogo("Decisión", decision, new[] { "Aprobar", "Rechazar" }), Validar.Texto("Observación", observacion, 5, 500));
            bool aprobar = decision == "Aprobar";
            if (aprobar && (minutos is null || minutos < 1 || minutos > j.MinutosFueraHorario)) errores.Add($"Minutos: escribe un número entre 1 y {j.MinutosFueraHorario}.");
            if (errores.Count > 0) return Resultado<Jornada>.Error(errores);
            j.EstadoAdicionales = aprobar ? "Aprobada" : "Rechazada";
            j.MinutosAdicionales = aprobar ? minutos!.Value : 0;
            j.ObservacionAdicionales = Validar.Limpiar(observacion);
            datos.Jornadas.Actualizar(j);
            bitacora.Registrar(actor, accion, datos.NombreDe(j.IdPersonal), $"Jornada {reglas.Texto(j)}. Observación: {j.ObservacionAdicionales}", new[]
            {
                new Cambio("Horas adicionales", "Pendiente", j.EstadoAdicionales), new Cambio("Minutos aprobados", "0", j.MinutosAdicionales.ToString())
            });
            return Resultado<Jornada>.Ok(aprobar ? $"Se aprobaron {j.MinutosAdicionales} minutos adicionales." : "Horas adicionales rechazadas.", j);
        }
    }

    public List<Jornada> AdicionalesPendientes(Actor actor) =>
        actor.Puede(Permisos.ValidarNovedades) ? datos.Jornadas.Filtrar(j => j.EstadoAdicionales == "Pendiente").OrderBy(j => j.Fecha).ToList() : new();

    // ---------------- Consultas ----------------
    private List<Evidencia> EvidenciasDe(string idNovedad) => datos.Evidencias.Filtrar(e => e.IdNovedad == idNovedad);

    /// <summary>El Gerente General ve todas las solicitudes; los demás, las que reportaron o las que son sobre ellos.</summary>
    public List<DetalleNovedad> Listar(Actor actor, string? estado = null) =>
        datos.Novedades.Filtrar(n => Puede(actor, n) && (string.IsNullOrEmpty(estado) || n.Estado == estado))
            .OrderByDescending(n => n.Estado == "Pendiente").ThenByDescending(n => n.FechaRegistro)
            .Select(n =>
            {
                var evidencias = EvidenciasDe(n.Id);
                return new DetalleNovedad(n, datos.NombreDe(n.IdPersonal), reglas.NombreObra(n.IdObra), datos.NombreCuenta(n.IdResponsable),
                    datos.Marcaciones.Buscar(n.IdMarcacion), evidencias, evidencias.All(e => archivos.Leer(e) != null), n.IdDecisor == "" ? "" : datos.NombreCuenta(n.IdDecisor));
            }).ToList();

    private static bool Puede(Actor actor, Novedad n) => actor.Puede(Permisos.ValidarNovedades)
        || (actor.Puede(Permisos.ReportarNovedad) && (n.IdResponsable == actor.IdCuenta || (actor.IdPersonal != "" && n.IdPersonal == actor.IdPersonal)));

    public Resultado<(Evidencia Datos, byte[] Contenido)> AbrirEvidencia(Actor actor, string idEvidencia)
    {
        var e = datos.Evidencias.Buscar(idEvidencia);
        var n = datos.Novedades.Buscar(e?.IdNovedad);
        if (e == null || n == null) return Resultado<(Evidencia, byte[])>.Error("La evidencia no existe.");
        if (!Puede(actor, n)) return bitacora.Rechazar<(Evidencia, byte[])>(actor, "Novedades.VerEvidencia", datos.NombreDe(n.IdPersonal), "No tienes permiso para ver esta evidencia.");
        var contenido = archivos.Leer(e);
        if (contenido == null) return Resultado<(Evidencia, byte[])>.Error("El archivo de la evidencia no está disponible.");
        bitacora.Registrar(actor, "Novedades.VerEvidencia", datos.NombreDe(n.IdPersonal), $"Archivo {e.Nombre}.");
        return Resultado<(Evidencia, byte[])>.Ok("", (e, contenido));
    }

    /// <summary>Personas sobre las que el actor puede reportar: él mismo y, si es Supervisor, los Colaboradores de sus obras vigentes.</summary>
    public List<(PersonalObra Persona, string IdObra, string Obra)> PersonasAlcance(Actor actor)
    {
        var ahora = Reloj.Ahora;
        var obras = reglas.VigentesDe(actor.IdPersonal, ahora).Select(a => a.IdObra).ToList();
        bool supervisor = actor.TipoTitular == Catalogos.Supervisor;
        return datos.Asignaciones.Filtrar(a => (a.IdPersonal == actor.IdPersonal && a.FechaInicio <= ahora)
                || (supervisor && obras.Contains(a.IdObra) && a.FechaInicio <= ahora && !reglas.EsSupervisor(a.IdPersonal)))
            .Select(a => (Persona: datos.Personal.Buscar(a.IdPersonal)!, a.IdObra, Obra: reglas.NombreObra(a.IdObra))).DistinctBy(x => (x.Persona.Id, x.IdObra))
            .OrderByDescending(x => x.Persona.Id == actor.IdPersonal).ThenBy(x => x.Persona.NombreCompleto).ToList();
    }

    /// <summary>Marcaciones propias de los últimos 31 días que se pueden corregir (el valor que vale hoy).</summary>
    public List<MarcacionAsistencia> MarcacionesCorregibles(Actor actor) => actor.IdPersonal == "" ? new() :
        datos.Jornadas.Filtrar(j => j.IdPersonal == actor.IdPersonal && j.Fecha >= Reloj.Hoy.AddDays(-31))
            .SelectMany(j => reglas.Efectivas(j.Id).Values).OrderByDescending(m => m.FechaHora).ToList();
}
