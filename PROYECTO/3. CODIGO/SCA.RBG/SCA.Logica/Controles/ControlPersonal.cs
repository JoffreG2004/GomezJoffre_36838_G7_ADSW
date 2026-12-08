using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-04 Gestionar personal de obra: registrar, consultar, inactivar y reactivar.</summary>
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

    public Resultado<PersonalObra> CambiarEstado(string idPersonal)
    {
        var persona = personal.Buscar(idPersonal);
        if (persona == null) return Resultado<PersonalObra>.Error("No se encontró a la persona.");
        persona.Estado = persona.Estado == "Activo" ? "Inactivo" : "Activo";
        personal.Actualizar(persona);
        return Resultado<PersonalObra>.Ok(persona.Nombres + " ahora está " + persona.Estado.ToLower() + ".", persona);
    }
}
