using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-04 Registrar, actualizar, inactivar, reactivar y consultar personal de obra (RF-04.01 a RF-04.05).</summary>
public class PersonalModel : PaginaBase
{
    public PersonalModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.VerPersonal };

    [FromQuery] public string? Buscar { get; set; }              // nombre, o documento si lleva algún número
    [FromQuery] public string? Tipo { get; set; }
    [FromQuery] public string? Cargo { get; set; }
    [FromQuery] public string? IdObra { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public string? Editar { get; set; }

    public List<DetallePersona> Lista { get; private set; } = new();
    public List<(string Id, string Nombre)> Obras { get; private set; } = new();
    public List<string> Cargos { get; private set; } = new();      // sugerencias: los cargos que ya se usan
    public PersonalObra? EnEdicion { get; private set; }

    protected override void Cargar()
    {
        Obras = fachada.ObrasFiltro(Actor);
        bool esDocumento = Buscar?.Any(char.IsDigit) == true;
        var r = fachada.ConsultarPersonal(Actor, esDocumento ? null : Buscar, esDocumento ? Buscar : null, Tipo, Cargo, IdObra, Estado);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
        Cargos = (fachada.ConsultarPersonal(Actor, null, null, null, null, null, null).Dato ?? new()).Select(d => d.Persona.Cargo).Distinct().Order().ToList();
        if (Editar != null && Actor.Puede(Permisos.GestionarPersonal)) EnEdicion = Lista.FirstOrDefault(d => d.Persona.Id == Editar)?.Persona;
    }

    public IActionResult OnPostRegistrar(DatosPersona d) => Terminar(fachada.RegistrarPersonal(Actor, d));
    public IActionResult OnPostActualizar(DatosPersona d, bool confirmado) => Terminar(fachada.ActualizarPersonal(Actor, Editar ?? "", d, confirmado));
    public IActionResult OnPostInactivar(string idPersonal, string? motivo) => Terminar(fachada.InactivarPersonal(Actor, idPersonal, motivo));
    public IActionResult OnPostReactivar(string idPersonal, string? motivo) => Terminar(fachada.ReactivarPersonal(Actor, idPersonal, motivo));
}
