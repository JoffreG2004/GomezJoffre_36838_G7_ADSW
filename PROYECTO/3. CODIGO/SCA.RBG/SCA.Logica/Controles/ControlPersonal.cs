using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Personal de obra: registrar, consultar, actualizar (RF-04.02), inactivar y reactivar.</summary>
public class ControlPersonal
{
    private readonly Servicio<PersonalObra> personal;

    public ControlPersonal(Servicio<PersonalObra> personal) => this.personal = personal;

    public List<PersonalObra> Listar() => personal.Listar();

    public Resultado<PersonalObra> Registrar(string nombres, string documento, string tipo, string funcion)
    {
        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(documento))
            return Resultado<PersonalObra>.Error("Los nombres y el documento son obligatorios.");
        if (personal.Filtrar(p => p.Documento == documento.Trim()).Any())
            return Resultado<PersonalObra>.Error("Ya existe una persona con el documento " + documento + ".");

        var nuevo = new PersonalObra
        {
            Id = personal.SiguienteId("PER"),
            Nombres = nombres.Trim(),
            Documento = documento.Trim(),
            TipoPersonal = tipo,
            Funcion = funcion?.Trim() ?? ""
        };
        personal.Agregar(nuevo);
        return Resultado<PersonalObra>.Ok("Personal registrado: " + nuevo.Nombres + ".", nuevo);
    }

    /// <summary>
    /// RF-04.02: cambia los datos permitidos (nombres, documento y función).
    /// El Id, el tipo, el estado, la cuenta, las asignaciones, el QR y el historial no cambian.
    /// </summary>
    public Resultado<PersonalObra> Actualizar(string idPersonal, string nombres, string documento, string funcion)
    {
        var persona = personal.Buscar(idPersonal);
        if (persona == null) return Resultado<PersonalObra>.Error("No se encontró a la persona.");
        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(documento))
            return Resultado<PersonalObra>.Error("Los nombres y el documento son obligatorios.");
        if (personal.Filtrar(p => p.Id != idPersonal && p.Documento == documento.Trim()).Any())
            return Resultado<PersonalObra>.Error("Ya existe otra persona con el documento " + documento + ".");

        persona.Nombres = nombres.Trim();
        persona.Documento = documento.Trim();
        persona.Funcion = funcion?.Trim() ?? "";
        personal.Actualizar(persona);
        return Resultado<PersonalObra>.Ok("Datos de " + persona.Nombres + " actualizados.", persona);
    }

    public Resultado<PersonalObra> CambiarEstado(string idPersonal)
    {
        var persona = personal.Buscar(idPersonal);
        if (persona == null) return Resultado<PersonalObra>.Error("No se encontró a la persona.");
        persona.Estado = persona.Estado == "Activo" ? "Inactivo" : "Activo";
        personal.Actualizar(persona);
        return Resultado<PersonalObra>.Ok(persona.Nombres + " ahora está " + persona.Estado.ToLower() + ".", persona);
    }
}
