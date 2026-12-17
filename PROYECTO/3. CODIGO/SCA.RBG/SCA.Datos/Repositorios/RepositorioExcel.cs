using System.Reflection;
using ClosedXML.Excel;
using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// Usa un archivo Excel para CARGAR y para GUARDAR los datos:
///   1. Al crearse, carga en una lista todas las filas de su hoja (CargarDesdeExcel).
///   2. Cada vez que se agrega o actualiza un registro, cambia la lista y vuelve
///      a escribir la hoja en el Excel (GuardarEnExcel).
/// Cada entidad tiene su propia hoja: la fila 1 tiene los nombres de las propiedades
/// y cada fila siguiente es un registro. Así los datos se conservan al cerrar la aplicación.
/// </summary>
public class RepositorioExcel<T> : IRepositorio<T> where T : IEntidad, new()
{
    private static readonly object candado = new();               // un solo acceso al archivo a la vez
    private readonly string rutaArchivo;
    private readonly string hoja = typeof(T).Name;                // ejemplo: hoja "PersonalObra"
    private readonly PropertyInfo[] columnas = typeof(T).GetProperties();
    private readonly List<T> datos;                               // copia en memoria de lo que hay en el Excel

    public RepositorioExcel(string rutaArchivo)
    {
        this.rutaArchivo = rutaArchivo;
        datos = CargarDesdeExcel();
    }

    public string Origen => "Excel (" + Path.GetFileName(rutaArchivo) + ")";

    public List<T> Listar() => new List<T>(datos);

    public T? BuscarPorId(string id) => datos.FirstOrDefault(d => d.Id == id);

    public void Agregar(T entidad)
    {
        datos.Add(entidad);
        GuardarEnExcel();
    }

    public void Actualizar(T entidad)
    {
        int posicion = datos.FindIndex(d => d.Id == entidad.Id);
        if (posicion < 0) return;
        datos[posicion] = entidad;
        GuardarEnExcel();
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

            foreach (var fila in ws.RowsUsed().Skip(1))          // la fila 1 es el encabezado
            {
                var entidad = new T();
                for (int i = 0; i < columnas.Length; i++)
                    columnas[i].SetValue(entidad, Convertir(fila.Cell(i + 1), columnas[i].PropertyType));
                resultado.Add(entidad);
            }
        }
        return resultado;
    }

    // ---------------- GUARDADO: lista -> Excel ----------------
    // Vuelve a escribir la hoja completa con lo que hay en la lista. Es lo más sencillo para un archivo pequeño.
    private void GuardarEnExcel()
    {
        lock (candado)
        {
            using var libro = File.Exists(rutaArchivo) ? new XLWorkbook(rutaArchivo) : new XLWorkbook();
            if (libro.TryGetWorksheet(hoja, out var anterior)) anterior.Clear();
            var ws = anterior ?? libro.Worksheets.Add(hoja);

            for (int c = 0; c < columnas.Length; c++)
                ws.Cell(1, c + 1).Value = columnas[c].Name;

            for (int f = 0; f < datos.Count; f++)
                for (int c = 0; c < columnas.Length; c++)
                {
                    object? valor = columnas[c].GetValue(datos[f]);
                    if (valor is DateTime fecha && fecha == DateTime.MinValue) valor = "";   // fecha sin valor: celda vacía
                    ws.Cell(f + 2, c + 1).Value = XLCellValue.FromObject(valor);
                }

            ws.Row(1).Style.Font.Bold = true;
            ws.Columns().AdjustToContents();
            libro.SaveAs(rutaArchivo);
        }
    }

    // Pasa el valor de la celda al tipo de la propiedad (texto, número o fecha).
    private static object? Convertir(IXLCell celda, Type tipo)
    {
        if (tipo == typeof(int)) return celda.IsEmpty() ? 0 : (int)celda.GetDouble();
        if (tipo == typeof(double)) return celda.IsEmpty() ? 0.0 : celda.GetDouble();
        if (tipo == typeof(DateTime)) return celda.IsEmpty() ? DateTime.MinValue : celda.GetDateTime();
        return celda.GetFormattedString();
    }
}
