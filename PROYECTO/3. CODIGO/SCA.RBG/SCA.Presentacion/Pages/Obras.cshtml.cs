using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// CU-05 Registrar (RF-05.01), actualizar (RF-05.03), finalizar (RF-05.06) y consultar (RF-05.07) obras.
/// A la izquierda salen las obras, de 10 en 10, y a la derecha la ficha de la elegida.
/// </summary>
public class ObrasModel : PaginaBase
{
    public const int PorPagina = 10;
    public ObrasModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarObras };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public DateTime? Desde { get; set; }
    [FromQuery] public DateTime? Hasta { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public bool? ConSupervisor { get; set; }
    [FromQuery] public string? Editar { get; set; }
    [FromQuery] public string? Obra { get; set; }
    [FromQuery] public bool Crear { get; set; }
    [FromQuery] public int Pagina { get; set; } = 1;

    public int Total { get; private set; }
    public List<DetalleObra> Pagina10 { get; private set; } = new();
    /// <summary>Obra de la ficha: la que se eligió o, si no, la primera del resultado.</summary>
    public DetalleObra? Elegida { get; private set; }
    public DetalleObra? EnEdicion { get; private set; }
    /// <summary>Lo que se escribió, para no perderlo si hay un error.</summary>
    public DatosObra? Datos { get; private set; }

    protected override void Cargar()
    {
        var r = fachada.ConsultarObras(Actor, Nombre, Desde, Hasta, Estado, ConSupervisor);
        if (!r.Exito) Error ??= r.Mensaje;
        var obras = r.Dato ?? new();
        Total = obras.Count;
        Pagina = Math.Clamp(Pagina, 1, Math.Max(1, (Total + PorPagina - 1) / PorPagina));
        Pagina10 = obras.Skip((Pagina - 1) * PorPagina).Take(PorPagina).ToList();
        Elegida = obras.FirstOrDefault(o => o.Obra.Id == Obra) ?? Pagina10.FirstOrDefault();
        if (Editar != null && Actor.Puede(Permisos.GestionarObras)) EnEdicion = obras.FirstOrDefault(o => o.Obra.Id == Editar && o.Obra.Estado == "Activa");
    }

    /// <summary>Dirección que conserva la búsqueda y abre una obra.</summary>
    public string Enlace(string? obra = null, string? estado = null) => Url.Page("/Obras", new
    {
        nombre = Nombre, desde = Desde?.ToString("yyyy-MM-dd"), hasta = Hasta?.ToString("yyyy-MM-dd"), conSupervisor = ConSupervisor,
        estado = (estado ?? Estado) is { Length: > 0 } x ? x : null, pagina = estado == null && Pagina > 1 ? (int?)Pagina : null, obra
    })!;

    public IActionResult OnPostRegistrar(DatosObra d)
    {
        Datos = d;
        var r = fachada.RegistrarObra(Actor, d);
        return Terminar(r, "/Obras?obra=" + r.Dato?.Id);
    }

    public IActionResult OnPostActualizar(DatosObra d, bool confirmado)
    {
        d.Horarios.RemoveAll(h => string.IsNullOrEmpty(h.Operacion));     // "Sin cambios"
        Datos = d;
        return Terminar(fachada.ActualizarObra(Actor, Editar ?? "", d, confirmado), "/Obras?obra=" + Editar);
    }

    public IActionResult OnPostFinalizar(string idObra, bool confirmado)
    {
        Obra = idObra;     // si no se puede finalizar, la ficha sigue en la misma obra
        return Terminar(fachada.FinalizarObra(Actor, idObra, confirmado), "/Obras?obra=" + idObra);
    }
}
