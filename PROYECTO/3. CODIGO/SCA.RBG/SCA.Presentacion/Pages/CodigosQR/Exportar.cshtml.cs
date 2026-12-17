using SCA.Datos.Entidades;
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

    public PersonalObra? Persona { get; set; }
    public CodigoQR? QR { get; set; }
    public string ImagenQR { get; set; } = "";

    public void OnGet(string idPersonal)
    {
        var persona = fachada.BuscarPersona(idPersonal);
        var qr = fachada.QRActivo(idPersonal);
        if (persona == null || persona.TipoPersonal != "Colaborador" || qr == null) return;
        Persona = persona;
        QR = qr;
        ImagenQR = GeneradorQR.PngBase64(GeneradorQR.EnlaceAsistencia(Request, qr.Token));
    }
}
