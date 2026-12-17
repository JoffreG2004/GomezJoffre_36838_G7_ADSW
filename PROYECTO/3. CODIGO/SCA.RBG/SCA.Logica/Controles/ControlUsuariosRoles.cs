using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Usuarios y roles: crear cuentas con un único rol, actualizarlas (RF-08.05), activarlas e inactivarlas;
/// crear roles, actualizarlos (RF-08.08) y desactivarlos (RF-08.09).
/// </summary>
public class ControlUsuariosRoles
{
    private readonly Servicio<CuentaUsuario> usuarios;
    private readonly Servicio<Rol> roles;
    private readonly ControlAcceso acceso;     // envía el enlace de activación

    public ControlUsuariosRoles(Servicio<CuentaUsuario> usuarios, Servicio<Rol> roles, ControlAcceso acceso)
    {
        this.usuarios = usuarios;
        this.roles = roles;
        this.acceso = acceso;
    }

    public List<CuentaUsuario> ListarUsuarios() => usuarios.Listar();
    public List<Rol> ListarRoles() => roles.Listar();

    // ---------------- Cuentas ----------------

    /// <summary>La cuenta nace Pendiente y sin contraseña: el usuario la crea con el enlace de activación (RF-06.02).</summary>
    public Resultado<CuentaUsuario> RegistrarUsuario(string correo, string rol, string idPersonal, string titular, string urlBase)
    {
        if (!CorreoValido(correo)) return Resultado<CuentaUsuario>.Error("Ingresa un correo válido.");
        if (CorreoOcupado(correo, "")) return Resultado<CuentaUsuario>.Error("Ya existe una cuenta con ese correo.");
        if (!roles.Filtrar(r => r.Nombre == rol && r.Estado == "Activo").Any())
            return Resultado<CuentaUsuario>.Error("Selecciona un rol activo.");
        bool administrativa = string.IsNullOrEmpty(idPersonal);
        if (administrativa && string.IsNullOrWhiteSpace(titular))
            return Resultado<CuentaUsuario>.Error("Ingresa el nombre del titular de la cuenta administrativa.");

        var cuenta = new CuentaUsuario
        {
            Id = usuarios.SiguienteId("USR"),
            Correo = correo.Trim().ToLower(),
            Rol = rol,
            IdPersonal = idPersonal ?? "",
            Titular = administrativa ? titular.Trim() : "",
            Estado = "Pendiente"
        };
        usuarios.Agregar(cuenta);
        acceso.EnviarActivacion(cuenta, urlBase);
        return Resultado<CuentaUsuario>.Ok($"Cuenta creada en estado Pendiente. Se envió el enlace de activación a {cuenta.Correo}.", cuenta);
    }

    /// <summary>RF-08.05: cambia el correo y, en cuentas administrativas, el titular. Rol, estado y persona no cambian.</summary>
    public Resultado<CuentaUsuario> ActualizarUsuario(string idUsuario, string correo, string titular)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null) return Resultado<CuentaUsuario>.Error("No se encontró la cuenta.");
        if (!CorreoValido(correo)) return Resultado<CuentaUsuario>.Error("Ingresa un correo válido.");
        if (CorreoOcupado(correo, idUsuario)) return Resultado<CuentaUsuario>.Error("Ya existe otra cuenta con ese correo.");

        cuenta.Correo = correo.Trim().ToLower();
        if (string.IsNullOrEmpty(cuenta.IdPersonal))          // los datos del personal de obra se cambian en Personal (RF-04.02)
        {
            if (string.IsNullOrWhiteSpace(titular)) return Resultado<CuentaUsuario>.Error("El titular es obligatorio.");
            cuenta.Titular = titular.Trim();
        }
        usuarios.Actualizar(cuenta);
        return Resultado<CuentaUsuario>.Ok("Cuenta " + cuenta.Id + " actualizada.", cuenta);
    }

    public Resultado<CuentaUsuario> CambiarEstado(string idUsuario)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null) return Resultado<CuentaUsuario>.Error("No se encontró la cuenta.");
        if (cuenta.Estado == "Pendiente")
            return Resultado<CuentaUsuario>.Error("La cuenta está Pendiente: se activa con el enlace enviado al correo.");
        cuenta.Estado = cuenta.Estado == "Activa" ? "Inactiva" : "Activa";
        usuarios.Actualizar(cuenta);
        return Resultado<CuentaUsuario>.Ok(cuenta.Correo + " ahora está " + cuenta.Estado.ToLower() + ".", cuenta);
    }

    /// <summary>Vuelve a enviar el enlace de activación (por ejemplo, si el anterior venció).</summary>
    public Resultado<CuentaUsuario> ReenviarActivacion(string idUsuario, string urlBase)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null || cuenta.Estado != "Pendiente") return Resultado<CuentaUsuario>.Error("Solo se reenvía el enlace a cuentas Pendientes.");
        acceso.EnviarActivacion(cuenta, urlBase);
        return Resultado<CuentaUsuario>.Ok("Se envió un enlace de activación nuevo a " + cuenta.Correo + ".", cuenta);
    }

    // ---------------- Roles ----------------

    public Resultado<Rol> CrearRol(string nombre, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Rol>.Error("El nombre del rol es obligatorio.");
        if (NombreOcupado(nombre, "")) return Resultado<Rol>.Error("Ya existe ese rol.");
        var rol = new Rol { Id = roles.SiguienteId("ROL"), Nombre = nombre.Trim(), Descripcion = descripcion?.Trim() ?? "" };
        roles.Agregar(rol);
        return Resultado<Rol>.Ok("Rol creado: " + rol.Nombre + ".", rol);
    }

    /// <summary>
    /// RF-08.08: cambia nombre y descripción. Se conservan el Id, el estado y los permisos
    /// (los permisos se revisan por el Id del rol). Las cuentas con el rol pasan al nombre nuevo.
    /// </summary>
    public Resultado<Rol> ActualizarRol(string idRol, string nombre, string descripcion)
    {
        var rol = roles.Buscar(idRol);
        if (rol == null) return Resultado<Rol>.Error("No se encontró el rol.");
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Rol>.Error("El nombre del rol es obligatorio.");
        if (NombreOcupado(nombre, idRol)) return Resultado<Rol>.Error("Ya existe otro rol con ese nombre.");

        string anterior = rol.Nombre;
        rol.Nombre = nombre.Trim();
        rol.Descripcion = descripcion?.Trim() ?? "";
        roles.Actualizar(rol);

        foreach (var cuenta in usuarios.Filtrar(u => u.Rol == anterior))
        {
            cuenta.Rol = rol.Nombre;
            usuarios.Actualizar(cuenta);
        }
        return Resultado<Rol>.Ok("Rol " + rol.Id + " actualizado.", rol);
    }

    /// <summary>RF-08.09: desactiva un rol sin cuentas Activas ni Pendientes, con motivo. Si ya está inactivo, lo reactiva.</summary>
    public Resultado<Rol> CambiarEstadoRol(string idRol, string motivo)
    {
        var rol = roles.Buscar(idRol);
        if (rol == null) return Resultado<Rol>.Error("No se encontró el rol.");

        if (rol.Estado == "Inactivo")
        {
            rol.Estado = "Activo";
            roles.Actualizar(rol);
            return Resultado<Rol>.Ok("Rol " + rol.Nombre + " reactivado.", rol);
        }

        if (string.IsNullOrWhiteSpace(motivo)) return Resultado<Rol>.Error("Escribe el motivo para desactivar el rol.");
        int enUso = usuarios.Filtrar(u => u.Rol == rol.Nombre && (u.Estado == "Activa" || u.Estado == "Pendiente")).Count;
        if (enUso > 0)
            return Resultado<Rol>.Error($"No se puede desactivar {rol.Nombre}: {enUso} cuenta(s) Activa(s) o Pendiente(s) lo usan.");

        rol.Estado = "Inactivo";
        rol.Motivo = motivo.Trim();
        roles.Actualizar(rol);
        return Resultado<Rol>.Ok("Rol " + rol.Nombre + " desactivado. Ya no se puede asignar a cuentas nuevas.", rol);
    }

    // ---------------- Apoyo ----------------

    private static bool CorreoValido(string? correo) => !string.IsNullOrWhiteSpace(correo) && correo.Contains('@');

    private bool CorreoOcupado(string correo, string idPropio) =>
        usuarios.Filtrar(u => u.Id != idPropio && u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase)).Any();

    private bool NombreOcupado(string nombre, string idPropio) =>
        roles.Filtrar(r => r.Id != idPropio && r.Nombre.Equals(nombre.Trim(), StringComparison.OrdinalIgnoreCase)).Any();
}
