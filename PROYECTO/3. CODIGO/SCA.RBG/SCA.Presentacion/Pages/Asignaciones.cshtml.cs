using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-05 Asignar (RF-05.02), reasignar (RF-05.04), retirar (RF-05.05) y consultar (RF-05.08) asignaciones.</summary>
public class AsignacionesModel : PaginaBase
{
    public AsignacionesModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarObras };

    [FromQuery] public string? IdPersonal { get; set; }
    [FromQuery] public string? Tipo { get; set; }
    [FromQuery] public string? IdObra { get; set; }
    [FromQuery] public DateTime? Desde { get; set; }
    [FromQuery] public DateTime? Hasta { get; set; }
    [FromQuery] public string? Estado { get; set; }

    public List<DetalleAsignacion> Lista { get; private set; } = new();
    public List<PersonalObra> Personas { get; private set; } = new();
    public List<PersonalObra> Asignables { get; private set; } = new();
    public List<DetalleObra> Obras { get; private set; } = new();
    public IEnumerable<DetalleObra> Activas => Obras.Where(o => o.Obra.Estado == "Activa");

    protected override void Cargar()
    {
        Obras = fachada.ConsultarObras(Actor).Dato ?? new();
        Asignables = fachada.PersonalAsignable(Actor);
        Personas = (fachada.ConsultarAsignaciones(Actor).Dato ?? new()).Select(d => d.Persona).DistinctBy(p => p.Id).OrderBy(p => p.NombreCompleto).ToList();
        var r = fachada.ConsultarAsignaciones(Actor, IdPersonal, Tipo, IdObra, Desde, Hasta, Estado);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
    }

    public IActionResult OnPostAsignar(string? idPersonal, string? idObra, DateTime? desde, DateTime? hasta, string? funcion) => Terminar(fachada.AsignarPersonal(Actor, idObra ?? "", idPersonal ?? "", desde, hasta, funcion));
    public IActionResult OnPostReasignar(string idAsignacion, string? idObraDestino, DateTime? desde, string? funcion) => Terminar(fachada.ReasignarPersonal(Actor, idAsignacion, idObraDestino ?? "", desde, funcion));
    public IActionResult OnPostRetirar(string idAsignacion, DateTime? fecha, string? motivo) => Terminar(fachada.RetirarPersonal(Actor, idAsignacion, fecha, motivo));
}
