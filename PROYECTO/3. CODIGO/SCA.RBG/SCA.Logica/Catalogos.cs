using System.Globalization;

namespace SCA.Logica;

/// <summary>Catálogos cerrados del diccionario de datos (ANX-DATOS). Un valor fuera de su catálogo se rechaza.</summary>
public static class Catalogos
{
    public const string Colaborador = "Colaborador", Supervisor = "Supervisor", Administrativo = "Personal administrativo";
    public static readonly string[] TiposPersonal = { Colaborador, Supervisor };

    public const string Cedula = "Cédula ecuatoriana";
    public static readonly string[] TiposDocumento = { Cedula, "Pasaporte", "Documento de identidad extranjero" };

    public static readonly string[] Dias = { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

    // Marcaciones, en el orden obligatorio
    public const string Entrada = "Entrada", SalidaDescanso = "Salida al descanso", RegresoDescanso = "Regreso del descanso", SalidaFinal = "Salida final";
    public static readonly string[] Marcaciones = { Entrada, SalidaDescanso, RegresoDescanso, SalidaFinal };

    // Modalidades
    public const string ModalidadQR = "QR por Supervisor", ModalidadEnlace = "Enlace personal", ModalidadSupervisor = "Cuenta autenticada del Supervisor";
    public static readonly string[] Modalidades = { ModalidadQR, ModalidadEnlace, ModalidadSupervisor };

    // Estados de la jornada
    public const string EnCurso = "En curso", EnDescanso = "En descanso", Reanudada = "Reanudada", Cerrada = "Cerrada", Incompleta = "Cerrada incompleta";
    public static readonly string[] EstadosJornada = { EnCurso, EnDescanso, Reanudada, Cerrada, Incompleta };

    // Resultado de la ubicación
    public const string Validada = "Validada", FueraRadio = "Fuera del radio", Imprecisa = "Precisión mayor a 50 m", Denegada = "Permiso denegado", PorRevalidar = "Pendiente de revalidación";

    // Estados de la cuenta
    public const string CuentaPendiente = "Pendiente de activación", CuentaActiva = "Activa", CuentaInactiva = "Inactiva";
    public static readonly string[] EstadosCuenta = { CuentaPendiente, CuentaActiva, CuentaInactiva };

    // Novedades (RF-07.01): el valor dice si la evidencia es obligatoria
    public static readonly Dictionary<string, bool> Novedades = new()
    {
        ["Ausencia"] = true, ["Omisión"] = true, ["Atraso"] = false, ["Salida anticipada"] = false,
        ["Permiso"] = true, ["Ubicación"] = true, ["Jornada incompleta"] = true, ["Otro autorizado"] = false
    };

    // Correcciones (RF-07.02): el valor dice si la evidencia es obligatoria
    public const string Modificar = "Modificar marcación", Incorporar = "Incorporar marcación", CorregirModalidad = "Corregir modalidad", CorregirUbicacion = "Corregir ubicación";
    public static readonly Dictionary<string, bool> Correcciones = new()
    {
        [Modificar] = false, [Incorporar] = true, [CorregirModalidad] = false, [CorregirUbicacion] = false
    };

    /// <summary>Países del catálogo ISO 3166-1 alfa-2, ordenados por nombre.</summary>
    public static readonly List<(string Codigo, string Nombre)> Paises = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
        .Select(c => { try { return new RegionInfo(c.Name); } catch (ArgumentException) { return null; } })
        .Where(r => r != null && r.TwoLetterISORegionName.Length == 2 && r.TwoLetterISORegionName.All(char.IsAsciiLetterUpper))
        .GroupBy(r => r!.TwoLetterISORegionName).Select(g => (g.Key, g.First()!.DisplayName))
        .OrderBy(p => p.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
}
