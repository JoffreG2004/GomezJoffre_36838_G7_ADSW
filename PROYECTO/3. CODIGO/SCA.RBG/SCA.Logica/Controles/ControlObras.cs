using System.Globalization;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Un horario del formulario: uno nuevo, otra versión de uno existente o el fin de su vigencia.</summary>
public class DatosHorario
{
    public const string Agregar = "Agregar", Versionar = "Versionar", Terminar = "Finalizar vigencia";

    public string Operacion { get; set; } = Agregar;
    public string? IdHorario { get; set; }                    // solo al versionar o finalizar
    public List<string> Dias { get; set; } = new();
    public string? Inicio { get; set; }
    public string? SalidaDescanso { get; set; }
    public string? RegresoDescanso { get; set; }
    public string? Fin { get; set; }
    public bool FinalizaDiaSiguiente { get; set; }
    public DateTime? VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }
}

/// <summary>Datos del formulario de obra. Al actualizar, los campos vacíos conservan su valor.</summary>
public class DatosObra
{
    public string? Nombre { get; set; }
    public string? Direccion { get; set; }
    public DateTime? FechaInicio { get; set; }                // solo al registrar
    public DateTime? FechaFin { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public double? Radio { get; set; }
    public List<DatosHorario> Horarios { get; set; } = new();
    public string? IdSupervisor { get; set; }                 // opcional, solo al registrar
    public DateTime? VigenteDesde { get; set; }               // solo al actualizar
    public string? Motivo { get; set; }
}

/// <summary>Obra con lo que muestra la consulta (RF-05.07).</summary>
public record DetalleObra(Obra Obra, ConfiguracionObra Actual, List<ConfiguracionObra> Versiones, List<HorarioObra> Vigentes, List<HorarioObra> Historicos, List<string> Supervisores, string Modalidad);

/// <summary>Asignación con su persona, su obra y su estado de hoy (RF-05.08).</summary>
public record DetalleAsignacion(AsignacionObra Asignacion, PersonalObra Persona, string Obra, string Estado);

/// <summary>CU-05 Gestionar Obras y Asignaciones. Los cambios crean versiones: nada se sobrescribe ni se borra.</summary>
public class ControlObras
{
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;

    public ControlObras(Almacen datos, ReglasObra reglas, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
    }

    // ---------------- RF-05.01 Registrar obra ----------------
    public Resultado<Obra> Registrar(Actor actor, DatosObra d)
    {
        const string accion = Permisos.GestionarObras;
        if (bitacora.SinPermiso<Obra>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var errores = RevisarGenerales(d.Nombre, d.Direccion, d.Latitud, d.Longitud, d.Radio, "");
            if (d.FechaInicio == null) errores.Add("Fecha inicial: es obligatoria.");
            if (d.FechaFin == null) errores.Add("Fecha final: es obligatoria.");
            errores.AddRange(Validar.Errores(Validar.Fecha("Fecha inicial", d.FechaInicio), Validar.Fecha("Fecha final", d.FechaFin)));
            if (d.FechaFin < d.FechaInicio) errores.Add("Fecha final: debe ser igual o posterior a la fecha inicial.");
            else if (d.FechaFin < Reloj.Hoy) errores.Add("Fecha final: no puede haber pasado.");
            if (d.Horarios.Count == 0) errores.Add("Horario: agrega al menos uno.");
            if (errores.Count > 0) return Resultado<Obra>.Error(errores);

            string idObra = Servicio<Obra>.NuevoId();
            var horarios = new List<HorarioObra>();
            foreach (var h in d.Horarios)
            {
                h.VigenteDesde ??= d.FechaInicio;
                errores.AddRange(RevisarHorario(h, d.FechaInicio!.Value, d.FechaFin!.Value));
                horarios.Add(Crear(h, idObra, Servicio<HorarioObra>.NuevoId(), 1, "Registro inicial", actor));
            }
            if (errores.Count == 0) errores.AddRange(RevisarConjunto(horarios, d.FechaInicio!.Value, d.FechaFin!.Value));
            if (errores.Count > 0) return Resultado<Obra>.Error(errores.Distinct());

            var obra = new Obra { Id = idObra, FechaInicio = d.FechaInicio!.Value.Date };
            var configuracion = new ConfiguracionObra
            {
                Id = Servicio<ConfiguracionObra>.NuevoId(), IdObra = idObra, Nombre = Validar.Limpiar(d.Nombre), Direccion = Validar.Limpiar(d.Direccion), FechaFin = d.FechaFin!.Value.Date,
                Latitud = d.Latitud!.Value, Longitud = d.Longitud!.Value, Radio = d.Radio!.Value,
                VigenteDesde = obra.FechaInicio, Motivo = "Registro inicial", IdResponsable = actor.IdCuenta
            };
            datos.Obras.Agregar(obra);
            datos.Configuraciones.Agregar(configuracion);
            datos.Horarios.GuardarJuntos(new(), horarios);
            bitacora.Registrar(actor, accion, configuracion.Nombre, "Registro de obra. Configuración versión 1.", Comparar(null, configuracion));

            // El Supervisor inicial es opcional: si no se puede asignar, la obra queda registrada sin él
            string aviso = " Los Colaboradores marcarán con su enlace personal porque la obra no tiene Supervisor.";
            if (!string.IsNullOrEmpty(d.IdSupervisor))
            {
                var desde = obra.FechaInicio > Reloj.Hoy ? obra.FechaInicio : Reloj.Hoy;
                var asignacion = datos.Personal.Buscar(d.IdSupervisor)?.TipoPersonal == Catalogos.Supervisor
                    ? AsignarInterno(actor, idObra, d.IdSupervisor, desde, null, "Supervisión de obra") : Resultado<AsignacionObra>.Error("La persona elegida no es Supervisor.");
                aviso = asignacion.Exito ? " Se asignó el Supervisor: los Colaboradores marcarán con QR." : " La asignación del Supervisor no se creó: " + asignacion.Mensaje;
            }
            return Resultado<Obra>.Ok($"Obra {configuracion.Nombre} registrada y Activa." + aviso, obra);
        }
    }

    // ---------------- RF-05.03 Actualizar configuración ----------------
    public Resultado<Obra> Actualizar(Actor actor, string idObra, DatosObra d, bool confirmado)
    {
        const string accion = Permisos.GestionarObras;
        if (bitacora.SinPermiso<Obra>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var obra = datos.Obras.Buscar(idObra);
            if (obra?.Estado != "Activa") return Resultado<Obra>.Error("La obra no existe o está Finalizada: no admite actualizaciones.");
            var anterior = reglas.UltimaVersion(idObra);

            // Los campos que no se enviaron conservan su valor
            var nueva = new ConfiguracionObra
            {
                Id = Servicio<ConfiguracionObra>.NuevoId(), IdObra = idObra, Version = anterior.Version + 1,
                Nombre = d.Nombre == null ? anterior.Nombre : Validar.Limpiar(d.Nombre), Direccion = d.Direccion == null ? anterior.Direccion : Validar.Limpiar(d.Direccion),
                FechaFin = (d.FechaFin ?? anterior.FechaFin).Date, Latitud = d.Latitud ?? anterior.Latitud, Longitud = d.Longitud ?? anterior.Longitud,
                Radio = d.Radio ?? anterior.Radio, VigenteDesde = (d.VigenteDesde ?? default).Date, Motivo = Validar.Limpiar(d.Motivo), IdResponsable = actor.IdCuenta
            };
            var cambios = Comparar(anterior, nueva);
            bool cambiaConfiguracion = cambios.Count > 0;
            if (!cambiaConfiguracion && d.Horarios.Count == 0) return Resultado<Obra>.Error("No hay cambios: modifica al menos un dato o elige una operación sobre un horario.");

            var errores = RevisarGenerales(nueva.Nombre, nueva.Direccion, nueva.Latitud, nueva.Longitud, nueva.Radio, idObra);
            errores.AddRange(Validar.Errores(Validar.Motivo(d.Motivo), Validar.Fecha("Fecha final", nueva.FechaFin)));

            // La nueva versión empieza después de hoy y después de las jornadas abiertas
            var abiertas = reglas.Abiertas(j => j.IdObra == idObra);
            var primera = new[] { Reloj.Hoy.AddDays(1), anterior.VigenteDesde.Date.AddDays(1) }.Concat(abiertas.Select(j => reglas.TurnoDe(j).Fin.Date.AddDays(1))).Max();
            if (d.VigenteDesde == null || d.VigenteDesde.Value.Date < primera)
                errores.Add($"Fecha de vigencia: la primera fecha permitida es {ReglasObra.Fecha(primera)}."
                    + (abiertas.Count > 0 ? " Jornadas abiertas: " + string.Join("; ", abiertas.Select(reglas.Texto)) + "." : ""));
            else if (d.VigenteDesde > nueva.FechaFin) errores.Add("Fecha de vigencia: no puede ser posterior a la fecha final de la obra.");

            if (nueva.FechaFin < obra.FechaInicio) errores.Add("Fecha final: debe ser igual o posterior a la fecha inicial.");
            else if (nueva.FechaFin < Reloj.Hoy) errores.Add("Fecha final: no puede haber pasado.");
            else if (nueva.FechaFin < anterior.FechaFin) errores.AddRange(Excluidos(idObra, nueva.FechaFin));
            if (errores.Count > 0) return Resultado<Obra>.Error(errores);

            var (actualizados, agregados) = AplicarHorarios(actor, idObra, d, nueva, errores, cambios);
            if (errores.Count > 0) return Resultado<Obra>.Error(errores.Distinct());

            cambios.Add(new("Se aplica desde", "Versión " + anterior.Version, ReglasObra.Fecha(nueva.VigenteDesde)));
            if (!confirmado) return Resultado<Obra>.Confirmar($"Revisa los cambios de {anterior.Nombre} antes de guardarlos. Las asistencias anteriores no se recalculan.", cambios);

            if (cambiaConfiguracion)
            {
                anterior.VigenteHasta = nueva.VigenteDesde.AddDays(-1);
                datos.Configuraciones.GuardarJuntos(new() { anterior }, new() { nueva });
            }
            datos.Horarios.GuardarJuntos(actualizados, agregados);
            bitacora.Registrar(actor, accion, nueva.Nombre, $"Actualización de obra. {(cambiaConfiguracion ? $"Configuración versión {nueva.Version}. " : "")}Motivo: {nueva.Motivo}", cambios);
            return Resultado<Obra>.Ok($"Obra actualizada. El cambio se aplica desde el {ReglasObra.Fecha(nueva.VigenteDesde)}; las asistencias anteriores no cambian.", obra);
        }
    }

    // Prepara los cambios de horarios y revisa que la obra siga teniendo horarios sin solaparse
    private (List<HorarioObra> Actualizados, List<HorarioObra> Agregados) AplicarHorarios(Actor actor, string idObra, DatosObra d, ConfiguracionObra nueva, List<string> errores, List<Cambio> cambios)
    {
        var todos = datos.Horarios.Filtrar(h => h.IdObra == idObra);
        var actualizados = new List<HorarioObra>();
        var agregados = new List<HorarioObra>();
        foreach (var h in d.Horarios)
        {
            if (Validar.Catalogo("Horario", h.Operacion, new[] { DatosHorario.Agregar, DatosHorario.Versionar, DatosHorario.Terminar }) is { } mal) { errores.Add(mal); continue; }
            h.VigenteDesde ??= nueva.VigenteDesde;
            if (h.VigenteDesde < nueva.VigenteDesde) { errores.Add($"Horario: la vigencia empieza desde el {ReglasObra.Fecha(nueva.VigenteDesde)}."); continue; }
            var actual = todos.Where(x => x.IdHorario == h.IdHorario).OrderBy(x => x.Version).LastOrDefault();
            if (h.Operacion != DatosHorario.Agregar && actual == null) { errores.Add("Horario: elige un horario de la obra."); continue; }

            if (h.Operacion == DatosHorario.Terminar)
            {
                if (h.VigenteHasta == null || h.VigenteHasta < nueva.VigenteDesde.AddDays(-1) || h.VigenteHasta < actual!.VigenteDesde || h.VigenteHasta >= actual.VigenteHasta || h.VigenteHasta > nueva.FechaFin)
                { errores.Add($"Horario: el último día de vigencia debe estar entre el {ReglasObra.Fecha(nueva.VigenteDesde.AddDays(-1))} y el {ReglasObra.Fecha(nueva.FechaFin)}, y antes de su fin actual."); continue; }
                cambios.Add(new("Fin de vigencia del horario " + ReglasObra.Texto(actual), actual.VigenteHasta == null ? "Sin fecha final" : ReglasObra.Fecha(actual.VigenteHasta.Value), ReglasObra.Fecha(h.VigenteHasta.Value)));
                actual.VigenteHasta = h.VigenteHasta.Value.Date;
                actualizados.Add(actual);
                continue;
            }

            errores.AddRange(RevisarHorario(h, nueva.VigenteDesde, nueva.FechaFin));
            if (h.Operacion == DatosHorario.Versionar)
            {
                if (actual!.VigenteDesde >= h.VigenteDesde) { errores.Add($"Horario: ya hay una versión que empieza el {ReglasObra.Fecha(actual.VigenteDesde)}. Elige una fecha posterior."); continue; }
                if (actual.VigenteHasta == null || actual.VigenteHasta >= h.VigenteDesde) { actual.VigenteHasta = h.VigenteDesde.Value.AddDays(-1).Date; actualizados.Add(actual); }
                var version = Crear(h, idObra, actual.IdHorario, actual.Version + 1, nueva.Motivo, actor);
                agregados.Add(version);
                cambios.Add(new($"Horario versión {version.Version}", Describir(actual), Describir(version)));
            }
            else
            {
                agregados.Add(Crear(h, idObra, Servicio<HorarioObra>.NuevoId(), 1, nueva.Motivo, actor));
                cambios.Add(new("Horario nuevo", "Sin registro", Describir(agregados[^1])));
            }
        }
        if (errores.Count == 0) errores.AddRange(RevisarConjunto(todos.Concat(agregados).ToList(), new[] { Reloj.Hoy, datos.Obras.Buscar(idObra)!.FechaInicio }.Max(), nueva.FechaFin));
        return (actualizados, agregados);

        static string Describir(HorarioObra h) => $"{h.Dias.Replace(",", ", ")}: {ReglasObra.Texto(h)}";
    }

    private static HorarioObra Crear(DatosHorario h, string idObra, string idHorario, int version, string motivo, Actor actor) => new()
    {
        Id = Servicio<HorarioObra>.NuevoId(), IdHorario = idHorario, Version = version, IdObra = idObra,
        Dias = string.Join(",", Catalogos.Dias.Where(h.Dias.Contains)), HoraInicio = h.Inicio ?? "", HoraSalidaDescanso = h.SalidaDescanso ?? "", HoraRegresoDescanso = h.RegresoDescanso ?? "", HoraFin = h.Fin ?? "",
        FinalizaDiaSiguiente = h.FinalizaDiaSiguiente, VigenteDesde = h.VigenteDesde!.Value.Date, VigenteHasta = h.VigenteHasta?.Date, Motivo = motivo, IdResponsable = actor.IdCuenta
    };

    private static List<Cambio> Comparar(ConfiguracionObra? a, ConfiguracionObra b)
    {
        var lista = new List<Cambio>();
        void Agregar(string campo, string? antes, string despues) { if (antes != despues) lista.Add(new(campo, antes ?? "Sin registro", despues)); }
        Agregar("Nombre", a?.Nombre, b.Nombre);
        Agregar("Dirección", a?.Direccion, b.Direccion);
        Agregar("Fecha final", a == null ? null : ReglasObra.Fecha(a.FechaFin), ReglasObra.Fecha(b.FechaFin));
        Agregar("Latitud", a == null ? null : ReglasObra.Coordenada(a.Latitud), ReglasObra.Coordenada(b.Latitud));
        Agregar("Longitud", a == null ? null : ReglasObra.Coordenada(a.Longitud), ReglasObra.Coordenada(b.Longitud));
        Agregar("Radio (m)", a?.Radio.ToString(CultureInfo.InvariantCulture), b.Radio.ToString(CultureInfo.InvariantCulture));
        return lista;
    }

    // ---------------- Revisiones de la obra y de los horarios ----------------
    private List<string> RevisarGenerales(string? nombre, string? direccion, double? latitud, double? longitud, double? radio, string idObra)
    {
        var errores = Validar.Errores(Validar.NombreObra(nombre), Validar.Texto("Dirección", direccion, 5, 250),
            Validar.Latitud(latitud), Validar.Longitud(longitud), Validar.Radio(radio));
        if (datos.Obras.Filtrar(o => o.Id != idObra && o.Estado == "Activa").Any(o => Validar.MismoNombre(reglas.UltimaVersion(o.Id).Nombre, nombre ?? "")))
            errores.Add("Nombre de la obra: ya existe otra obra Activa con ese nombre.");
        return errores;
    }

    private static List<string> RevisarHorario(DatosHorario h, DateTime desde, DateTime hasta)
    {
        var errores = new List<string>();
        if (h.Dias.Count == 0 || h.Dias.Any(x => !Catalogos.Dias.Contains(x)) || h.Dias.Distinct().Count() != h.Dias.Count) errores.Add("Días: elige al menos un día, sin repetir.");
        if (h.VigenteDesde < desde.Date || h.VigenteDesde > hasta.Date || h.VigenteHasta < h.VigenteDesde || h.VigenteHasta > hasta.Date) errores.Add("Vigencia del horario: debe estar dentro del periodo de la obra.");
        if (!Validar.Hora(h.Inicio, out var inicio) || !Validar.Hora(h.SalidaDescanso, out _) || !Validar.Hora(h.RegresoDescanso, out _) || !Validar.Hora(h.Fin, out var fin))
        {
            errores.Add("Horas: escribe las cuatro horas en formato HH:mm (inicio, salida al descanso, regreso y finalización).");
            return errores;
        }
        if (fin <= inicio && !h.FinalizaDiaSiguiente) { errores.Add("Finaliza al día siguiente: marca Sí porque el horario termina después de la medianoche."); return errores; }
        if (fin > inicio && h.FinalizaDiaSiguiente) { errores.Add("Finaliza al día siguiente: marca No porque el horario termina el mismo día."); return errores; }
        var t = Turno.De(new HorarioObra { HoraInicio = h.Inicio!, HoraSalidaDescanso = h.SalidaDescanso!, HoraRegresoDescanso = h.RegresoDescanso!, HoraFin = h.Fin!, FinalizaDiaSiguiente = h.FinalizaDiaSiguiente }, new DateTime(2026, 1, 5));
        if (!(t.Inicio < t.SalidaDescanso && t.SalidaDescanso < t.RegresoDescanso && t.RegresoDescanso < t.Fin && t.Fin - t.Inicio < TimeSpan.FromDays(1)))
            errores.Add("Descanso: la salida y el regreso deben estar dentro del horario y en orden.");
        return errores;
    }

    /// <summary>Los horarios de la obra no se solapan y siempre hay al menos uno durante su vigencia.</summary>
    private static List<string> RevisarConjunto(List<HorarioObra> horarios, DateTime desde, DateTime hasta)
    {
        var errores = new List<string>();
        for (int i = 0; i < horarios.Count; i++)
            for (int k = i + 1; k < horarios.Count; k++)
                if (MismaVigencia(horarios[i], horarios[k]) && SeCruzan(horarios[i], horarios[k]))
                    errores.Add($"Horarios solapados: {ReglasObra.Texto(horarios[i])} y {ReglasObra.Texto(horarios[k])} coinciden en los mismos días.");

        // Basta revisar el primer día y el día siguiente al fin de cada horario
        foreach (var dia in horarios.Where(h => h.VigenteHasta != null).Select(h => h.VigenteHasta!.Value.AddDays(1)).Append(desde).Where(x => x >= desde && x <= hasta))
            if (!horarios.Any(h => ReglasObra.Rige(h, dia))) errores.Add($"Horario: la obra quedaría sin un horario vigente el {ReglasObra.Fecha(dia)}.");
        return errores;

        static bool MismaVigencia(HorarioObra a, HorarioObra b) => a.VigenteDesde <= (b.VigenteHasta ?? DateTime.MaxValue) && b.VigenteDesde <= (a.VigenteHasta ?? DateTime.MaxValue);
    }

    // Compara los minutos ocupados dentro de una semana (10 080 minutos). Un turno del domingo puede terminar el lunes.
    private static bool SeCruzan(HorarioObra a, HorarioObra b)
    {
        const int semana = 7 * 24 * 60;
        IEnumerable<(int Inicio, int Fin)> Tramos(HorarioObra h) => h.Dias.Split(',').Select(dia =>
        {
            var t = Turno.De(h, new DateTime(2026, 1, 5).AddDays(Array.IndexOf(Catalogos.Dias, dia)));      // 5 de enero de 2026: lunes
            int inicio = (int)(t.Inicio - new DateTime(2026, 1, 5)).TotalMinutes;
            return (inicio, inicio + (int)(t.Fin - t.Inicio).TotalMinutes);
        });
        return Tramos(a).Any(x => Tramos(b).Any(y => new[] { -semana, 0, semana }.Any(s => x.Inicio < y.Fin + s && y.Inicio + s < x.Fin)));
    }

    // Lo que quedaría fuera si la obra termina antes
    private List<string> Excluidos(string idObra, DateTime fechaFin)
    {
        var lista = datos.Asignaciones.Filtrar(a => a.IdObra == idObra && (a.FechaInicio > fechaFin || a.FechaFin > fechaFin)).Select(a => $"asignación de {datos.NombreDe(a.IdPersonal)}")
            .Concat(datos.Horarios.Filtrar(h => h.IdObra == idObra && (h.VigenteDesde > fechaFin || h.VigenteHasta > fechaFin)).Select(h => $"horario {ReglasObra.Texto(h)}"))
            .Concat(datos.Jornadas.Filtrar(j => j.IdObra == idObra && j.Fecha > fechaFin).Select(j => $"jornada de {reglas.Texto(j)}")).ToList();
        return lista.Count == 0 ? new() : new() { "Fecha final: dejaría fuera " + string.Join("; ", lista) + "." };
    }

    // ---------------- RF-05.02 Asignar personal ----------------
    public Resultado<AsignacionObra> Asignar(Actor actor, string idObra, string idPersonal, DateTime? desde, DateTime? hasta, string? funcion)
    {
        if (bitacora.SinPermiso<AsignacionObra>(actor, Permisos.AsignarPersonal) is { } error) return error;
        lock (datos.Candado) return AsignarInterno(actor, idObra, idPersonal, desde, hasta, funcion);
    }

    private Resultado<AsignacionObra> AsignarInterno(Actor actor, string idObra, string idPersonal, DateTime? desde, DateTime? hasta, string? funcion)
    {
        if (RevisarAsignacion(idObra, idPersonal, desde, hasta, funcion, "") is { Count: > 0 } errores) return Resultado<AsignacionObra>.Error(errores);
        var persona = datos.Personal.Buscar(idPersonal)!;
        var a = new AsignacionObra { Id = Servicio<AsignacionObra>.NuevoId(), IdObra = idObra, IdPersonal = idPersonal, Funcion = Validar.Limpiar(funcion), FechaInicio = desde!.Value.Date, FechaFin = hasta?.Date };
        datos.Asignaciones.Agregar(a);
        string obra = reglas.NombreObra(idObra), modalidad = ModalidadDesde(idObra, a.FechaInicio);
        bitacora.Registrar(actor, Permisos.AsignarPersonal, persona.NombreCompleto, $"Asignación {a.Id} a {obra}. Modalidad de los Colaboradores desde esa fecha: {modalidad}.",
            new[] { new Cambio("Asignación", "Sin asignación", $"{obra}, desde {ReglasObra.Fecha(a.FechaInicio)}{(a.FechaFin == null ? "" : " hasta " + ReglasObra.Fecha(a.FechaFin.Value))}, {a.Funcion}") });
        return Resultado<AsignacionObra>.Ok($"{persona.NombreCompleto} asignado a {obra} desde el {ReglasObra.Fecha(a.FechaInicio)}. Modalidad de los Colaboradores: {modalidad}." + AvisoCuenta(persona, modalidad), a);
    }

    // El enlace personal necesita una cuenta Activa: si falta, se avisa (la asignación sí se crea)
    private string AvisoCuenta(PersonalObra p, string modalidad) =>
        p.TipoPersonal == Catalogos.Colaborador && modalidad == Catalogos.ModalidadEnlace && !datos.CuentaPuede(datos.CuentaDe(p.Id), Permisos.MarcarEnlace)
            ? " Aviso: todavía no tiene una cuenta Activa para marcar con el enlace personal." : "";

    private string ModalidadDesde(string idObra, DateTime dia) => reglas.ModalidadColaboradores(idObra, dia.Date > Reloj.Hoy ? dia.Date : Reloj.Ahora);

    private List<string> RevisarAsignacion(string idObra, string idPersonal, DateTime? desde, DateTime? hasta, string? funcion, string idIgnorada)
    {
        var errores = Validar.Errores(Validar.Funcion(funcion));
        var obra = datos.Obras.Buscar(idObra);
        var persona = datos.Personal.Buscar(idPersonal);
        if (obra?.Estado != "Activa") errores.Add("Obra: elige una obra Activa.");
        if (persona?.Estado != "Activo") errores.Add("Persona: elige una persona Activa.");
        if (desde == null) errores.Add("Fecha de inicio: es obligatoria.");
        if (errores.Count > 0) return errores;

        var fin = reglas.UltimaVersion(idObra).FechaFin;
        if (desde < Reloj.Hoy) errores.Add($"Fecha de inicio: no puede ser anterior a hoy ({ReglasObra.Fecha(Reloj.Hoy)}).");
        if (desde < obra!.FechaInicio || desde > fin || hasta > fin) errores.Add($"Fechas: deben estar dentro del periodo de la obra ({ReglasObra.Fecha(obra.FechaInicio)} a {ReglasObra.Fecha(fin)}).");
        if (hasta < desde) errores.Add("Fecha final: no puede ser anterior a la de inicio.");

        // Un Supervisor puede tener varias obras; un Colaborador, una sola a la vez
        var cruzada = datos.Asignaciones.Filtrar(a => a.Id != idIgnorada && a.IdPersonal == idPersonal && (persona!.TipoPersonal == Catalogos.Colaborador || a.IdObra == idObra)
            && a.FechaInicio <= (hasta ?? DateTime.MaxValue) && (a.FechaFin ?? DateTime.MaxValue) >= desde).FirstOrDefault();
        if (cruzada != null) errores.Add($"Fechas: se solapan con su asignación a {reglas.NombreObra(cruzada.IdObra)} (desde {ReglasObra.Fecha(cruzada.FechaInicio)}{(cruzada.FechaFin == null ? "" : " hasta " + ReglasObra.Fecha(cruzada.FechaFin.Value))}).");
        if (persona!.TipoPersonal == Catalogos.Supervisor && !datos.CuentaPuede(datos.CuentaDe(idPersonal), Permisos.MinimosSupervisor))
            errores.Add("Supervisor: necesita una cuenta Activa con permisos para procesar QR, registrar su asistencia y consultar su obra.");
        return errores;
    }

    // ---------------- RF-05.04 Reasignar ----------------
    public Resultado<AsignacionObra> Reasignar(Actor actor, string idAsignacion, string idObraDestino, DateTime? desde, string? funcion)
    {
        const string accion = Permisos.AsignarPersonal;
        if (bitacora.SinPermiso<AsignacionObra>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var origen = datos.Asignaciones.Buscar(idAsignacion);
            if (origen == null || reglas.Estado(origen) != ReglasObra.Vigente) return Resultado<AsignacionObra>.Error("Asignación: elige una asignación Vigente.");
            if (origen.IdObra == idObraDestino) return Resultado<AsignacionObra>.Error("Obra de destino: elige una obra distinta de la actual.");
            if (RevisarAsignacion(idObraDestino, origen.IdPersonal, desde, null, funcion, origen.Id) is { Count: > 0 } errores) return Resultado<AsignacionObra>.Error(errores);
            if (desde <= origen.FechaInicio) return Resultado<AsignacionObra>.Error($"Fecha de inicio: debe ser posterior al {ReglasObra.Fecha(origen.FechaInicio)}, cuando empezó la asignación actual.");

            var ultimoDia = desde!.Value.Date.AddDays(-1);
            if (JornadaAfectada(origen, desde.Value, ultimoDia) is { } causa) return bitacora.Rechazar<AsignacionObra>(actor, accion, datos.NombreDe(origen.IdPersonal), causa);
            if (SinModalidad(origen, desde.Value) is { } falta) return bitacora.Rechazar<AsignacionObra>(actor, accion, datos.NombreDe(origen.IdPersonal), falta);

            string antes = $"{reglas.NombreObra(origen.IdObra)}, {origen.Funcion}";
            origen.FechaFin = ultimoDia;
            origen.FechaCierre = Reloj.Ahora;
            origen.Motivo = "Reasignado a " + reglas.NombreObra(idObraDestino);
            var nueva = new AsignacionObra { Id = Servicio<AsignacionObra>.NuevoId(), IdPersonal = origen.IdPersonal, IdObra = idObraDestino, Funcion = Validar.Limpiar(funcion), FechaInicio = desde.Value.Date };
            datos.Asignaciones.GuardarJuntos(new() { origen }, new() { nueva });

            var persona = datos.Personal.Buscar(origen.IdPersonal)!;
            string modalidad = persona.TipoPersonal == Catalogos.Supervisor
                ? $" Modalidad desde esa fecha: {reglas.NombreObra(origen.IdObra)}, {ModalidadDesde(origen.IdObra, desde.Value)}; {reglas.NombreObra(idObraDestino)}, {ModalidadDesde(idObraDestino, desde.Value)}."
                : AvisoCuenta(persona, ModalidadDesde(idObraDestino, desde.Value));
            bitacora.Registrar(actor, accion, persona.NombreCompleto, $"Reasignación: cierra {origen.Id} y crea {nueva.Id}.{modalidad}",
                new[] { new Cambio("Asignación", $"{antes}, hasta {ReglasObra.Fecha(ultimoDia)}", $"{reglas.NombreObra(idObraDestino)}, {nueva.Funcion}, desde {ReglasObra.Fecha(nueva.FechaInicio)}") });
            return Resultado<AsignacionObra>.Ok($"{persona.NombreCompleto} pasa a {reglas.NombreObra(idObraDestino)} desde el {ReglasObra.Fecha(nueva.FechaInicio)}. La asignación anterior termina el {ReglasObra.Fecha(ultimoDia)}.{modalidad}", nueva);
        }
    }

    // ---------------- RF-05.05 Retirar ----------------
    public Resultado<AsignacionObra> Retirar(Actor actor, string idAsignacion, DateTime? fecha, string? motivo)
    {
        const string accion = Permisos.AsignarPersonal;
        if (bitacora.SinPermiso<AsignacionObra>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var a = datos.Asignaciones.Buscar(idAsignacion);
            if (a == null) return Resultado<AsignacionObra>.Error("La asignación no existe.");
            string estado = reglas.Estado(a);
            if (estado != ReglasObra.Vigente) return Resultado<AsignacionObra>.Error($"La asignación está {estado}: solo se retira una asignación Vigente.");
            var errores = Validar.Errores(Validar.Motivo(motivo));
            if (fecha == null) errores.Add("Fecha de retiro: es obligatoria.");
            else if (fecha < a.FechaInicio) errores.Add($"Fecha de retiro: no puede ser anterior al {ReglasObra.Fecha(a.FechaInicio)}, cuando empezó la asignación.");
            else if (fecha > (a.FechaFin ?? reglas.UltimaVersion(a.IdObra).FechaFin)) errores.Add("Fecha de retiro: no puede ser posterior al fin de la asignación.");
            if (errores.Count > 0) return Resultado<AsignacionObra>.Error(errores);

            // Si se retira hoy o antes, la persona deja de estar asignada desde este momento; si no, desde el día siguiente
            var dia = fecha!.Value.Date;
            string persona = datos.NombreDe(a.IdPersonal);
            if (JornadaAfectada(a, dia, dia) is { } causa) return bitacora.Rechazar<AsignacionObra>(actor, accion, persona, causa);
            if (SinModalidad(a, dia > Reloj.Hoy ? dia.AddDays(1) : Reloj.Ahora) is { } falta) return bitacora.Rechazar<AsignacionObra>(actor, accion, persona, falta);

            a.FechaFin = dia;
            a.FechaCierre = Reloj.Ahora;
            a.Motivo = Validar.Limpiar(motivo);
            datos.Asignaciones.Actualizar(a);
            string modalidad = reglas.EsSupervisor(a.IdPersonal) ? $" Modalidad de los Colaboradores después del retiro: {ModalidadDesde(a.IdObra, dia.AddDays(dia > Reloj.Hoy ? 1 : 0))}." : "";
            bitacora.Registrar(actor, accion, persona, $"Retiro de la asignación {a.Id} en {reglas.NombreObra(a.IdObra)}. Motivo: {a.Motivo}.{modalidad}", new[] { new Cambio("Asignación", "Vigente", "Termina el " + ReglasObra.Fecha(dia)) });
            return Resultado<AsignacionObra>.Ok($"{persona} fue retirado de {reglas.NombreObra(a.IdObra)}: su último día es {ReglasObra.Fecha(dia)}. Sigue Activo para otras obras.{modalidad}", a);
        }
    }

    // Jornadas de esa asignación que impiden cerrarla en esa fecha
    private string? JornadaAfectada(AsignacionObra a, DateTime fecha, DateTime ultimoDia)
    {
        var abierta = reglas.Abiertas(j => j.IdPersonal == a.IdPersonal && j.IdObra == a.IdObra).FirstOrDefault(j => reglas.TurnoDe(j).Fin.Date >= fecha.Date);
        if (abierta != null) return $"Hay una jornada abierta: {reglas.Texto(abierta)}. Ciérrala primero. La primera fecha permitida es {ReglasObra.Fecha(reglas.TurnoDe(abierta).Fin.Date.AddDays(1))}.";
        var posterior = datos.Jornadas.Filtrar(j => j.IdAsignacion == a.Id && j.Fecha > ultimoDia.Date).OrderBy(j => j.Fecha).LastOrDefault();
        return posterior == null ? null : $"Hay asistencia registrada el {ReglasObra.Fecha(posterior.Fecha)}. La primera fecha permitida es {ReglasObra.Fecha(posterior.Fecha.AddDays(1))}.";
    }

    /// <summary>
    /// Si la obra se queda sin Supervisor, cada Colaborador que continúa necesita una cuenta Activa con permiso para el enlace personal.
    /// </summary>
    private string? SinModalidad(AsignacionObra a, DateTime desde)
    {
        if (!reglas.EsSupervisor(a.IdPersonal) || reglas.Supervisores(a.IdObra, desde).Any(s => s.Id != a.Id)) return null;
        var sinCuenta = datos.Asignaciones.Filtrar(x => x.IdObra == a.IdObra && !reglas.EsSupervisor(x.IdPersonal) && reglas.Estado(x) != ReglasObra.Cerrada && (x.FechaFin == null || x.FechaFin >= desde.Date))
            .Where(x => !datos.CuentaPuede(datos.CuentaDe(x.IdPersonal), Permisos.MarcarEnlace)).Select(x => datos.NombreDe(x.IdPersonal)).Distinct().ToList();
        return sinCuenta.Count == 0 ? null
            : $"Es el último Supervisor de {reglas.NombreObra(a.IdObra)} y estos Colaboradores no podrían marcar con su enlace: {string.Join(", ", sinCuenta)}. Asigna otro Supervisor o activa sus cuentas.";
    }

    // ---------------- RF-05.06 Finalizar ----------------
    public Resultado<Obra> Finalizar(Actor actor, string idObra, bool confirmado)
    {
        const string accion = Permisos.GestionarObras;
        if (bitacora.SinPermiso<Obra>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var obra = datos.Obras.Buscar(idObra);
            if (obra == null) return Resultado<Obra>.Error("La obra no existe.");
            string nombre = reglas.NombreObra(idObra);
            if (obra.Estado != "Activa") return Resultado<Obra>.Error($"{nombre} ya está Finalizada.");

            var bloqueos = reglas.Abiertas(j => j.IdObra == idObra).Select(j => $"jornada abierta de {datos.NombreDe(j.IdPersonal)} ({ReglasObra.Fecha(j.Fecha)})")
                .Concat(datos.Novedades.Filtrar(n => n.IdObra == idObra && n.Estado == "Pendiente").Select(n => $"{n.Clase.ToLower()} pendiente de {datos.NombreDe(n.IdPersonal)} ({n.Tipo})"))
                .Concat(datos.Asignaciones.Filtrar(a => a.IdObra == idObra && reglas.Estado(a) == ReglasObra.Vigente).Select(a => $"asignación vigente de {datos.NombreDe(a.IdPersonal)}")).ToList();
            if (bloqueos.Count > 0) return bitacora.Rechazar<Obra>(actor, accion, nombre, $"No se puede finalizar {nombre}. Falta cerrar: {string.Join("; ", bloqueos)}.");
            if (!confirmado) return Resultado<Obra>.Confirmar($"¿Finalizar {nombre}? No admitirá más marcaciones ni asignaciones. Su historial se conserva.", new() { new("Estado", "Activa", "Finalizada") });

            obra.Estado = "Finalizada";
            obra.FechaFinalizacion = Reloj.Ahora;
            datos.Obras.Actualizar(obra);
            bitacora.Registrar(actor, accion, nombre, "Finalización de obra.", new[] { new Cambio("Estado", "Activa", "Finalizada") });
            return Resultado<Obra>.Ok($"{nombre} quedó Finalizada. Su historial sigue disponible.", obra);
        }
    }

    // ---------------- RF-05.07 y RF-05.08 Consultas ----------------
    public Resultado<List<DetalleObra>> Consultar(Actor actor, string? nombre, DateTime? desde, DateTime? hasta, string? estado, bool? conSupervisor)
    {
        if (bitacora.SinPermiso<List<DetalleObra>>(actor, Permisos.ConsultarObras) is { } error) return error;
        var errores = Validar.Errores(
            Validar.FiltroTexto("Nombre", nombre, 120),
            Validar.Periodo(desde, hasta),
            string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, new[] { "Activa", "Finalizada" }));
        if (errores.Count > 0) return Resultado<List<DetalleObra>>.Error(errores);

        var lista = reglas.Obras().Select(Detalle)
            .Where(d => Validar.Contiene(d.Actual.Nombre, nombre) && (string.IsNullOrEmpty(estado) || d.Obra.Estado == estado)
                && (desde == null || d.Versiones[^1].FechaFin >= desde) && (hasta == null || d.Obra.FechaInicio <= hasta) && (conSupervisor == null || d.Supervisores.Count > 0 == conSupervisor))
            .OrderBy(d => d.Obra.Estado).ThenBy(d => d.Actual.Nombre).ToList();
        return Resultado<List<DetalleObra>>.Ok("", lista);
    }

    private DetalleObra Detalle(Obra o)
    {
        var ahora = Reloj.Ahora;
        var horarios = datos.Horarios.Filtrar(h => h.IdObra == o.Id).OrderBy(h => h.HoraInicio).ThenBy(h => h.Version).ToList();
        var supervisores = o.Estado == "Activa" ? reglas.Supervisores(o.Id, ahora).Select(a => datos.NombreDe(a.IdPersonal)).ToList() : new();
        return new DetalleObra(o, reglas.Configuracion(o.Id, ahora), reglas.Versiones(o.Id), horarios.Where(h => h.VigenteHasta == null || h.VigenteHasta >= ahora.Date).ToList(),
            horarios.Where(h => h.VigenteHasta < ahora.Date).ToList(), supervisores, supervisores.Count > 0 ? Catalogos.ModalidadQR : Catalogos.ModalidadEnlace);
    }

    public Resultado<List<DetalleAsignacion>> ConsultarAsignaciones(Actor actor, string? idPersonal, string? tipo, string? idObra, DateTime? desde, DateTime? hasta, string? estado)
    {
        if (bitacora.SinPermiso<List<DetalleAsignacion>>(actor, Permisos.ConsultarObras) is { } error) return error;
        var errores = Validar.Errores(
            Validar.Periodo(desde, hasta),
            string.IsNullOrEmpty(tipo) ? null : Validar.Catalogo("Tipo de personal", tipo, Catalogos.TiposPersonal),
            string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, ReglasObra.EstadosAsignacion),
            string.IsNullOrEmpty(idPersonal) || datos.Personal.Buscar(idPersonal) != null ? null : "Persona: no existe.",
            string.IsNullOrEmpty(idObra) || datos.Obras.Buscar(idObra) != null ? null : "Obra: no existe.");
        if (errores.Count > 0) return Resultado<List<DetalleAsignacion>>.Error(errores);

        var lista = datos.Asignaciones.Filtrar(a => (string.IsNullOrEmpty(idPersonal) || a.IdPersonal == idPersonal) && (string.IsNullOrEmpty(idObra) || a.IdObra == idObra)
                && (hasta == null || a.FechaInicio <= hasta) && (desde == null || a.FechaFin == null || a.FechaFin >= desde))
            .Select(a => new DetalleAsignacion(a, datos.Personal.Buscar(a.IdPersonal)!, reglas.NombreObra(a.IdObra), reglas.Estado(a)))
            .Where(x => (string.IsNullOrEmpty(tipo) || x.Persona.TipoPersonal == tipo) && (string.IsNullOrEmpty(estado) || x.Estado == estado))
            .OrderByDescending(x => x.Estado).ThenBy(x => x.Obra).ThenBy(x => x.Persona.NombreCompleto).ToList();
        return Resultado<List<DetalleAsignacion>>.Ok("", lista);
    }
}
