using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-03 Gestionar códigos QR: generar o reemplazar, consultar y desactivar.</summary>
public class ControlQR
{
    private readonly Servicio<CodigoQR> codigos;
    private readonly Servicio<PersonalObra> personal;

    public ControlQR(Servicio<CodigoQR> codigos, Servicio<PersonalObra> personal)
    {
        this.codigos = codigos;
        this.personal = personal;
    }

    public List<CodigoQR> Listar() => codigos.Listar();

    public CodigoQR? BuscarActivo(string idPersonal) =>
        codigos.Filtrar(c => c.IdPersonal == idPersonal && c.Estado == "Activo").FirstOrDefault();

    /// <summary>Genera un QR nuevo. Si la persona ya tenía uno activo, el anterior se desactiva (reemplazo).</summary>
    public Resultado<CodigoQR> Generar(string idPersonal)
    {
        var persona = personal.Buscar(idPersonal);
        if (persona == null) return Resultado<CodigoQR>.Error("Selecciona a un colaborador.");
        if (persona.Estado != "Activo") return Resultado<CodigoQR>.Error("No se genera QR para personal inactivo.");

        var anterior = BuscarActivo(idPersonal);
        if (anterior != null)
        {
            anterior.Estado = "Inactivo";
            codigos.Actualizar(anterior);
        }

        var nuevo = new CodigoQR
        {
            Id = codigos.SiguienteId("QR"),
            IdPersonal = idPersonal,
            Token = "RBG-QR-" + Guid.NewGuid().ToString("N")[..4].ToUpper() + "-" + Random.Shared.Next(10, 99)
        };
        codigos.Agregar(nuevo);
        return Resultado<CodigoQR>.Ok(anterior == null ? "QR generado." : "QR reemplazado. El anterior quedó inactivo.", nuevo);
    }

    public Resultado<CodigoQR> Desactivar(string idQR)
    {
        var codigo = codigos.Buscar(idQR);
        if (codigo == null) return Resultado<CodigoQR>.Error("No se encontró el QR.");
        codigo.Estado = "Inactivo";
        codigos.Actualizar(codigo);
        return Resultado<CodigoQR>.Ok("QR desactivado.", codigo);
    }
}
