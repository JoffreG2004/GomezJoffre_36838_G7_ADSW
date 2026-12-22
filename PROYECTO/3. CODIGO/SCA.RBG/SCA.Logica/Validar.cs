using System.Globalization;
using System.Text.RegularExpressions;

namespace SCA.Logica;

/// <summary>
/// Reglas de formato del diccionario de datos (ANX-DATOS). Cada método devuelve null si el dato es correcto
/// o un mensaje que dice el campo y qué hay que corregir (RNF-28).
/// </summary>
public static class Validar
{
    public static string Limpiar(string? texto) => (texto ?? "").Trim();

    public static string? Texto(string campo, string? valor, int minimo, int maximo)
    {
        string v = Limpiar(valor);
        if (v.Length < minimo || v.Length > maximo) return $"{campo}: escribe entre {minimo} y {maximo} caracteres.";
        if (Regex.IsMatch(v, @"<\s*/?\s*[a-zA-Z!]")) return $"{campo}: no uses etiquetas ni código.";
        return null;
    }

    private static string? Patron(string campo, string? valor, int minimo, int maximo, string patron, string permitido) =>
        Texto(campo, valor, minimo, maximo) ?? (Regex.IsMatch(Limpiar(valor), patron) ? null : $"{campo}: usa solo {permitido}.");

    public static string? Nombre(string campo, string? valor) => Patron(campo, valor, 2, 60, @"^[\p{L}\p{M} '’\-]+$", "letras, espacios, guiones y apóstrofes");
    public static string? Cargo(string? valor) => Patron("Cargo", valor, 2, 80, @"^[\p{L}\p{M}\d \-.()]+$", "letras, números, espacios, guiones, punto y paréntesis");
    public static string? Funcion(string? valor) => Patron("Función", valor, 2, 100, @"^[\p{L}\p{M}\d \-.()]+$", "letras, números, espacios, guiones, punto y paréntesis");
    public static string? NombreObra(string? valor) => Patron("Nombre de la obra", valor, 3, 120, @"^[\p{L}\p{M}\d .,\-/()]+$", "letras, números, espacios y los signos . , - / ( )");
    public static string? NombreRol(string? valor) => Patron("Nombre del rol", valor, 3, 50, @"^[\p{L}\p{M}\d_\-]+( [\p{L}\p{M}\d_\-]+)*$", "letras, números, espacios simples, guiones y guion bajo");
    public static string? Motivo(string? valor) => Texto("Motivo", valor, 5, 250);

    public static string? Telefono(string? valor) => Regex.IsMatch(Limpiar(valor), @"^\+[1-9]\d{7,14}$") ? null
        : "Teléfono: escribe el signo +, el código de país y el número, entre 8 y 15 dígitos (ejemplo: +593991234567).";

    public static string? Catalogo(string campo, string? valor, IEnumerable<string> valores) =>
        valores.Contains(valor) ? null : $"{campo}: elige uno de los valores de la lista.";

    /// <summary>Documento de identidad: tipo, número y país. La cédula ecuatoriana revisa su dígito verificador.</summary>
    public static string? Documento(string? tipo, string? numero, string? pais)
    {
        string n = Limpiar(numero).ToUpperInvariant();
        if (!Catalogos.TiposDocumento.Contains(tipo)) return "Tipo de documento: elige uno de los valores de la lista.";
        if (tipo == Catalogos.Cedula)
        {
            if (pais != "EC") return "País emisor: para la cédula ecuatoriana debe ser EC.";
            return CedulaValida(n) ? null : "Número de documento: la cédula debe tener 10 dígitos y un dígito verificador correcto.";
        }
        if (!Catalogos.Paises.Any(p => p.Codigo == pais)) return "País emisor: elige un país de la lista.";
        return Regex.IsMatch(n, @"^[A-Z0-9][A-Z0-9\-]{3,18}[A-Z0-9]$") ? null : "Número de documento: escribe entre 5 y 20 letras, números o guiones, sin espacios.";
    }

    // Algoritmo del Registro Civil: provincia, tercer dígito y módulo 10 con coeficientes 2,1,2,1...
    private static bool CedulaValida(string cedula)
    {
        if (!Regex.IsMatch(cedula, @"^\d{10}$")) return false;
        int provincia = int.Parse(cedula[..2]);
        if (provincia is (< 1 or > 24) and not 30 || cedula[2] > '5') return false;
        int suma = 0;
        for (int i = 0; i < 9; i++)
        {
            int producto = (cedula[i] - '0') * (i % 2 == 0 ? 2 : 1);
            suma += producto > 9 ? producto - 9 : producto;
        }
        return (10 - suma % 10) % 10 == cedula[9] - '0';
    }

    public static string NormalizarCorreo(string? correo) => Limpiar(correo).ToLowerInvariant();

    /// <summary>Correo: máximo 254 caracteres, una sola @, parte local de 1 a 64 y dominio válido.</summary>
    public static string? Correo(string? correo)
    {
        string c = NormalizarCorreo(correo);
        bool valido = c.Length <= 254 && Regex.IsMatch(c, @"^[a-z0-9.!#$%&'*+/=?^_`{|}~\-]{1,64}@([a-z0-9]([a-z0-9\-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$");
        return valido ? null : "Correo: escribe una dirección válida, con una sola @ y un dominio (ejemplo: nombre@rbg.com).";
    }

    /// <summary>Política de contraseñas del RF-06.03. Dice cada regla que falta.</summary>
    public static string? Clave(string? clave, string? confirmacion)
    {
        string c = clave ?? "";
        var faltas = new List<string>();
        if (c.Length is < 8 or > 64) faltas.Add("tener entre 8 y 64 caracteres");
        if (!c.Any(char.IsUpper)) faltas.Add("incluir una mayúscula");
        if (!c.Any(char.IsLower)) faltas.Add("incluir una minúscula");
        if (!c.Any(char.IsDigit)) faltas.Add("incluir un número");
        if (c.Any(char.IsWhiteSpace)) faltas.Add("no tener espacios");
        if (faltas.Count > 0) return "Nueva contraseña: debe " + string.Join(", ", faltas) + ".";
        return c == confirmacion ? null : "Confirmación: las contraseñas no coinciden.";
    }

    public static bool Hora(string? texto, out TimeSpan hora) => TimeSpan.TryParseExact(texto, @"hh\:mm", CultureInfo.InvariantCulture, out hora);

    /// <summary>Junta los errores encontrados (descarta los null).</summary>
    public static List<string> Errores(params string?[] revisiones) => revisiones.Where(r => r != null).Select(r => r!).ToList();

    /// <summary>true si el texto contiene la búsqueda, sin distinguir mayúsculas ni tildes.</summary>
    public static bool Contiene(string texto, string? busqueda) => string.IsNullOrWhiteSpace(busqueda) ||
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(texto, busqueda.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    /// <summary>true si los dos nombres son iguales después de normalizarlos (mayúsculas, tildes y espacios repetidos).</summary>
    public static bool MismoNombre(string a, string b)
    {
        string Normal(string t) => Regex.Replace(t.Trim(), @"\s+", " ");
        return string.Compare(Normal(a), Normal(b), CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
    }
}
