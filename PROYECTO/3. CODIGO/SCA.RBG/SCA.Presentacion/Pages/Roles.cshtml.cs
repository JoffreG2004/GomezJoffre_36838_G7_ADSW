using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// CU-08 Roles. A la izquierda se elige el rol; a la derecha están sus permisos por módulo y las personas que lo tienen.
/// Crear (RF-08.03), asignar permisos (RF-08.04), asignar personas (RF-08.02), actualizar (RF-08.08), desactivar (RF-08.09) y consultar (RF-08.11).
/// </summary>
public class RolesModel : PaginaBase
{
    public RolesModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarRoles };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery(Name = "rol")] public string? IdElegido { get; set; }

    /// <summary>Nombre que se busca entre las personas que pueden recibir el rol.</summary>
    [FromQuery] public string? Persona { get; set; }

    public List<DetalleRol> Lista { get; private set; } = new();
    public DetalleRol? Elegido { get; private set; }

    /// <summary>Cuentas que ya tienen el rol elegido.</summary>
    public List<DetalleUsuario> Personas { get; private set; } = new();

    /// <summary>Cuentas que pueden recibir el rol: no están inactivas y su tipo de titular admite todos sus permisos (RF-08.02).</summary>
    public List<DetalleUsuario> Elegibles { get; private set; } = new();

    /// <summary>Cuentas que no pueden recibir el rol porque su tipo de titular no admite alguno de sus permisos.</summary>
    public List<DetalleUsuario> NoCompatibles { get; private set; } = new();

    /// <summary>Permisos marcados: los que se intentaron guardar, si hubo un error, o los que tiene el rol.</summary>
    public List<string> Marcados { get; private set; } = new();

    protected override void Cargar()
    {
        var r = fachada.ConsultarRoles(Actor, Nombre, Estado);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
        Elegido = Lista.FirstOrDefault(d => d.Rol.Id == IdElegido) ?? Lista.FirstOrDefault();
        if (Elegido == null) return;

        bool guardando = Request.HasFormContentType && Request.Query["handler"] == "Permisos";
        Marcados = guardando ? Request.Form["claves"].Select(c => c ?? "").ToList() : Elegido.Permisos;

        if (!Actor.Puede(Permisos.ConsultarUsuarios)) return;
        var cuentas = fachada.ConsultarUsuarios(Actor).Dato ?? new();
        Personas = cuentas.Where(u => u.Cuenta.IdRol == Elegido.Rol.Id).ToList();
        var otras = cuentas.Where(u => u.Cuenta.IdRol != Elegido.Rol.Id && u.Cuenta.Estado != Catalogos.CuentaInactiva)
            .OrderBy(u => u.Cuenta.IdRol != "").ToLookup(u => Permisos.Incompatibles(Elegido.Rol.Permisos, u.TipoTitular).Count == 0);
        Elegibles = otras[true].Where(u => Validar.Contiene(u.Titular, Persona)).ToList();                    // primero las que todavía no tienen rol
        NoCompatibles = otras[false].ToList();
    }

    /// <summary>Termina la operación y vuelve al mismo rol.</summary>
    private IActionResult TerminarEn<T>(Resultado<T> r, string idRol) => Terminar(r, "/Roles?rol=" + Uri.EscapeDataString(idRol));

    public IActionResult OnPostCrear([FromForm] string? nombre, [FromForm] string? descripcion)
    {
        var r = fachada.CrearRol(Actor, nombre, descripcion);
        return TerminarEn(r, r.Dato?.Id ?? "");
    }
    public IActionResult OnPostActualizar(string idRol, [FromForm] string? nombre, [FromForm] string? descripcion, bool confirmado) => TerminarEn(fachada.ActualizarRol(Actor, idRol, nombre, descripcion, confirmado), idRol);
    public IActionResult OnPostPermisos(string idRol, List<string>? claves) => TerminarEn(fachada.AsignarPermisos(Actor, idRol, claves ?? new()), idRol);
    public IActionResult OnPostPersonas(string idRol, List<string>? cuentas, bool confirmado) => TerminarEn(fachada.AsignarRol(Actor, idRol, cuentas ?? new(), confirmado), idRol);
    public IActionResult OnPostDesactivar(string idRol, string? motivo) => TerminarEn(fachada.DesactivarRol(Actor, idRol, motivo), idRol);
}
