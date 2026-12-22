using System.Reflection;

namespace SCA.Datos.Repositorios;

/// <summary>Lo que comparten los repositorios que guardan por columnas (Excel y SQL Server).</summary>
public static class Columnas
{
    /// <summary>Propiedades que se guardan: las que se pueden escribir (NombreCompleto, por ejemplo, solo se calcula).</summary>
    public static PropertyInfo[] De<T>() => typeof(T).GetProperties().Where(p => p.CanWrite).ToArray();

    /// <summary>Copia de un registro, para que nadie cambie los datos guardados sin pasar por Actualizar.</summary>
    public static T Copiar<T>(T original) where T : new()
    {
        var copia = new T();
        foreach (var c in De<T>()) c.SetValue(copia, c.GetValue(original));
        return copia;
    }
}
