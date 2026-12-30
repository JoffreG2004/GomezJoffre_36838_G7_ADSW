using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Html;

namespace SCA.Presentacion.Utilidades;

/// <summary>Íconos y recuadros de la interfaz. Los dibujos están en wwwroot/img/iconos.svg.</summary>
public static class Icono
{
    // Cambia cuando cambia el archivo, para que el navegador no use los dibujos anteriores
    private static readonly long version = File.GetLastWriteTimeUtc(Path.Combine("wwwroot", "img", "iconos.svg")).Ticks;

    /// <summary>Ícono decorativo: el texto que lo acompaña dice lo mismo, por eso el lector de pantalla no lo lee.</summary>
    public static IHtmlContent De(string nombre) =>
        new HtmlString($"<svg class=\"ico\" aria-hidden=\"true\"><use href=\"/img/iconos.svg?v={version}#{nombre}\"></use></svg>");

    /// <summary>Ícono de cada opción del menú.</summary>
    public static IHtmlContent DeRuta(string ruta) => De(ruta switch
    {
        "/" => "layout-grid", "/Asistencia" => "scan-line", "/Marcar" => "calendar-check", "/Historial" => "history",
        "/Novedades" => "clipboard-list", "/MiQR" or "/CodigosQR" => "qr-code", "/Reportes" => "chart-no-axes-combined",
        "/Personal" => "hard-hat", "/Obras" => "building-2", "/Asignaciones" => "user-round-check", "/Usuarios" => "users",
        "/Roles" => "shield-check", _ => "book-open-text"
    });

    /// <summary>Las tres barras rojas que acompañan a los títulos.</summary>
    public static readonly IHtmlContent Barras = new HtmlString("<span class=\"barras\" aria-hidden=\"true\"><i></i><i></i><i></i></span>");

    /// <summary>Archivo de la foto según el nombre: "María Torres" es /img/personas/maria-torres.webp.</summary>
    public static string ArchivoFoto(string nombre)
    {
        var sinTildes = nombre.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return "/img/personas/" + string.Concat(sinTildes.Select(c => char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-')) + ".webp";
    }

    /// <summary>Iniciales de una persona sin foto: "María José Torres" es MT.</summary>
    public static string Iniciales(string nombre)
    {
        var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return partes.Length switch
        {
            0 => "",
            1 => partes[0][..1],
            2 or 3 => $"{partes[0][0]}{partes[^1][0]}",
            _ => $"{partes[0][0]}{partes[2][0]}"
        };
    }
}
