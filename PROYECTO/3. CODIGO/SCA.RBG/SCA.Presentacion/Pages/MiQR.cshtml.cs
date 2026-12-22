using SCA.Logica.Fachada;
using SCA.Presentacion.Pages.CodigosQR;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// RF-03.04: el Colaborador ve y descarga solo su propio QR Activo, con la misma credencial del RF-03.02.
/// Usa el Id de su sesión, así no puede ver el QR de otra persona; tampoco puede generarlo, reemplazarlo ni desactivarlo.
/// </summary>
public class MiQRModel : PaginaBase
{
    public MiQRModel(FachadaSCA fachada) : base(fachada) { }

    public CredencialVista Vista { get; set; } = new(null, null, "", "/", "Volver al inicio");

    public void OnGet() => Vista = ExportarModel.ArmarCredencial(this, IdPersonalSesion, "/", "Volver al inicio");
}
