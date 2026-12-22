using SCA.Datos;
using SCA.Datos.Entidades;

namespace SCA.Logica.Servicios;

/// <summary>Carga los datos de prueba la primera vez, cuando el repositorio está vacío. Si ya hay datos, no toca nada.</summary>
public static class CargaInicial
{
    public static void Ejecutar(Almacen a, string repositorio)
    {
        if (a.Personal.Listar().Count > 0 || a.Usuarios.Listar().Count > 0) return;
        // El orden respeta las relaciones entre las tablas de SQL Server
        Guardar(a.Personal, DatosIniciales.Personal(repositorio));
        Guardar(a.Roles, DatosIniciales.Roles());
        Guardar(a.Usuarios, DatosIniciales.Usuarios(repositorio, ClaveSegura.Cifrar(DatosIniciales.ClaveDemo)));
        Guardar(a.Obras, DatosIniciales.Obras());
        Guardar(a.Configuraciones, DatosIniciales.Configuraciones());
        Guardar(a.Horarios, DatosIniciales.Horarios());
        Guardar(a.Asignaciones, DatosIniciales.Asignaciones(repositorio));
        Guardar(a.CodigosQR, DatosIniciales.CodigosQR(repositorio));
        Guardar(a.Jornadas, DatosIniciales.Jornadas());
        Guardar(a.Marcaciones, DatosIniciales.Marcaciones());
        Guardar(a.Novedades, DatosIniciales.Novedades());
    }

    private static void Guardar<T>(Servicio<T> servicio, List<T> datos) where T : IEntidad => servicio.GuardarJuntos(new(), datos);
}
