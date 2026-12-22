using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Archivos;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-07 Reportar novedades (RF-07.01), solicitar correcciones (RF-07.02) y decidirlas (RF-07.03).</summary>
[RequestFormLimits(MultipartBodyLengthLimit = 80 * 1024 * 1024)]
[RequestSizeLimit(80 * 1024 * 1024)]
public class NovedadesModel : PaginaBase
{
    public NovedadesModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ReportarNovedad, Permisos.ValidarNovedades };

    [FromQuery] public string? Estado { get; set; }
    public List<(PersonalObra Persona, string IdObra, string Obra)> Personas { get; private set; } = new();
    public List<DetalleNovedad> Lista { get; private set; } = new();
    public List<Jornada> Adicionales { get; private set; } = new();

    protected override void Cargar()
    {
        if (Actor.Puede(Permisos.ReportarNovedad)) Personas = fachada.PersonasAlcance(Actor);
        Lista = fachada.ListarNovedades(Actor, Estado);
        Adicionales = fachada.AdicionalesPendientes(Actor);
    }

    // La lista envía "persona|obra" en un solo campo
    private static DatosNovedad Completar(DatosNovedad d, string? personaObra)
    {
        var partes = (personaObra ?? "").Split('|');
        if (partes.Length == 2) (d.IdPersonal, d.IdObra) = (partes[0], partes[1]);
        return d;
    }

    private static List<ArchivoSubido> Leer(List<IFormFile>? archivos) => (archivos ?? new()).Select(a =>
    {
        using var memoria = new MemoryStream();
        a.CopyTo(memoria);
        return new ArchivoSubido(Path.GetFileName(a.FileName), a.ContentType, memoria.ToArray());
    }).ToList();

    public IActionResult OnPostReportar(DatosNovedad d, string? personaObra, List<IFormFile>? archivos) => Terminar(fachada.ReportarNovedad(Actor, Completar(d, personaObra), Leer(archivos)));
    public IActionResult OnPostCorregir(DatosNovedad d, string? personaObra, List<IFormFile>? archivos) => Terminar(fachada.SolicitarCorreccion(Actor, Completar(d, personaObra), Leer(archivos)));
    public IActionResult OnPostDecidir(string idNovedad, string? decision, string? observacion) => Terminar(fachada.DecidirNovedad(Actor, idNovedad, decision, observacion));
    public IActionResult OnPostAdicionales(string idJornada, string? decision, int? minutos, string? observacion) => Terminar(fachada.DecidirAdicionales(Actor, idJornada, decision, minutos, observacion));

    public IActionResult OnGetEvidencia(string id)
    {
        var r = fachada.AbrirEvidencia(Actor, id);
        if (r.Exito) return File(r.Dato.Contenido, r.Dato.Datos.TipoMime);
        Error = r.Mensaje;
        Cargar();
        return Page();
    }
}
