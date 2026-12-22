using SCA.Datos.Entidades;

namespace SCA.Logica.Servicios;

/// <summary>Los servicios del sistema, uno por cada tipo de dato. Program.cs lo arma con el repositorio elegido (Bridge).</summary>
public class Almacen
{
    public required Servicio<PersonalObra> Personal { get; init; }
    public required Servicio<Obra> Obras { get; init; }
    public required Servicio<ConfiguracionObra> Configuraciones { get; init; }
    public required Servicio<HorarioObra> Horarios { get; init; }
    public required Servicio<AsignacionObra> Asignaciones { get; init; }
    public required Servicio<CodigoQR> CodigosQR { get; init; }
    public required Servicio<Jornada> Jornadas { get; init; }
    public required Servicio<MarcacionAsistencia> Marcaciones { get; init; }
    public required Servicio<Novedad> Novedades { get; init; }
    public required Servicio<Evidencia> Evidencias { get; init; }
    public required Servicio<Rol> Roles { get; init; }
    public required Servicio<CuentaUsuario> Usuarios { get; init; }
    public required Servicio<EventoBitacora> Bitacora { get; init; }

    /// <summary>Solo una operación de escritura a la vez: así dos personas no guardan cambios que se contradigan.</summary>
    public readonly object Candado = new();

    /// <summary>Nombre de la persona, para mostrar.</summary>
    public string NombreDe(string idPersonal) => Personal.Buscar(idPersonal)?.NombreCompleto ?? "Sin registro";

    /// <summary>Nombre del titular de una cuenta: el del personal de obra o el del titular administrativo.</summary>
    public string TitularDe(CuentaUsuario cuenta) => cuenta.IdPersonal != "" ? NombreDe(cuenta.IdPersonal) : $"{cuenta.Nombres} {cuenta.Apellidos}";

    /// <summary>Titular de la cuenta que hizo una operación.</summary>
    public string NombreCuenta(string idCuenta) => Usuarios.Buscar(idCuenta) is { } c ? TitularDe(c) : "Sistema";

    /// <summary>Colaborador, Supervisor o Personal administrativo.</summary>
    public string TipoTitular(CuentaUsuario cuenta) =>
        cuenta.IdPersonal == "" ? Catalogos.Administrativo : Personal.Buscar(cuenta.IdPersonal)?.TipoPersonal ?? Catalogos.Administrativo;

    public CuentaUsuario? CuentaDe(string idPersonal) => Usuarios.Filtrar(u => u.IdPersonal == idPersonal).FirstOrDefault();

    /// <summary>
    /// Persona o titular administrativo que ya tiene ese documento, o null. La combinación tipo, país y número
    /// es única entre el personal de obra y los titulares administrativos.
    /// </summary>
    public string? DocumentoOcupado(string tipo, string numero, string pais, string idPropio)
    {
        var persona = Personal.Filtrar(p => p.Id != idPropio && p.TipoDocumento == tipo && p.PaisDocumento == pais && p.Documento == numero).FirstOrDefault();
        if (persona != null) return persona.NombreCompleto;
        var cuenta = Usuarios.Filtrar(u => u.Id != idPropio && u.IdPersonal == "" && u.TipoDocumento == tipo && u.PaisDocumento == pais && u.Documento == numero).FirstOrDefault();
        return cuenta == null ? null : TitularDe(cuenta);
    }

    /// <summary>Rol Activo de la cuenta, o null si no tiene o está Inactivo.</summary>
    public Rol? RolActivo(CuentaUsuario cuenta) => Roles.Buscar(cuenta.IdRol) is { Estado: "Activo" } rol ? rol : null;

    /// <summary>true si la cuenta está Activa y su rol Activo concede todos esos permisos.</summary>
    public bool CuentaPuede(CuentaUsuario? cuenta, params string[] permisos) =>
        cuenta?.Estado == Catalogos.CuentaActiva && RolActivo(cuenta) is { } rol && permisos.All(p => Logica.Permisos.Lista(rol.Permisos).Contains(p));
}
