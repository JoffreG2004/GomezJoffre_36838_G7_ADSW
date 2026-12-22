using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-08 Crear (RF-08.03), asignar permisos (RF-08.04), actualizar (RF-08.08), desactivar (RF-08.09) y consultar (RF-08.11) roles.</summary>
public class RolesModel : PaginaBase
{
    public RolesModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarRoles };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public string? Estado { get; set; }
    public List<DetalleRol> Lista { get; private set; } = new();

    protected override void Cargar()
    {
        var r = fachada.ConsultarRoles(Actor, Nombre, Estado);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
    }

    public IActionResult OnPostCrear([FromForm] string? nombre, string? descripcion) => Terminar(fachada.CrearRol(Actor, nombre, descripcion));
    public IActionResult OnPostActualizar(string idRol, [FromForm] string? nombre, string? descripcion, bool confirmado) => Terminar(fachada.ActualizarRol(Actor, idRol, nombre, descripcion, confirmado));
    public IActionResult OnPostPermisos(string idRol, List<string>? claves) => Terminar(fachada.AsignarPermisos(Actor, idRol, claves ?? new()));
    public IActionResult OnPostDesactivar(string idRol, string? motivo) => Terminar(fachada.DesactivarRol(Actor, idRol, motivo));
}
