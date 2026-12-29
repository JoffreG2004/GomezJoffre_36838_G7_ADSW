namespace SCA.Logica;

/// <summary>
/// Matriz de permisos del sistema (RF-08.04). Cada permiso es una clave Módulo.Acción que se concede a un rol.
/// También dice qué permisos son compatibles con cada tipo de titular.
/// </summary>
public static class Permisos
{
    public const string ProcesarQR = "Asistencia.ProcesarQR", MarcarEnlace = "Asistencia.MarcarEnlace", MarcarSupervisor = "Asistencia.MarcarSupervisor",
        ConsultarPropia = "Asistencia.ConsultarPropia", ConsultarObra = "Asistencia.ConsultarObra", ConsultarPersonal = "Asistencia.ConsultarPersonal",
        AuditarUbicacion = "Asistencia.AuditarUbicacion", GenerarReporte = "Reportes.Generar", ExportarReporte = "Reportes.Exportar",
        GestionarQR = "QR.Gestionar", ExportarQR = "QR.Exportar", ConsultarQR = "QR.Consultar", VerQRPropio = "QR.VerPropio",
        GestionarPersonal = "Personal.Gestionar", VerPersonal = "Personal.Consultar", VerDocumento = "Personal.VerDocumento",
        GestionarObras = "Obras.Gestionar", AsignarPersonal = "Obras.Asignar", ConsultarObras = "Obras.Consultar",
        ReportarNovedad = "Novedades.Reportar", SolicitarCorreccion = "Novedades.SolicitarCorreccion", ValidarNovedades = "Novedades.Validar",
        GestionarUsuarios = "Usuarios.Gestionar", ConsultarUsuarios = "Usuarios.Consultar", GestionarRoles = "Roles.Gestionar", ConsultarRoles = "Roles.Consultar",
        ConsultarBitacora = "Bitacora.Consultar";

    /// <summary>Todos los permisos que se pueden conceder, con lo que permiten hacer.</summary>
    public static readonly (string Clave, string Nombre)[] Catalogo =
    {
        (ProcesarQR, "Procesar el QR de los colaboradores de su obra"),
        (MarcarSupervisor, "Registrar la asistencia propia del Supervisor"),
        (MarcarEnlace, "Marcar con el enlace personal"),
        (ConsultarPropia, "Consultar la asistencia propia"),
        (ConsultarObra, "Consultar la asistencia de las obras que supervisa"),
        (ConsultarPersonal, "Consultar la asistencia de todo el personal"),
        (AuditarUbicacion, "Ver las coordenadas exactas (auditoría de ubicación)"),
        (GenerarReporte, "Generar reportes de horas"),
        (ExportarReporte, "Exportar reportes de horas"),
        (GestionarQR, "Generar, reemplazar y desactivar códigos QR"),
        (ExportarQR, "Exportar códigos QR"),
        (ConsultarQR, "Consultar el estado de los códigos QR"),
        (VerQRPropio, "Ver y descargar su propio código QR"),
        (GestionarPersonal, "Registrar, actualizar, inactivar y reactivar personal"),
        (VerPersonal, "Consultar personal de obra"),
        (VerDocumento, "Ver el número de documento completo"),
        (GestionarObras, "Registrar, actualizar y finalizar obras"),
        (AsignarPersonal, "Asignar, reasignar y retirar personal"),
        (ConsultarObras, "Consultar obras y asignaciones"),
        (ReportarNovedad, "Reportar novedades"),
        (SolicitarCorreccion, "Solicitar correcciones de marcación"),
        (ValidarNovedades, "Aprobar o rechazar solicitudes y horas adicionales"),
        (GestionarUsuarios, "Crear, actualizar, desactivar y reactivar cuentas"),
        (ConsultarUsuarios, "Consultar cuentas"),
        (GestionarRoles, "Crear, actualizar y desactivar roles, y cambiar permisos"),
        (ConsultarRoles, "Consultar roles"),
        (ConsultarBitacora, "Consultar la bitácora"),
    };

    /// <summary>Nombre de cada módulo, en el orden en que se muestra. El módulo es la primera parte de la clave.</summary>
    private static readonly (string Clave, string Nombre)[] modulos =
    {
        ("Asistencia", "Asistencia"), ("Reportes", "Reportes de horas"), ("QR", "Códigos QR"), ("Personal", "Personal de obra"), ("Obras", "Obras y asignaciones"),
        ("Novedades", "Novedades y correcciones"), ("Usuarios", "Usuarios"), ("Roles", "Roles y permisos"), ("Bitacora", "Bitácora")
    };

    /// <summary>El catálogo agrupado por módulo (RF-08.04): cada módulo con sus acciones.</summary>
    public static readonly (string Clave, string Nombre, (string Clave, string Nombre)[] Acciones)[] PorModulo =
        modulos.Select(m => (m.Clave, m.Nombre, Catalogo.Where(p => p.Clave.StartsWith(m.Clave + ".")).ToArray())).ToArray();

    // Lo que puede tener cada tipo de titular. Un Colaborador nunca registra a terceros (RF-08.02).
    private static readonly string[] deColaborador = { MarcarEnlace, ConsultarPropia, VerQRPropio, ReportarNovedad, SolicitarCorreccion };
    private static readonly string[] deSupervisor = { ProcesarQR, MarcarSupervisor, ConsultarPropia, ConsultarObra, ReportarNovedad, SolicitarCorreccion };

    /// <summary>Permisos que necesita la cuenta de un Supervisor para ser asignado a una obra (RF-05.02).</summary>
    public static readonly string[] MinimosSupervisor = { ProcesarQR, MarcarSupervisor, ConsultarObra };

    /// <summary>Permisos que mantienen la administración del sistema: siempre debe quedar una cuenta Activa con ellos.</summary>
    public static readonly string[] Administracion = { GestionarUsuarios, GestionarRoles };

    public static string[] Lista(string permisos) => permisos.Split(',', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Permisos de la lista que no puede tener ese tipo de titular. Vacío = compatible.</summary>
    public static List<string> Incompatibles(string permisos, string tipoTitular)
    {
        var admitidos = tipoTitular switch
        {
            Catalogos.Colaborador => deColaborador,
            Catalogos.Supervisor => deSupervisor,
            _ => Catalogo.Select(p => p.Clave).Except(deColaborador).Except(deSupervisor).ToArray()   // titular administrativo
        };
        return Lista(permisos).Except(admitidos).ToList();
    }
}
