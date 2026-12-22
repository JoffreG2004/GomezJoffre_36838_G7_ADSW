using SCA.Datos.Entidades;

namespace SCA.Presentacion.Utilidades;

/// <summary>Datos que muestra la credencial QR: la persona, su QR Activo, la imagen y a dónde vuelve el botón.</summary>
public record CredencialVista(PersonalObra? Persona, CodigoQR? QR, string ImagenQR, string Volver, string VolverTexto);
