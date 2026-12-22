using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SCA.Datos.Entidades;
using SCA.Logica;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>RNF-15 Consultar las operaciones registradas. Solo lectura.</summary>
[BindProperties(SupportsGet = true)]
public class BitacoraModel : PaginaBase
{
    public const int Maximo = 200;
    public BitacoraModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarBitacora };

    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Accion { get; set; }
    public string? Texto { get; set; }
    public string? Resultado { get; set; }
    [BindNever] public List<EventoBitacora> Eventos { get; private set; } = new();

    protected override void Cargar()
    {
        var r = fachada.ConsultarBitacora(Actor, Desde, Hasta, Accion, Texto, Resultado);
        if (r.Exito) Eventos = r.Dato!; else Error = r.Mensaje;
    }
}
