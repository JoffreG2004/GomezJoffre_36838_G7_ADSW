using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Usuarios y roles: crear cuentas con un único rol, actualizarlas (RF-08.05), cambiarles el rol (RF-08.02),
/// activarlas e inactivarlas; crear roles, actualizarlos (RF-08.08), cambiar sus permisos (RF-08.04) y desactivarlos (RF-08.09).
/// Las sesiones abiertas se cierran solas cuando cambia el rol de la cuenta o los permisos del rol (ver FachadaSCA.SelloSesion).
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
        string envio = acceso.CorreoReal
            ? $"Se envió el enlace de activación a {cuenta.Correo}."
            : "Correo no configurado: no se envió ningún correo real. El enlace quedó guardado en la carpeta CorreosEnviados.";
        return Resultado<CuentaUsuario>.Ok($"Cuenta creada en estado Pendiente. {envio}", cuenta);
    }

    /// <summary>
    /// RF-08.05: cambia el correo y, en cuentas administrativas, el titular.
    /// RF-08.02: si se elige otro rol, se cambia solo con la confirmación marcada; nadie puede cambiar el rol de su propia cuenta.
    /// </summary>
    public Resultado<CuentaUsuario> ActualizarUsuario(string idUsuario, string correo, string titular,
        string? rol = null, bool confirmaCambioRol = false, string? idUsuarioSesion = null)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null) return Resultado<CuentaUsuario>.Error("No se encontró la cuenta.");
        if (!CorreoValido(correo)) return Resultado<CuentaUsuario>.Error("Ingresa un correo válido.");
        if (CorreoOcupado(correo, idUsuario)) return Resultado<CuentaUsuario>.Error("Ya existe otra cuenta con ese correo.");

        bool cambiaRol = !string.IsNullOrEmpty(rol) && rol != cuenta.Rol;
        if (cambiaRol)
        {
            if (idUsuario == idUsuarioSesion) return Resultado<CuentaUsuario>.Error("No puedes cambiar el rol de tu propia cuenta.");
            if (!roles.Filtrar(r => r.Nombre == rol && r.Estado == "Activo").Any()) return Resultado<CuentaUsuario>.Error("Selecciona un rol activo.");
            if (!confirmaCambioRol) return Resultado<CuentaUsuario>.Error("Marca la confirmación para cambiar el rol de la cuenta.");
        }

        cuenta.Correo = correo.Trim().ToLower();
        if (string.IsNullOrEmpty(cuenta.IdPersonal))          // los datos del personal de obra se cambian en Personal (RF-04.02)
        {
            if (string.IsNullOrWhiteSpace(titular)) return Resultado<CuentaUsuario>.Error("El titular es obligatorio.");
            cuenta.Titular = titular.Trim();
        }
        string anterior = cuenta.Rol;
        if (cambiaRol) cuenta.Rol = rol!;
        usuarios.Actualizar(cuenta);
        return Resultado<CuentaUsuario>.Ok(cambiaRol
            ? $"Cuenta {cuenta.Id} actualizada. El rol pasó de {anterior} a {cuenta.Rol} y sus sesiones abiertas se cerraron."
            : "Cuenta " + cuenta.Id + " actualizada.", cuenta);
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
        string envio = acceso.CorreoReal
            ? "Se envió un enlace de activación nuevo a " + cuenta.Correo + "."
            : "Correo no configurado: no se envió ningún correo real. El enlace quedó guardado en la carpeta CorreosEnviados.";
        return Resultado<CuentaUsuario>.Ok(envio, cuenta);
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

    /// <summary>
    /// RF-08.04: reemplaza las pantallas que puede abrir el rol. Para evitar que alguien se dé más privilegios,
    /// no se pueden cambiar los permisos del rol de la propia sesión. Las sesiones con este rol se cierran.
    /// </summary>
    public Resultado<Rol> ActualizarPermisos(string idRol, IEnumerable<string> pantallas, string? idRolSesion)
    {
        var rol = roles.Buscar(idRol);
        if (rol == null) return Resultado<Rol>.Error("No se encontró el rol.");
        if (idRol == idRolSesion) return Resultado<Rol>.Error("No puedes cambiar los permisos de tu propio rol.");

        rol.Pantallas = string.Join(",", pantallas.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct());
        roles.Actualizar(rol);
        int sesiones = usuarios.Filtrar(u => u.Rol == rol.Nombre && u.Estado == "Activa").Count;
        return Resultado<Rol>.Ok($"Permisos de {rol.Nombre} actualizados. Se cerraron las sesiones de {sesiones} cuenta(s) con este rol.", rol);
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
