using Microsoft.AspNetCore.Mvc;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-08 Gestionar usuarios y roles.</summary>
public class UsuariosModel : PaginaBase
{
    public UsuariosModel(FachadaSCA fachada) : base(fachada) { }

    public IActionResult OnPostUsuario(string correo, string rol, string idPersonal)
    {
        var r = fachada.RegistrarUsuario(correo, rol, idPersonal);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostEstado(string idUsuario)
    {
        var r = fachada.CambiarEstadoUsuario(idUsuario);
        return Avisar(r.Exito, r.Mensaje);
    }

    public IActionResult OnPostRol(string nombre, string descripcion)
    {
        var r = fachada.CrearRol(nombre, descripcion);
        return Avisar(r.Exito, r.Mensaje);
    }
}
