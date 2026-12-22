using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-08 Crear (RF-08.01), asignar rol (RF-08.02), actualizar (RF-08.05), desactivar (RF-08.06), reactivar (RF-08.07) y consultar (RF-08.10) cuentas.</summary>
public class UsuariosModel : PaginaBase
{
    public UsuariosModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarUsuarios };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public string? Correo { get; set; }
    [FromQuery] public string? IdRol { get; set; }
    [FromQuery] public string? TipoTitular { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public string? Editar { get; set; }

    public List<DetalleUsuario> Lista { get; private set; } = new();
    public List<DetalleUsuario> Todas { get; private set; } = new();
    public List<DetalleRol> Roles { get; private set; } = new();
    public DetalleUsuario? EnEdicion { get; private set; }

    protected override void Cargar()
    {
        Roles = fachada.ConsultarRoles(Actor).Dato ?? new();
        Todas = fachada.ConsultarUsuarios(Actor).Dato ?? new();
        var r = fachada.ConsultarUsuarios(Actor, Nombre, Correo, IdRol, TipoTitular, Estado);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
        if (Editar != null && Actor.Puede(Permisos.GestionarUsuarios)) EnEdicion = Todas.FirstOrDefault(u => u.Cuenta.Id == Editar);
    }

    public IActionResult OnPostRegistrar(DatosUsuario d) => Terminar(fachada.RegistrarUsuario(Actor, d, UrlBase));
    public IActionResult OnPostReenviar(string idCuenta) => Terminar(fachada.ReenviarActivacion(Actor, idCuenta, UrlBase));
    public IActionResult OnPostRol(string? idRol, List<string>? cuentas, bool confirmado) => Terminar(fachada.AsignarRol(Actor, idRol ?? "", cuentas ?? new(), confirmado));
    public IActionResult OnPostActualizar(DatosUsuario d, bool confirmado) => Terminar(fachada.ActualizarUsuario(Actor, Editar ?? "", d, confirmado));
    public IActionResult OnPostDesactivar(string idCuenta, string? motivo) => Terminar(fachada.DesactivarUsuario(Actor, idCuenta, motivo));
    public IActionResult OnPostReactivar(string idCuenta, string? motivo) => Terminar(fachada.ReactivarUsuario(Actor, idCuenta, motivo));
    public IActionResult OnPostDesbloquear(string idCuenta) => Terminar(fachada.DesbloquearUsuario(Actor, idCuenta));
}
