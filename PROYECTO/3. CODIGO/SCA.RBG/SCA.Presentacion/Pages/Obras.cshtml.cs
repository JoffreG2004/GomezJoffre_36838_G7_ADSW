using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>CU-05 Registrar (RF-05.01), actualizar (RF-05.03), finalizar (RF-05.06) y consultar (RF-05.07) obras.</summary>
public class ObrasModel : PaginaBase
{
    public ObrasModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarObras };

    [FromQuery] public string? Nombre { get; set; }
    [FromQuery] public DateTime? Desde { get; set; }
    [FromQuery] public DateTime? Hasta { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public bool? ConSupervisor { get; set; }
    [FromQuery] public string? Editar { get; set; }

    public List<DetalleObra> Lista { get; private set; } = new();
    public DetalleObra? EnEdicion { get; private set; }
    /// <summary>Lo que se escribió, para no perderlo si hay un error.</summary>
    public DatosObra? Datos { get; private set; }

    protected override void Cargar()
    {
        var r = fachada.ConsultarObras(Actor, Nombre, Desde, Hasta, Estado, ConSupervisor);
        if (r.Exito) Lista = r.Dato!; else Error ??= r.Mensaje;
        if (Editar != null && Actor.Puede(Permisos.GestionarObras)) EnEdicion = Lista.FirstOrDefault(o => o.Obra.Id == Editar && o.Obra.Estado == "Activa");
    }

    public IActionResult OnPostRegistrar(DatosObra d)
    {
        Datos = d;
        return Terminar(fachada.RegistrarObra(Actor, d));
    }

    public IActionResult OnPostActualizar(DatosObra d, bool confirmado)
    {
        d.Horarios.RemoveAll(h => string.IsNullOrEmpty(h.Operacion));     // "Sin cambios"
        Datos = d;
        return Terminar(fachada.ActualizarObra(Actor, Editar ?? "", d, confirmado));
    }

    public IActionResult OnPostFinalizar(string idObra, bool confirmado) => Terminar(fachada.FinalizarObra(Actor, idObra, confirmado));
}
