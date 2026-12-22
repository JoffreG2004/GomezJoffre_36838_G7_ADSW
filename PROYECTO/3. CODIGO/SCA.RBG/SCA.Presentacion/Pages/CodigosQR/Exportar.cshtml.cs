using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages.CodigosQR;

/// <summary>
/// RF-03.02: credencial del QR Activo de un Colaborador, lista para descargar en PNG o PDF.
/// Muestra la imagen, los nombres, "Colaborador", el estado y la fecha; no muestra el token ni otros datos personales.
/// </summary>
public class ExportarModel : PaginaBase
{
    public ExportarModel(FachadaSCA fachada) : base(fachada) { }

    public CredencialVista Vista { get; set; } = new(null, null, "", "/CodigosQR", "Volver a Códigos QR");

    public void OnGet(string idPersonal) => Vista = ArmarCredencial(this, idPersonal, "/CodigosQR", "Volver a Códigos QR");

    /// <summary>Arma la credencial si la persona es Colaborador y tiene un QR Activo.</summary>
    public static CredencialVista ArmarCredencial(PaginaBase pagina, string idPersonal, string volver, string texto)
    {
        var persona = pagina.Fachada.BuscarPersona(idPersonal);
        var qr = pagina.Fachada.QRActivo(idPersonal);
        if (persona == null || persona.TipoPersonal != "Colaborador" || qr == null) return new(null, null, "", volver, texto);
        return new(persona, qr, GeneradorQR.PngBase64(GeneradorQR.EnlaceAsistencia(pagina.Request, qr.Token)), volver, texto);
    }
}
