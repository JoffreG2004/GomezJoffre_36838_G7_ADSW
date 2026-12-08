using System.Reflection;
using ClosedXML.Excel;
using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Concrete Implementor 2.
/// Guarda los datos en un archivo Excel. Cada entidad tiene su propia hoja,
/// la fila 1 tiene los nombres de las propiedades y cada fila siguiente es un registro.
/// Los datos se conservan aunque se cierre la aplicación.
/// </summary>
public class RepositorioExcel<T> : IRepositorio<T> where T : IEntidad, new()
{
    private static readonly object candado = new();               // un solo acceso al archivo a la vez
    private readonly string rutaArchivo;
    private readonly string hoja = typeof(T).Name;                // ejemplo: hoja "PersonalObra"
    private readonly PropertyInfo[] columnas = typeof(T).GetProperties();

    public RepositorioExcel(string rutaArchivo)
    {
        this.rutaArchivo = rutaArchivo;
    }

    public string Origen => "Excel (" + Path.GetFileName(rutaArchivo) + ")";

    public List<T> Listar()
    {
        lock (candado)
        {
            using var libro = AbrirLibro();
            var resultado = new List<T>();
            if (!libro.TryGetWorksheet(hoja, out var ws)) return resultado;

            foreach (var fila in ws.RowsUsed().Skip(1))          // la fila 1 es el encabezado
            {
                var entidad = new T();
                for (int i = 0; i < columnas.Length; i++)
                    columnas[i].SetValue(entidad, Convertir(fila.Cell(i + 1), columnas[i].PropertyType));
                resultado.Add(entidad);
            }
            return resultado;
        }
    }

    public T? BuscarPorId(string id) => Listar().FirstOrDefault(d => d.Id == id);

    public void Agregar(T entidad)
    {
        var todos = Listar();
        todos.Add(entidad);
        GuardarTodo(todos);
    }

    public void Actualizar(T entidad)
    {
        var todos = Listar();
        int posicion = todos.FindIndex(d => d.Id == entidad.Id);
        if (posicion < 0) return;
        todos[posicion] = entidad;
        GuardarTodo(todos);
    }

    // Vuelve a escribir la hoja completa. Es lo más sencillo para un archivo pequeño.
    private void GuardarTodo(List<T> todos)
    {
        lock (candado)
        {
            using var libro = AbrirLibro();
            if (libro.TryGetWorksheet(hoja, out var anterior)) anterior.Delete();
            var ws = libro.Worksheets.Add(hoja);

            for (int c = 0; c < columnas.Length; c++)
                ws.Cell(1, c + 1).Value = columnas[c].Name;

            for (int f = 0; f < todos.Count; f++)
                for (int c = 0; c < columnas.Length; c++)
                    ws.Cell(f + 2, c + 1).Value = XLCellValue.FromObject(columnas[c].GetValue(todos[f]));

            ws.Row(1).Style.Font.Bold = true;
            ws.Columns().AdjustToContents();
            libro.SaveAs(rutaArchivo);
        }
    }

    private XLWorkbook AbrirLibro() =>
        File.Exists(rutaArchivo) ? new XLWorkbook(rutaArchivo) : new XLWorkbook();

    // Pasa el valor de la celda al tipo de la propiedad (texto, número o fecha).
    private static object? Convertir(IXLCell celda, Type tipo)
    {
        if (tipo == typeof(int)) return celda.IsEmpty() ? 0 : (int)celda.GetDouble();
        if (tipo == typeof(DateTime)) return celda.IsEmpty() ? DateTime.MinValue : celda.GetDateTime();
        return celda.GetFormattedString();
    }
}
