namespace SCA.Datos.Entidades;

/// <summary>
/// Una versión de los datos generales y del perímetro de una obra (RF-05.03).
/// Al actualizar la obra se crea otra versión; las anteriores se conservan.
/// </summary>
public class ConfiguracionObra : IEntidad
{
    public string Id { get; set; } = "";
    public string IdObra { get; set; } = "";
    public int Version { get; set; } = 1;
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public DateTime FechaFin { get; set; }                      // último día de la obra
    public double Latitud { get; set; }                         // centro del perímetro (WGS84)
    public double Longitud { get; set; }
    public double Radio { get; set; }                           // metros, de 1 a 5000
    public DateTime VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }                 // vacío = versión actual
    public string Motivo { get; set; } = "";
    public string IdResponsable { get; set; } = "";
}
