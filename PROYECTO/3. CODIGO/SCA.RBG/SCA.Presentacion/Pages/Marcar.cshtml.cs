using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// CU-01, modalidad por ubicación: el colaborador marca desde su propia cuenta
/// y el sistema revisa que esté a menos de 200 m de su obra.
/// </summary>
public class MarcarModel : PaginaBase
{
    public MarcarModel(FachadaSCA fachada) : base(fachada) { }

    public Obra? MiObra { get; private set; }
    public List<MarcacionAsistencia> Hoy { get; private set; } = new();

    public void OnGet()
    {
        MiObra = fachada.ObraVigenteDe(IdPersonalSesion);
        Hoy = fachada.MarcacionesDeHoy(IdPersonalSesion);
    }

    public IActionResult OnPost(string latitud, string longitud)
    {
        var r = fachada.RegistrarPorUbicacion(IdPersonalSesion, Numero(latitud), Numero(longitud));
        return Avisar(r.Exito, r.Mensaje);
    }
}
