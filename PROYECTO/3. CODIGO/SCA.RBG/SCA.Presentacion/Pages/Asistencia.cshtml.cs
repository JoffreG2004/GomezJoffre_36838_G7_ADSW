using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Logica.Observador;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// RF-01.05: el Supervisor escanea con la cámara el QR de los Colaboradores de su obra.
/// La marcación la envía js/marcar.js; aquí se cargan las obras y el tablero (observador) de los últimos check-in.
/// </summary>
public class AsistenciaModel : PaginaBase
{
    private readonly IConfiguration config;
    public AsistenciaModel(FachadaSCA fachada, IConfiguration config) : base(fachada) => this.config = config;
    protected override string[] Requiere => new[] { Permisos.ProcesarQR };

    public List<SituacionMarcacion> Obras { get; private set; } = new();
    public List<EventoCheckIn> CheckIns { get; private set; } = new();
    public int Ultimo => CheckIns.FirstOrDefault()?.Numero ?? 0;
    public List<(string Nombre, string Token)> Demo { get; private set; } = new();
    public string? DireccionCelular { get; private set; }

    protected override void Cargar()
    {
        Obras = fachada.Situacion(Actor);
        CheckIns = fachada.UltimosCheckIn(Actor);
        if (RedLocal.EsEstaComputadora(HttpContext)) DireccionCelular = RedLocal.Direccion();
        // Solo para la exposición, cuando no hay una cámara a mano (ModoDemostracion en appsettings)
        if (config.GetValue<bool>("ModoDemostracion")) Demo = fachada.QRParaDemostracion(Actor);
    }
}
