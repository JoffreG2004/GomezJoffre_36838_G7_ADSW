using System.Security.Cryptography;
using System.Text;
using SCA.Datos.Entidades;

namespace SCA.Datos;

/// <summary>
/// Datos iniciales cuando la aplicación guarda en memoria.
/// </summary>
public static class DatosIniciales
{
    public const string ClaveDemo = "Rbg2026*";

    public static string Hash(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));

    public static List<PersonalObra> Personal() => new()
    {
        new() { Id = "PER-001", Nombres = "Carlos Andrade", Documento = "1712345678", TipoPersonal = "Colaborador", Funcion = "Albañilería" },
        new() { Id = "PER-002", Nombres = "María Torres", Documento = "1723456789", TipoPersonal = "Supervisor", Funcion = "Supervisión de obra" },
        new() { Id = "PER-003", Nombres = "Luis Pérez", Documento = "1734567890", TipoPersonal = "Colaborador", Funcion = "Electricidad" },
    };

    public static List<Obra> Obras() => new()
    {
        new() { Id = "OBR-001", Nombre = "Edificio Mirador, Bloque B", Ubicacion = "Quito, Cumbayá", HoraEntrada = "07:00", Latitud = -0.2016, Longitud = -78.4300 },
        new() { Id = "OBR-002", Nombre = "Galpón Industrial Sur", Ubicacion = "Quito, Quitumbe", HoraEntrada = "08:00", Latitud = -0.2930, Longitud = -78.5470 },
    };

    public static List<AsignacionObra> Asignaciones() => new()
    {
        new() { Id = "ASG-001", IdPersonal = "PER-001", IdObra = "OBR-001", FechaInicio = new DateTime(2026, 11, 2) },
        new() { Id = "ASG-002", IdPersonal = "PER-002", IdObra = "OBR-001", FechaInicio = new DateTime(2026, 11, 2) },
        new() { Id = "ASG-003", IdPersonal = "PER-003", IdObra = "OBR-002", FechaInicio = new DateTime(2026, 11, 9) },
    };

    public static List<CodigoQR> CodigosQR() => new()
    {
        new() { Id = "QR-001", IdPersonal = "PER-001", Token = "RBG-QR-7F3A-21", FechaGeneracion = new DateTime(2026, 11, 2, 9, 0, 0) },
        new() { Id = "QR-002", IdPersonal = "PER-003", Token = "RBG-QR-2B9C-47", FechaGeneracion = new DateTime(2026, 11, 9, 9, 0, 0) },
    };

    public static List<MarcacionAsistencia> Marcaciones() => new();

    public static List<Novedad> Novedades() => new()
    {
        new() { Id = "NOV-001", IdPersonal = "PER-003", Tipo = "Marcación omitida", Descripcion = "Olvidé marcar la salida el viernes a las 17:00.", Fecha = new DateTime(2026, 12, 5, 18, 0, 0),
                TipoMarcacion = "Salida", FechaHoraPropuesta = new DateTime(2026, 12, 4, 17, 0, 0) },
    };

    public static List<Rol> Roles() => new()
    {
        new() { Id = "ROL-001", Nombre = "Gerente General", Descripcion = "Gestiona personal, usuarios, QR y aprueba novedades.", Pantallas = "/Asistencia,/Reportes,/CodigosQR,/Personal,/Obras,/Novedades,/Usuarios" },
        new() { Id = "ROL-002", Nombre = "Jefe de Logística", Descripcion = "Gestiona obras y asignaciones.", Pantallas = "/Obras" },
        new() { Id = "ROL-003", Nombre = "Asistente contable", Descripcion = "Genera reportes de horas.", Pantallas = "/Reportes" },
        new() { Id = "ROL-004", Nombre = "Supervisor de obra", Descripcion = "Registra la asistencia con los QR y marca la suya por ubicación.", Pantallas = "/Asistencia,/Marcar,/Novedades" },
        new() { Id = "ROL-005", Nombre = "Colaborador", Descripcion = "Consulta su asistencia, su QR y reporta novedades.", Pantallas = "/Marcar,/MiQR,/Novedades" },
    };

    public static List<CuentaUsuario> Usuarios() => new()
    {
        new() { Id = "USR-001", Correo = "gerente@rbg.com", ClaveHash = Hash(ClaveDemo), Rol = "Gerente General", Titular = "Ramiro Bustos" },
        new() { Id = "USR-002", Correo = "logistica@rbg.com", ClaveHash = Hash(ClaveDemo), Rol = "Jefe de Logística", Titular = "Paola Gualotuña" },
        new() { Id = "USR-003", Correo = "contable@rbg.com", ClaveHash = Hash(ClaveDemo), Rol = "Asistente contable", Titular = "Sofía Herrera" },
        new() { Id = "USR-004", Correo = "supervisor@rbg.com", ClaveHash = Hash(ClaveDemo), Rol = "Supervisor de obra", IdPersonal = "PER-002" },
        new() { Id = "USR-005", Correo = "carlos.andrade@rbg.com", ClaveHash = Hash(ClaveDemo), Rol = "Colaborador", IdPersonal = "PER-001" },
    };

    /// <summary>Entrega la lista inicial que corresponde al tipo pedido.</summary>
    public static IEnumerable<T> De<T>() where T : IEntidad
    {
        object lista = typeof(T).Name switch
        {
            nameof(PersonalObra) => Personal(),
            nameof(Obra) => Obras(),
            nameof(AsignacionObra) => Asignaciones(),
            nameof(CodigoQR) => CodigosQR(),
            nameof(MarcacionAsistencia) => Marcaciones(),
            nameof(Novedad) => Novedades(),
            nameof(Rol) => Roles(),
            nameof(CuentaUsuario) => Usuarios(),
            _ => new List<T>()
        };
        return (IEnumerable<T>)lista;
    }
}
