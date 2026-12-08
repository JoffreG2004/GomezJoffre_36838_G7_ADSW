using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-07 Gestionar novedades y correcciones: reportar y aprobar o rechazar. Nada se elimina.</summary>
public class ControlNovedades
{
    private readonly Servicio<Novedad> novedades;
    private readonly Servicio<PersonalObra> personal;

    public ControlNovedades(Servicio<Novedad> novedades, Servicio<PersonalObra> personal)
    {
        this.novedades = novedades;
        this.personal = personal;
    }

    public List<Novedad> Listar() => novedades.Listar().OrderByDescending(n => n.Fecha).ToList();

    public Resultado<Novedad> Reportar(string idPersonal, string tipo, string descripcion)
    {
        if (personal.Buscar(idPersonal) == null) return Resultado<Novedad>.Error("Selecciona a la persona.");
        if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Trim().Length < 10)
            return Resultado<Novedad>.Error("Describe la novedad con al menos 10 caracteres.");

        var novedad = new Novedad { Id = novedades.SiguienteId("NOV"), IdPersonal = idPersonal, Tipo = tipo, Descripcion = descripcion.Trim() };
        novedades.Agregar(novedad);
        return Resultado<Novedad>.Ok(tipo + " enviada. Queda pendiente de aprobación.", novedad);
    }

    public Resultado<Novedad> Decidir(string idNovedad, bool aprobar)
    {
        var novedad = novedades.Buscar(idNovedad);
        if (novedad == null) return Resultado<Novedad>.Error("No se encontró la novedad.");
        if (novedad.Estado != "Pendiente") return Resultado<Novedad>.Error("La novedad ya fue decidida.");
        novedad.Estado = aprobar ? "Aprobada" : "Rechazada";
        novedades.Actualizar(novedad);
        return Resultado<Novedad>.Ok("Novedad " + novedad.Estado.ToLower() + ".", novedad);
    }
}
