using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-05 Gestionar obras y asignaciones: registrar y finalizar obras, asignar y retirar personal.</summary>
public class ControlObras
{
    private readonly Servicio<Obra> obras;
    private readonly Servicio<AsignacionObra> asignaciones;
    private readonly Servicio<PersonalObra> personal;

    public ControlObras(Servicio<Obra> obras, Servicio<AsignacionObra> asignaciones, Servicio<PersonalObra> personal)
    {
        this.obras = obras;
        this.asignaciones = asignaciones;
        this.personal = personal;
    }

    public List<Obra> ListarObras() => obras.Listar();
    public List<AsignacionObra> ListarAsignaciones() => asignaciones.Filtrar(a => a.Estado == "Vigente");

    public Resultado<Obra> RegistrarObra(string nombre, string ubicacion, string horaEntrada)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return Resultado<Obra>.Error("El nombre de la obra es obligatorio.");
        if (!TimeOnly.TryParse(horaEntrada, out _)) return Resultado<Obra>.Error("La hora de entrada debe tener el formato HH:mm.");

        var obra = new Obra { Id = obras.SiguienteId("OBR"), Nombre = nombre.Trim(), Ubicacion = ubicacion?.Trim() ?? "", HoraEntrada = horaEntrada };
        obras.Agregar(obra);
        return Resultado<Obra>.Ok("Obra registrada: " + obra.Nombre + ".", obra);
    }

    public Resultado<Obra> FinalizarObra(string idObra)
    {
        var obra = obras.Buscar(idObra);
        if (obra == null) return Resultado<Obra>.Error("No se encontró la obra.");
        if (ListarAsignaciones().Any(a => a.IdObra == idObra))
            return Resultado<Obra>.Error("Primero retira al personal asignado a la obra.");
        obra.Estado = "Finalizada";
        obras.Actualizar(obra);
        return Resultado<Obra>.Ok("Obra finalizada: " + obra.Nombre + ".", obra);
    }

    public Resultado<AsignacionObra> Asignar(string idPersonal, string idObra)
    {
        var persona = personal.Buscar(idPersonal);
        var obra = obras.Buscar(idObra);
        if (persona == null || obra == null) return Resultado<AsignacionObra>.Error("Selecciona una persona y una obra.");
        if (persona.Estado != "Activo") return Resultado<AsignacionObra>.Error(persona.Nombres + " está inactivo.");
        if (obra.Estado != "Activa") return Resultado<AsignacionObra>.Error("La obra ya está finalizada.");
        if (ListarAsignaciones().Any(a => a.IdPersonal == idPersonal))
            return Resultado<AsignacionObra>.Error(persona.Nombres + " ya tiene una obra vigente. Retíralo primero.");

        var asignacion = new AsignacionObra { Id = asignaciones.SiguienteId("ASG"), IdPersonal = idPersonal, IdObra = idObra };
        asignaciones.Agregar(asignacion);
        return Resultado<AsignacionObra>.Ok(persona.Nombres + " asignado a " + obra.Nombre + ".", asignacion);
    }

    public Resultado<AsignacionObra> Retirar(string idAsignacion)
    {
        var asignacion = asignaciones.Buscar(idAsignacion);
        if (asignacion == null) return Resultado<AsignacionObra>.Error("No se encontró la asignación.");
        asignacion.Estado = "Retirada";
        asignaciones.Actualizar(asignacion);
        return Resultado<AsignacionObra>.Ok("Asignación retirada.", asignacion);
    }
}
