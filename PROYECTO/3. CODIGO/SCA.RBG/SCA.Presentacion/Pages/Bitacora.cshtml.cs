using System.Text.RegularExpressions;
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
    public const int PorPagina = 20;
    public BitacoraModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarBitacora };

    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Accion { get; set; }
    public string? Texto { get; set; }
    public string? Resultado { get; set; }
    public bool Cambios { get; set; }                                  // solo los eventos que cambiaron datos
    public int Pagina { get; set; } = 1;
    [BindNever] public int Total { get; private set; }
    [BindNever] public List<EventoBitacora> Eventos { get; private set; } = new();

    protected override void Cargar()
    {
        var r = fachada.ConsultarBitacora(Actor, Desde, Hasta, Accion, Texto, Resultado);
        if (!r.Exito) { Error = r.Mensaje; return; }
        var todos = Cambios ? r.Dato!.Where(e => e.ValorNuevo != "").ToList() : r.Dato!;
        Total = todos.Count;
        Pagina = Math.Clamp(Pagina, 1, Math.Max(1, (Total + PorPagina - 1) / PorPagina));
        Eventos = todos.Skip((Pagina - 1) * PorPagina).Take(PorPagina).ToList();
    }

    /// <summary>Texto guardado, escrito para leerse: fechas sin formato técnico, permisos con su nombre y sin identificadores internos.</summary>
    public static string Legible(string texto)
    {
        if (texto == "") return "—";
        texto = Regex.Replace(texto, @"(\d{4}-\d\d-\d\d)T(\d\d:\d\d):\d\d[-+]\d\d:\d\d", "$1 $2");
        texto = Regex.Replace(texto, @"Marcación [0-9a-f-]{36}\. | [0-9a-f]{8}-[0-9a-f-]{27}", "");
        return Regex.Replace(texto, @"\b\w+\.\w+\b,?", m => Permisos.Catalogo.FirstOrDefault(p => p.Clave == m.Value.TrimEnd(',')).Nombre is { } nombre ? nombre + (m.Value.EndsWith(',') ? ", " : "") : m.Value);
    }

    /// <summary>El dato no tenía nada antes; no se muestra tachado.</summary>
    public static bool Vacio(string valor) => valor is "" or "Ninguno" || valor.StartsWith("Sin ");

    /// <summary>Módulo e ícono de una operación. «Usuarios.Gestionar» es del módulo Usuarios.</summary>
    public static (string Nombre, string Icono) Modulo(string accion) => accion.Split('.')[0] switch
    {
        "Acceso" => ("Acceso", "key-round"), "Asistencia" => ("Asistencia", "calendar-check"), "Reportes" => ("Reportes", "chart-column"), "QR" => ("Códigos QR", "qr-code"),
        "Personal" => ("Personal", "hard-hat"), "Obras" => ("Obras", "building-2"), "Novedades" => ("Novedades", "clipboard-list"), "Usuarios" => ("Usuarios", "users"),
        "Roles" => ("Roles", "shield-check"), var otro => (otro == "Bitacora" ? "Bitácora" : otro, "book-open-text")
    };
}
