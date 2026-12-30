using System.Globalization;
using SCA.Datos;
using SCA.Logica.Archivos;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Una fila del reporte: una persona en una obra. Horas en decimal con dos cifras.</summary>
public record FilaReporte(string Identificacion, string Persona, string TipoPersonal, string Cargo, string Obra, decimal HorasNomina, decimal HorasAdicionales);

/// <summary>Horas de un día, una obra o una persona, para los gráficos.</summary>
public record HorasDe(string Nombre, decimal Nomina, decimal Adicionales);

/// <summary>Reporte generado, con su periodo y sus filtros. La exportación usa este mismo resultado.</summary>
public record Reporte(string Id, string IdCuenta, string Periodo, string Filtros, string Responsable, DateTime Generado, List<FilaReporte> Filas, decimal TotalNomina, decimal TotalAdicionales)
{
    public static readonly CultureInfo Formato = CultureInfo.GetCultureInfo("es-EC");

    // Resumen para los gráficos. Sale de las mismas jornadas que la tabla.
    public List<HorasDe> PorDia { get; init; } = new();
    public List<HorasDe> PorObra { get; init; } = new();
    public List<HorasDe> PorPersona { get; init; } = new();
    public int Personas { get; init; }
    public int Jornadas { get; init; }
    public int ConAtraso { get; init; }
}

/// <summary>CU-02 Generar Reportes de Horas. Solo incluye jornadas con horas definitivas.</summary>
public class ControlReportes
{
    public const int DiasMaximos = 31, MinutosVigencia = 60;
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;
    private readonly List<Reporte> generados = new();          // reportes en pantalla que todavía se pueden exportar

    public ControlReportes(Almacen datos, ReglasObra reglas, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
    }

    // ---------------- RF-02.01 Generar ----------------
    public Resultado<Reporte> Generar(Actor actor, DateTime? desde, DateTime? hasta, string? idPersonal, string? tipo, string? idObra)
    {
        const string accion = Permisos.GenerarReporte;
        if (bitacora.SinPermiso<Reporte>(actor, accion) is { } error) return error;
        var errores = Validar.Errores(
            desde == null || hasta == null ? "Fechas: la inicial y la final son obligatorias." : null,
            Validar.Periodo(desde, hasta),
            (hasta - desde)?.Days >= DiasMaximos ? $"Fechas: el periodo no puede superar {DiasMaximos} días." : null,
            string.IsNullOrEmpty(tipo) ? null : Validar.Catalogo("Tipo de personal", tipo, Catalogos.TiposPersonal),
            string.IsNullOrEmpty(idPersonal) || datos.Personal.Buscar(idPersonal) != null ? null : "Persona: no existe.",
            string.IsNullOrEmpty(idObra) || datos.Obras.Buscar(idObra) != null ? null : "Obra: no existe.");
        if (errores.Count > 0) return Resultado<Reporte>.Error(errores);

        var personas = datos.Personal.Listar().ToDictionary(p => p.Id);
        var jornadas = datos.Jornadas.Filtrar(j => j.Fecha >= desde!.Value.Date && j.Fecha <= hasta!.Value.Date
                && (string.IsNullOrEmpty(idPersonal) || j.IdPersonal == idPersonal) && (string.IsNullOrEmpty(idObra) || j.IdObra == idObra)
                && (string.IsNullOrEmpty(tipo) || personas[j.IdPersonal].TipoPersonal == tipo))
            .Where(reglas.Definitiva).ToList();

        // Primero se suman los minutos y al final se convierten a horas
        var filas = jornadas.GroupBy(j => (j.IdPersonal, j.IdObra)).Select(g =>
        {
            var p = personas[g.Key.IdPersonal];
            return new FilaReporte(p.Documento, p.NombreCompleto, p.TipoPersonal, p.Cargo, reglas.NombreObra(g.Key.IdObra), Horas(g.Sum(j => j.MinutosNomina!.Value)), Horas(g.Sum(j => j.MinutosAdicionales)));
        }).OrderBy(f => f.Persona).ThenBy(f => f.Obra).ToList();

        string filtros = string.Join("; ", new[]
        {
            string.IsNullOrEmpty(idPersonal) ? null : "Persona: " + personas[idPersonal].NombreCompleto,
            string.IsNullOrEmpty(tipo) ? null : "Tipo: " + tipo,
            string.IsNullOrEmpty(idObra) ? null : "Obra: " + reglas.NombreObra(idObra)
        }.Where(t => t != null));
        var reporte = new Reporte(Guid.NewGuid().ToString(), actor.IdCuenta, $"{ReglasObra.Fecha(desde!.Value)} a {ReglasObra.Fecha(hasta!.Value)}", filtros == "" ? "Todas las obras y todo el personal" : filtros,
            datos.NombreCuenta(actor.IdCuenta), Reloj.Ahora, filas, Horas(jornadas.Sum(j => j.MinutosNomina!.Value)), Horas(jornadas.Sum(j => j.MinutosAdicionales)))
        {
            PorDia = Enumerable.Range(0, (hasta.Value.Date - desde.Value.Date).Days + 1).Select(d => desde.Value.Date.AddDays(d))
                .Select(d => Sumar(ReglasObra.Fecha(d), jornadas.Where(j => j.Fecha.Date == d))).ToList(),
            PorObra = jornadas.GroupBy(j => j.IdObra).Select(g => Sumar(reglas.NombreObra(g.Key), g)).OrderByDescending(h => h.Nomina).ToList(),
            PorPersona = jornadas.GroupBy(j => j.IdPersonal).Select(g => Sumar(personas[g.Key].NombreCompleto, g)).OrderByDescending(h => h.Nomina).ThenBy(h => h.Nombre).ToList(),
            Personas = jornadas.Select(j => j.IdPersonal).Distinct().Count(), Jornadas = jornadas.Count, ConAtraso = jornadas.Count(j => j.MinutosAtraso > 0)
        };
        bitacora.Registrar(actor, accion, "Reporte de horas", $"Periodo {reporte.Periodo}. {reporte.Filtros}. Filas: {filas.Count}.");
        if (filas.Count == 0) return Resultado<Reporte>.Ok("No hay jornadas con horas definitivas en ese periodo.", reporte);
        lock (generados)
        {
            generados.RemoveAll(r => r.Generado < Reloj.Ahora.AddMinutes(-MinutosVigencia));
            generados.Add(reporte);
        }
        return Resultado<Reporte>.Ok("Reporte generado.", reporte);
    }

    private static HorasDe Sumar(string nombre, IEnumerable<SCA.Datos.Entidades.Jornada> jornadas) =>
        new(nombre, Horas(jornadas.Sum(j => j.MinutosNomina!.Value)), Horas(jornadas.Sum(j => j.MinutosAdicionales)));

    private static decimal Horas(int minutos) => Math.Round(minutos / 60m, 2, MidpointRounding.AwayFromZero);

    // ---------------- RF-02.02 Exportar ----------------
    public Resultado<ArchivoGenerado> Exportar(Actor actor, string? idReporte, string? formato)
    {
        const string accion = Permisos.ExportarReporte;
        if (bitacora.SinPermiso<ArchivoGenerado>(actor, accion) is { } error) return error;
        if (formato is not ("PDF" or "XLSX")) return Resultado<ArchivoGenerado>.Error("Formato: elige PDF o XLSX.");
        Reporte? r;
        lock (generados) r = generados.FirstOrDefault(x => x.Id == idReporte && x.IdCuenta == actor.IdCuenta && x.Generado >= Reloj.Ahora.AddMinutes(-MinutosVigencia));
        if (r == null) return Resultado<ArchivoGenerado>.Error("El reporte no existe o venció. Genéralo otra vez antes de exportarlo.");
        var contenido = formato == "PDF" ? ExportadorReporte.Pdf(r) : ExportadorReporte.Xlsx(r);
        bitacora.Registrar(actor, accion, "Reporte de horas", $"Exportación en {formato}. Periodo {r.Periodo}. {r.Filtros}. Filas: {r.Filas.Count}.");
        return Resultado<ArchivoGenerado>.Ok("Reporte exportado.", new ArchivoGenerado($"Reporte_horas_{r.Periodo.Replace(" a ", "_")}.{formato.ToLower()}",
            formato == "PDF" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", contenido));
    }
}
