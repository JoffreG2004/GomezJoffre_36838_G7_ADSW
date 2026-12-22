using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-09 Consultar la asistencia propia (RF-09.01) y la del personal (RF-09.02).</summary>
public class HistorialModel : PaginaBase
{
    public const int Maximo = 60;
    public HistorialModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarPropia, Permisos.ConsultarObra, Permisos.ConsultarPersonal };

    public bool PuedePropia => Actor.Puede(Permisos.ConsultarPropia);
    public bool PuedePersonal => Actor.Puede(Permisos.ConsultarObra) || Actor.Puede(Permisos.ConsultarPersonal);
    public bool Propia { get; private set; }
    [FromQuery] public string? Ver { get; set; }
    [BindProperty(SupportsGet = true)] public FiltroHistorial Filtro { get; set; } = new();
    public List<DetalleJornada>? Lista { get; private set; }

    protected override void Cargar()
    {
        Propia = PuedePropia && (Ver != "personal" || !PuedePersonal);
        var r = Propia ? fachada.ConsultarAsistenciaPropia(Actor, Filtro.Desde, Filtro.Hasta, Filtro.Estado) : fachada.ConsultarAsistenciaPersonal(Actor, Filtro);
        if (r.Exito) Lista = r.Dato; else Error = r.Mensaje;
    }
}
