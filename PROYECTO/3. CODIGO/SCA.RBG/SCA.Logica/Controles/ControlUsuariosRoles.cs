using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-08 Gestionar usuarios y roles: crear cuentas con un único rol, crear roles, activar e inactivar.</summary>
public class ControlUsuariosRoles
{
    private readonly Servicio<CuentaUsuario> usuarios;
    private readonly Servicio<Rol> roles;

    public ControlUsuariosRoles(Servicio<CuentaUsuario> usuarios, Servicio<Rol> roles)
    {
        this.usuarios = usuarios;
        this.roles = roles;
    }

    public List<CuentaUsuario> ListarUsuarios() => usuarios.Listar();
    public List<Rol> ListarRoles() => roles.Listar();

    public Resultado<CuentaUsuario> RegistrarUsuario(string correo, string rol, string idPersonal)
    {
        if (string.IsNullOrWhiteSpace(correo) || !correo.Contains('@'))
            return Resultado<CuentaUsuario>.Error("Ingresa un correo válido.");
        if (usuarios.Filtrar(u => u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase)).Any())
            return Resultado<CuentaUsuario>.Error("Ya existe una cuenta con ese correo.");
        if (!roles.Filtrar(r => r.Nombre == rol && r.Estado == "Activo").Any())
            return Resultado<CuentaUsuario>.Error("Selecciona un rol activo.");

        var cuenta = new CuentaUsuario
        {
            Id = usuarios.SiguienteId("USR"),
            Correo = correo.Trim().ToLower(),
            ClaveHash = DatosIniciales.Hash(DatosIniciales.ClaveDemo),   // clave temporal
            Rol = rol,
            IdPersonal = idPersonal ?? ""
        };
        usuarios.Agregar(cuenta);
        return Resultado<CuentaUsuario>.Ok($"Cuenta creada. Clave temporal: {DatosIniciales.ClaveDemo}", cuenta);
    }

    public Resultado<CuentaUsuario> CambiarEstado(string idUsuario)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null) return Resultado<CuentaUsuario>.Error("No se encontró la cuenta.");
        cuenta.Estado = cuenta.Estado == "Activa" ? "Inactiva" : "Activa";
        usuarios.Actualizar(cuenta);
        return Resultado<CuentaUsuario>.Ok(cuenta.Correo + " ahora está " + cuenta.Estado.ToLower() + ".", cuenta);
    }

    public Resultado<Rol> CrearRol(string nombre, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Rol>.Error("El nombre del rol es obligatorio.");
        if (roles.Filtrar(r => r.Nombre.Equals(nombre.Trim(), StringComparison.OrdinalIgnoreCase)).Any())
            return Resultado<Rol>.Error("Ya existe ese rol.");
        var rol = new Rol { Id = roles.SiguienteId("ROL"), Nombre = nombre.Trim(), Descripcion = descripcion?.Trim() ?? "" };
        roles.Agregar(rol);
        return Resultado<Rol>.Ok("Rol creado: " + rol.Nombre + ".", rol);
    }
}
