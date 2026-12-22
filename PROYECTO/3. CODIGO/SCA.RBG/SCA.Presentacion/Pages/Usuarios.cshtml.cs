using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>Usuarios y roles (CU-08).</summary>
public class UsuariosModel : PaginaBase
{
    public UsuariosModel(FachadaSCA fachada) : base(fachada) { }

    // Cuenta o rol que se está editando (llega en la dirección: /Usuarios?editarUsuario=USR-001)
    [BindProperty(SupportsGet = true)] public string? EditarUsuario { get; set; }
    [BindProperty(SupportsGet = true)] public string? EditarRol { get; set; }

    public IActionResult OnPostUsuario(string correo, string rol, string idPersonal, string titular)
    {
        var r = fachada.RegistrarUsuario(correo, rol, idPersonal, titular, UrlBase);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostActualizarUsuario(string idUsuario, string correo, string titular, string rol, bool confirmaCambioRol)
    {
        var r = fachada.ActualizarUsuario(idUsuario, correo, titular, rol, confirmaCambioRol, HttpContext.Session.GetString("IdUsuario"));
        return r.Exito ? Volver(r.Exito, r.Mensaje) : Volver(false, r.Mensaje, editarUsuario: idUsuario);
    }

    public IActionResult OnPostEstado(string idUsuario)
    {
        var r = fachada.CambiarEstadoUsuario(idUsuario);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostReenviar(string idUsuario)
    {
        var r = fachada.ReenviarActivacion(idUsuario, UrlBase);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostRol(string nombre, string descripcion)
    {
        var r = fachada.CrearRol(nombre, descripcion);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostActualizarRol(string idRol, string nombre, string descripcion)
    {
        var r = fachada.ActualizarRol(idRol, nombre, descripcion);
        return r.Exito ? Volver(r.Exito, r.Mensaje) : Volver(false, r.Mensaje, editarRol: idRol);
    }

    public IActionResult OnPostPermisos(string idRol, string[] pantallas)
    {
        // Solo se aceptan pantallas del catálogo.
        var validas = pantallas.Where(p => Permisos.Catalogo.Any(c => c.Ruta == p));
        var r = fachada.ActualizarPermisos(idRol, validas, IdRolSesion);
        return r.Exito ? Volver(r.Exito, r.Mensaje) : Volver(false, r.Mensaje, editarRol: idRol);
    }

    public IActionResult OnPostEstadoRol(string idRol, string motivo)
    {
        var r = fachada.CambiarEstadoRol(idRol, motivo);
        return Avisar(r.Exito, r.Mensaje);
    }

    // Si hubo un error al editar, vuelve con el formulario de edición abierto.
    private IActionResult Volver(bool exito, string mensaje, string? editarUsuario = null, string? editarRol = null)
    {
        Mensaje = mensaje;
        MensajeOk = exito;
        return RedirectToPage(new { editarUsuario, editarRol });
    }
}
