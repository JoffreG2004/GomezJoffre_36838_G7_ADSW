using System.Reflection;
using ClosedXML.Excel;
using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Concrete Implementor 2.
/// Usa un archivo Excel para CARGAR y para GUARDAR los datos:
///   1. Al crearse, carga en una lista todas las filas de su hoja (CargarDesdeExcel).
///   2. Cada vez que se agrega o actualiza un registro, cambia la lista y vuelve
///      a escribir la hoja en el Excel (GuardarEnExcel).
/// Cada entidad tiene su propia hoja: la fila 1 tiene los nombres de las propiedades
/// y cada fila siguiente es un registro. Así los datos se conservan al cerrar la aplicación.
/// </summary>
public class RepositorioExcel<T> : IRepositorio<T> where T : IEntidad, new()
{
    private readonly object candado;                             // un solo acceso al archivo a la vez
    private readonly string rutaArchivo;
    private readonly string hoja = typeof(T).Name;                // ejemplo: hoja "PersonalObra"
    private readonly PropertyInfo[] columnas = Columnas.De<T>();
    private List<T> datos;                                        // copia en memoria de lo que hay en el Excel

    public RepositorioExcel(string rutaArchivo)
    {
        this.rutaArchivo = rutaArchivo;
        candado = CandadoExcel.Unico;
        datos = CargarDesdeExcel();
    }

    public string Origen => "Excel (" + Path.GetFileName(rutaArchivo) + ")";

    public List<T> Listar()
    {
        lock (candado) return datos.Select(Columnas.Copiar).ToList();
    }

    public T? BuscarPorId(string id)
    {
        lock (candado)
        {
            var encontrado = datos.FirstOrDefault(d => d.Id == id);
            return encontrado == null ? default : Columnas.Copiar(encontrado);
        }
    }

    public void Agregar(T entidad) => GuardarJuntos(new(), new() { entidad });
    public void Actualizar(T entidad) => GuardarJuntos(new() { entidad }, new());

    public void GuardarJuntos(List<T> actualizados, List<T> nuevos)
    {
        lock (candado)
        {
            // Se cambia una lista nueva; si el Excel no se puede guardar, la anterior queda igual.
            var cambiados = new List<T>(datos);
            foreach (var entidad in actualizados)
            {
                int posicion = cambiados.FindIndex(d => d.Id == entidad.Id);
                if (posicion >= 0) cambiados[posicion] = Columnas.Copiar(entidad);
            }
            cambiados.AddRange(nuevos.Select(Columnas.Copiar));
            GuardarEnExcel(cambiados);
            datos = cambiados;
        }
    }

    // ---------------- CARGA: Excel -> lista ----------------

    private List<T> CargarDesdeExcel()
    {
        var resultado = new List<T>();
        lock (candado)
        {
            if (!File.Exists(rutaArchivo)) return resultado;
            using var libro = new XLWorkbook(rutaArchivo);
            if (!libro.TryGetWorksheet(hoja, out var ws)) return resultado;

            // La fila 1 dice en qué columna está cada propiedad
            var posicion = ws.Row(1).CellsUsed().ToDictionary(c => c.GetString(), c => c.Address.ColumnNumber);
            foreach (var fila in ws.RowsUsed().Skip(1))
            {
                var entidad = new T();
                foreach (var c in columnas)
                    if (posicion.TryGetValue(c.Name, out int numero))
                        c.SetValue(entidad, Convertir(fila.Cell(numero), c.PropertyType));
                resultado.Add(entidad);
            }
        }
        return resultado;
    }

    // ---------------- GUARDADO: lista -> Excel ----------------
    // Vuelve a escribir la hoja completa con lo que hay en la lista. Es lo más sencillo, pero se vuelve lento con miles de filas.

    private void GuardarEnExcel(List<T> filas)
    {
        using var libro = File.Exists(rutaArchivo) ? new XLWorkbook(rutaArchivo) : new XLWorkbook();
        if (libro.TryGetWorksheet(hoja, out var anterior)) anterior.Clear();
        var ws = anterior ?? libro.Worksheets.Add(hoja);

        for (int c = 0; c < columnas.Length; c++)
            ws.Cell(1, c + 1).Value = columnas[c].Name;
        for (int f = 0; f < filas.Count; f++)
            for (int c = 0; c < columnas.Length; c++)
                ws.Cell(f + 2, c + 1).Value = XLCellValue.FromObject(columnas[c].GetValue(filas[f]) ?? "");

        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents(1, 30);
        libro.SaveAs(rutaArchivo);
    }

    // Pasa el valor de la celda al tipo de la propiedad (texto, número, sí/no o fecha). Una celda vacía es "sin valor".
    private static object? Convertir(IXLCell celda, Type tipo)
    {
        if (tipo == typeof(string)) return celda.GetString();
        if (celda.IsEmpty() || celda.GetString() == "") return tipo.IsValueType && Nullable.GetUnderlyingType(tipo) == null ? Activator.CreateInstance(tipo) : null;
        tipo = Nullable.GetUnderlyingType(tipo) ?? tipo;
        if (tipo == typeof(int)) return (int)celda.GetDouble();
        if (tipo == typeof(double)) return celda.GetDouble();
        if (tipo == typeof(bool)) return celda.GetBoolean();
        return celda.GetDateTime();
    }
}

/// <summary>Candado compartido por las hojas, porque todas están en el mismo archivo.</summary>
internal static class CandadoExcel
{
    public static readonly object Unico = new();
}
