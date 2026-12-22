using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Rol con sus permisos y la cantidad de cuentas en cada estado (RF-08.11).</summary>
public record DetalleRol(Rol Rol, List<string> Permisos, int Activas, int Pendientes, int Inactivas);

/// <summary>CU-08 Gestionar Roles. Un rol nuevo no tiene permisos: lo que no está concedido se deniega.</summary>
public class ControlRoles
{
    private const string Accion = Permisos.GestionarRoles;
    private readonly Almacen datos;
    private readonly ControlBitacora bitacora;
    private readonly ControlUsuarios usuarios;

    public ControlRoles(Almacen datos, ControlBitacora bitacora, ControlUsuarios usuarios)
    {
        this.datos = datos;
        this.bitacora = bitacora;
        this.usuarios = usuarios;
    }

    private List<string> Revisar(string? nombre, string? descripcion, string idPropio)
    {
        var errores = Validar.Errores(Validar.NombreRol(nombre), Validar.Texto("Descripción", descripcion, 10, 250));
        if (datos.Roles.Filtrar(r => r.Id != idPropio && r.Estado == "Activo").Any(r => Validar.MismoNombre(r.Nombre, nombre ?? ""))) errores.Add("Nombre del rol: ya existe un rol Activo con ese nombre.");
        return errores;
    }

    // ---------------- RF-08.03 Crear ----------------
    public Resultado<Rol> Crear(Actor actor, string? nombre, string? descripcion)
    {
        if (bitacora.SinPermiso<Rol>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            if (Revisar(nombre, descripcion, "") is { Count: > 0 } errores) return Resultado<Rol>.Error(errores);
            var rol = new Rol { Id = Servicio<Rol>.NuevoId(), Nombre = Validar.Limpiar(nombre), Descripcion = Validar.Limpiar(descripcion), FechaCreacion = Reloj.Ahora, IdResponsable = actor.IdCuenta };
            datos.Roles.Agregar(rol);
            bitacora.Registrar(actor, Accion, rol.Nombre, "Creación de rol sin permisos.", new[] { new Cambio("Nombre", "Sin registro", rol.Nombre), new Cambio("Descripción", "Sin registro", rol.Descripcion) });
            return Resultado<Rol>.Ok($"Rol {rol.Nombre} creado: Activo y sin permisos. Defínelos antes de asignarlo.", rol);
        }
    }

    // ---------------- RF-08.08 Actualizar ----------------
    public Resultado<Rol> Actualizar(Actor actor, string idRol, string? nombre, string? descripcion, bool confirmado)
    {
        if (bitacora.SinPermiso<Rol>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var rol = datos.Roles.Buscar(idRol);
            if (rol == null) return Resultado<Rol>.Error("El rol no existe.");
            if (Revisar(nombre, descripcion, idRol) is { Count: > 0 } errores) return Resultado<Rol>.Error(errores);
            var cambios = new Cambio[] { new("Nombre", rol.Nombre, Validar.Limpiar(nombre)), new("Descripción", rol.Descripcion, Validar.Limpiar(descripcion)) }.Where(c => c.Anterior != c.Nuevo).ToList();
            if (cambios.Count == 0) return Resultado<Rol>.Error("No hay cambios: modifica el nombre o la descripción.");
            if (!confirmado) return Resultado<Rol>.Confirmar($"Revisa los cambios del rol {rol.Nombre} antes de guardarlos.", cambios);
            rol.Nombre = Validar.Limpiar(nombre);
            rol.Descripcion = Validar.Limpiar(descripcion);
            datos.Roles.Actualizar(rol);
            bitacora.Registrar(actor, Accion, rol.Nombre, "Actualización de rol.", cambios);
            return Resultado<Rol>.Ok($"Rol {rol.Nombre} actualizado. Sus permisos y usuarios no cambiaron.", rol);
        }
    }

    // ---------------- RF-08.04 Asignar permisos ----------------
    public Resultado<Rol> AsignarPermisos(Actor actor, string idRol, List<string> claves)
    {
        if (bitacora.SinPermiso<Rol>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var rol = datos.Roles.Buscar(idRol);
            if (rol?.Estado != "Activo") return Resultado<Rol>.Error("Rol: elige un rol Activo.");
            if (claves.Any(c => !Permisos.Catalogo.Any(p => p.Clave == c))) return bitacora.Rechazar<Rol>(actor, Accion, rol.Nombre, "Permisos: hay un permiso que no existe en la matriz. No se hizo ningún cambio.");
            string nuevos = string.Join(",", Permisos.Catalogo.Select(p => p.Clave).Where(claves.Contains));
            string[] antes = Permisos.Lista(rol.Permisos), despues = Permisos.Lista(nuevos);
            if (antes.ToHashSet().SetEquals(despues)) return Resultado<Rol>.Error("No hay cambios en los permisos.");

            var cuentas = datos.Usuarios.Filtrar(c => c.IdRol == idRol);
            var causas = cuentas.Select(c => (Titular: datos.TitularDe(c), Tipo: datos.TipoTitular(c), Cuenta: c)).Select(x =>
                Permisos.Incompatibles(nuevos, x.Tipo).Count > 0 ? $"{x.Titular} es {x.Tipo} y no puede tener: {string.Join(", ", Permisos.Incompatibles(nuevos, x.Tipo).Select(Nombre))}."
                : x.Tipo == Catalogos.Supervisor && usuarios.TieneAsignacion(x.Cuenta.IdPersonal) && Permisos.MinimosSupervisor.Except(despues).Any() ? $"{x.Titular} es Supervisor con una obra asignada y necesita: {string.Join(", ", Permisos.MinimosSupervisor.Except(despues).Select(Nombre))}."
                : null).Where(x => x != null).ToList();
            if (cuentas.Any(c => c.Id == actor.IdCuenta) && despues.Except(antes).Any()) causas.Add("Tienes este rol: no puedes aumentar tus propios permisos.");
            if (!usuarios.QuedaAdministrador(c => c.IdRol == idRol ? nuevos : datos.RolActivo(c)?.Permisos)) causas.Add("El sistema se quedaría sin una cuenta que administre usuarios y roles.");
            if (causas.Count > 0) return bitacora.Rechazar<Rol>(actor, Accion, rol.Nombre, string.Join(" ", causas));

            string anteriores = rol.Permisos;
            rol.Permisos = nuevos;
            datos.Roles.Actualizar(rol);
            bitacora.Registrar(actor, Accion, rol.Nombre, $"Cambio de permisos. Cuentas afectadas: {cuentas.Count}.", new[] { new Cambio("Permisos", anteriores == "" ? "Ninguno" : anteriores, nuevos == "" ? "Ninguno" : nuevos) });
            return Resultado<Rol>.Ok($"Permisos de {rol.Nombre} guardados: {despues.Length}." + (despues.Length == 0 ? " Aviso: el rol no habilita ninguna función." : "") + (cuentas.Count > 0 ? " Sus usuarios deben volver a iniciar sesión." : ""), rol);
        }
    }

    private static string Nombre(string clave) => Permisos.Catalogo.First(p => p.Clave == clave).Nombre.ToLower();

    // ---------------- RF-08.09 Desactivar ----------------
    public Resultado<Rol> Desactivar(Actor actor, string idRol, string? motivo)
    {
        if (bitacora.SinPermiso<Rol>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var rol = datos.Roles.Buscar(idRol);
            if (rol?.Estado != "Activo") return Resultado<Rol>.Error("El rol no existe o ya está Inactivo.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<Rol>.Error(falta);
            var usan = datos.Usuarios.Filtrar(c => c.IdRol == idRol && c.Estado != Catalogos.CuentaInactiva).Select(c => $"{datos.TitularDe(c)} ({c.Estado})").ToList();
            if (usan.Count > 0) return bitacora.Rechazar<Rol>(actor, Accion, rol.Nombre, $"No se puede desactivar {rol.Nombre}. Primero reasigna a: {string.Join(", ", usan)}.");
            rol.Estado = "Inactivo";
            rol.MotivoDesactivacion = Validar.Limpiar(motivo);
            datos.Roles.Actualizar(rol);
            bitacora.Registrar(actor, Accion, rol.Nombre, "Desactivación de rol. Motivo: " + rol.MotivoDesactivacion, new[] { new Cambio("Estado", "Activo", "Inactivo") });
            return Resultado<Rol>.Ok($"Rol {rol.Nombre} desactivado. Conserva sus permisos e historial, pero ya no se puede asignar.", rol);
        }
    }

    // ---------------- RF-08.11 Consultar ----------------
    public Resultado<List<DetalleRol>> Consultar(Actor actor, string? nombre, string? estado)
    {
        if (bitacora.SinPermiso<List<DetalleRol>>(actor, Permisos.ConsultarRoles) is { } error) return error;
        var errores = Validar.Errores(Validar.Limpiar(nombre).Length <= 50 ? null : "Nombre: máximo 50 caracteres.", string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, new[] { "Activo", "Inactivo" }));
        if (errores.Count > 0) return Resultado<List<DetalleRol>>.Error(errores);
        var cuentas = datos.Usuarios.Listar();
        var lista = datos.Roles.Filtrar(r => Validar.Contiene(r.Nombre, nombre) && (string.IsNullOrEmpty(estado) || r.Estado == estado)).OrderBy(r => r.Estado).ThenBy(r => r.Nombre)
            .Select(r => new DetalleRol(r, Permisos.Lista(r.Permisos).ToList(), Contar(r, Catalogos.CuentaActiva), Contar(r, Catalogos.CuentaPendiente), Contar(r, Catalogos.CuentaInactiva))).ToList();
        return Resultado<List<DetalleRol>>.Ok("", lista);

        int Contar(Rol r, string estadoCuenta) => cuentas.Count(c => c.IdRol == r.Id && c.Estado == estadoCuenta);
    }
}
