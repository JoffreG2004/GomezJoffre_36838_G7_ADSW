using System.Globalization;
using System.Text.RegularExpressions;

namespace SCA.Logica;

/// <summary>
/// Reglas de formato del diccionario de datos (ANX-DATOS). Cada método devuelve null si el dato es correcto
/// o un mensaje que dice el campo y qué hay que corregir (RNF-28).
/// </summary>
public static class Validar
{
    /// <summary>Quita los espacios de los extremos. El salto de línea del navegador cuenta como un solo carácter.</summary>
    public static string Limpiar(string? texto) => (texto ?? "").Replace("\r\n", "\n").Trim();

    private static string? Longitud(string campo, string? valor, int minimo, int maximo)
    {
        string v = Limpiar(valor);
        if (v.Length < minimo || v.Length > maximo) return $"{campo}: escribe entre {minimo} y {maximo} caracteres.";
        if (Regex.IsMatch(v, @"<\s*/?\s*[a-zA-Z!]")) return $"{campo}: no uses etiquetas ni código.";
        return v.Any(c => EsInvisible(c)) ? $"{campo}: quita los caracteres especiales que no se ven." : null;
    }

    /// <summary>Caracteres de control, que no se pueden guardar en Excel ni mostrar en pantalla.</summary>
    public static bool EsInvisible(char c) => (char.IsControl(c) && c is not ('\n' or '\t')) || c is '\uFFFE' or '\uFFFF';

    /// <summary>Texto libre (motivo, justificación, dirección...): además del tamaño, debe tener palabras y no solo números o signos.</summary>
    public static string? Texto(string campo, string? valor, int minimo, int maximo) =>
        Longitud(campo, valor, minimo, maximo) ?? (Limpiar(valor).ToLowerInvariant().Where(char.IsLetter).Distinct().Count() >= 2 ? null : $"{campo}: escribe con palabras, no solo números o signos.");

    private static string? Patron(string campo, string? valor, int minimo, int maximo, string patron, string permitido) =>
        Longitud(campo, valor, minimo, maximo) ?? (Regex.IsMatch(Limpiar(valor), patron) ? null : $"{campo}: usa solo {permitido}.");

    public static string? Nombre(string campo, string? valor) => Patron(campo, valor, 2, 60, @"^(?!.*(\p{L})\1{3})\p{L}[\p{L}\p{M}]*([ '’\-]\p{L}[\p{L}\p{M}]*)*['’]?$", "letras, con un solo espacio, guion o apóstrofe entre palabras");
    public static string? Cargo(string? valor) => Patron("Cargo", valor, 2, 80, ConLetras + @"[\p{L}\p{M}0-9 \-.()]+$", "letras, números, espacios, guiones, punto y paréntesis, con al menos dos letras");
    public static string? Funcion(string? valor) => Patron("Función", valor, 2, 100, ConLetras + @"[\p{L}\p{M}0-9 \-.()]+$", "letras, números, espacios, guiones, punto y paréntesis, con al menos dos letras");
    public static string? NombreObra(string? valor) => Patron("Nombre de la obra", valor, 3, 120, ConLetras + @"[\p{L}\p{M}0-9 .,\-/()]+$", "letras, números, espacios y los signos . , - / ( ), con al menos dos letras");
    public static string? NombreRol(string? valor) => Patron("Nombre del rol", valor, 3, 50, ConLetras + @"[\p{L}\p{M}0-9_\-]+( [\p{L}\p{M}0-9_\-]+)*$", "letras, números, espacios simples, guiones y guion bajo, con al menos dos letras");
    private const string ConLetras = @"^(?=.*\p{L}.*\p{L})";
    public static string? Motivo(string? valor) => Texto("Motivo", valor, 5, 250);

    /// <summary>Teléfono en formato E.164. Los de Ecuador son +593 y un celular (9 y 8 dígitos) o un fijo (código de provincia y 7 dígitos).</summary>
    public static string? Telefono(string? valor)
    {
        string t = Limpiar(valor);
        if (!Regex.IsMatch(t, @"^\+[1-9][0-9]{7,14}$")) return "Teléfono: escribe el signo +, el código de país y el número, entre 8 y 15 dígitos (ejemplo: +593991234567).";
        return !t.StartsWith("+593") || Regex.IsMatch(t, @"^\+593(9[0-9]{8}|[2-7][0-9]{7})$") ? null
            : "Teléfono: un número de Ecuador es +593 y 9 dígitos si es celular (+593991234567) u 8 si es fijo (+59322345678), sin el 0 inicial.";
    }

    // ---------------- Fechas y números ----------------
    public static readonly DateTime FechaMinima = new(2000, 1, 1), FechaMaxima = new(2100, 12, 31);

    /// <summary>Una fecha con el año mal escrito (0026, 20266) se rechaza. Si está vacía, cada operación decide si es obligatoria.</summary>
    public static string? Fecha(string campo, DateTime? fecha) =>
        fecha == null || (fecha >= FechaMinima && fecha < FechaMaxima.AddDays(1)) ? null : $"{campo}: revisa el año, debe estar entre {FechaMinima.Year} y {FechaMaxima.Year}.";

    /// <summary>Fechas de un filtro: años posibles y la inicial antes que la final.</summary>
    public static string? Periodo(DateTime? desde, DateTime? hasta) =>
        Fecha("Fecha inicial", desde) ?? Fecha("Fecha final", hasta) ?? (desde > hasta ? "Fechas: la inicial no puede ser posterior a la final." : null);

    private static string? Numero(string campo, double? valor, double minimo, double maximo, int decimales, string unidad) =>
        !(valor >= minimo && valor <= maximo) ? $"{campo}: escribe un número entre {minimo} y {maximo}{unidad}."
        : Math.Round(valor.Value, decimales) != valor ? $"{campo}: usa máximo {decimales} decimales." : null;

    public static string? Latitud(double? valor) => Numero("Latitud", valor, -90, 90, 6, "");
    public static string? Longitud(double? valor) => Numero("Longitud", valor, -180, 180, 6, "");
    public static string? Radio(double? valor) => Numero("Radio", valor, 1, 5000, 2, " metros");

    // ---------------- Filtros de las consultas ----------------
    /// <summary>Filtro por nombre de persona: parte de un nombre, solo con las letras y signos que un nombre puede tener.</summary>
    public static string? FiltroNombre(string? valor) => FiltroTexto("Nombre", valor, 60)
        ?? (Regex.IsMatch(Limpiar(valor), @"^[\p{L}\p{M} '’\-]*$") ? null : "Nombre: busca solo con letras, espacios, guiones y apóstrofes.");

    public static string? FiltroTexto(string campo, string? valor, int maximo) => Limpiar(valor) == "" ? null : Longitud(campo, valor, 1, maximo);

    public static string? Catalogo(string campo, string? valor, IEnumerable<string> valores) =>
        valores.Contains(valor ?? "") ? null : $"{campo}: elige uno de los valores de la lista.";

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
        if (!Regex.IsMatch(cedula, "^[0-9]{10}$")) return false;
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

    /// <summary>Correo: máximo 254 caracteres, una sola @, parte local de 1 a 64 sin puntos seguidos ni en los extremos, y dominio válido.</summary>
    public static string? Correo(string? correo)
    {
        string c = NormalizarCorreo(correo);
        bool valido = c.Length <= 254 && Regex.IsMatch(c, @"^(?!\.)(?!.*\.\.)(?!.*\.@)[a-z0-9.!#$%&'*+/=?^_`{|}~\-]{1,64}@([a-z0-9]([a-z0-9\-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$");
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
