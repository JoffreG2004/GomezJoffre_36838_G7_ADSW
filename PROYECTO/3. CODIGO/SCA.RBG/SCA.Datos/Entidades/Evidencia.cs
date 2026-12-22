namespace SCA.Datos.Entidades;

/// <summary>Archivo adjunto a una novedad o corrección. El archivo se guarda en la carpeta Evidencias; aquí van sus datos.</summary>
public class Evidencia : IEntidad
{
    public string Id { get; set; } = "";
    public string IdNovedad { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string TipoMime { get; set; } = "";                  // application/pdf, image/jpeg o image/png
    public int Bytes { get; set; }
}
