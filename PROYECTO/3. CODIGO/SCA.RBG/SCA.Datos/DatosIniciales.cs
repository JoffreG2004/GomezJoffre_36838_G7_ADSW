using SCA.Datos.Entidades;

namespace SCA.Datos;

/// <summary>
/// Datos de prueba. Son los mismos para los tres repositorios, más una persona que solo existe en Excel
/// (Diego Paredes) o en SQL Server (Andrea Villacís), para que se note de dónde salen los datos.
/// </summary>
public static class DatosIniciales
{
    public const string ClaveDemo = "Rbg2026*";      // contraseña de todas las cuentas de prueba

    // Identificadores fijos (UUIDv4) para poder relacionar los datos de prueba entre sí
    private const string Carlos = "PER-3f1c9a52-6d0e-4b7a-9c11-5a2f0e7d1001";
    private const string Maria = "PER-8b24d7e6-1f93-4c58-a2d4-6b3e1f8c1002";
    private const string Luis = "PER-c5e07f31-92ab-4d16-8e75-7c4d209b1003";
    private const string Extra = "PER-e96a3b48-57cd-4f20-b386-8d5e31ac1004";
    private const string Mirador = "1a7d5c20-4e8b-4f36-9b02-0c6f42bd2001";
    private const string Galpon = "2b8e6d31-5f9c-4047-8c13-1d7053ce2002";
    private const string RolGerente = "5e1b9064-82cf-4370-bf46-40a386f15001";
    private const string RolLogistica = "6f2ca175-93d0-4481-8057-51b497025002";
    private const string RolContable = "7a3db286-a4e1-4592-9168-62c5a8135003";
    private const string RolSupervisor = "8b4ec397-b5f2-46a3-a279-73d6b9245004";
    private const string RolColaborador = "9c5fd4a8-c603-47b4-b38a-84e7ca355005";
    private const string CuentaGerente = "a1b2c3d4-0001-4a01-8a01-000000006001";
    private const string CuentaLogistica = "a1b2c3d4-0002-4a02-8a02-000000006002";
    private const string CuentaContable = "a1b2c3d4-0003-4a03-8a03-000000006003";
    private const string CuentaMaria = "a1b2c3d4-0004-4a04-8a04-000000006004";
    private const string CuentaCarlos = "a1b2c3d4-0005-4a05-8a05-000000006005";
    private const string CuentaLuis = "a1b2c3d4-0006-4a06-8a06-000000006006";
    private const string CuentaExtra = "a1b2c3d4-0007-4a07-8a07-000000006007";

    private static readonly DateTime Inicio = new(2026, 11, 2);
    private const string TodosLosDias = "Lunes,Martes,Miércoles,Jueves,Viernes,Sábado,Domingo";

    private static string Id(string grupo, int numero) => $"{grupo}-0000-4000-8000-{numero:D12}";
    private static string IdConfiguracion(string obra) => obra == Mirador ? Id("c0000000", 1) : Id("c0000000", 2);
    private static string IdHorario(string obra) => obra == Mirador ? Id("d0000000", 1) : Id("d0000000", 3);
    private static string IdAsignacion(string persona) =>
        persona == Carlos ? Id("a5000000", 1) : persona == Maria ? Id("a5000000", 2) : persona == Luis ? Id("a5000000", 3) : Id("a5000000", 4);

    public static List<PersonalObra> Personal(string repositorio)
    {
        var lista = new List<PersonalObra>
        {
            new() { Id = Carlos, Nombres = "Carlos", Apellidos = "Andrade", Documento = "1712345675", TipoDocumento = "Cédula ecuatoriana", Telefono = "+593991234501", TipoPersonal = "Colaborador", Cargo = "Albañil" },
            new() { Id = Maria, Nombres = "María", Apellidos = "Torres", Documento = "1723456784", TipoDocumento = "Cédula ecuatoriana", Telefono = "+593991234502", TipoPersonal = "Supervisor", Cargo = "Supervisora de obra" },
            new() { Id = Luis, Nombres = "Luis", Apellidos = "Pérez", Documento = "1714567896", TipoDocumento = "Cédula ecuatoriana", Telefono = "+593991234503", TipoPersonal = "Colaborador", Cargo = "Electricista" },
        };
        if (repositorio == "Excel")
            lista.Add(new() { Id = Extra, Nombres = "Diego", Apellidos = "Paredes", Documento = "1715678908", TipoDocumento = "Cédula ecuatoriana", Telefono = "+593991234504", TipoPersonal = "Colaborador", Cargo = "Plomero" });
        if (repositorio == "SqlServer")
            lista.Add(new() { Id = Extra, Nombres = "Andrea", Apellidos = "Villacís", Documento = "1716789019", TipoDocumento = "Cédula ecuatoriana", Telefono = "+593991234505", TipoPersonal = "Colaborador", Cargo = "Pintora" });
        return lista;
    }

    public static List<Obra> Obras() => new()
    {
        new() { Id = Mirador, FechaInicio = Inicio },
        new() { Id = Galpon, FechaInicio = Inicio },
    };

    public static List<ConfiguracionObra> Configuraciones() => new()
    {
        new() { Id = IdConfiguracion(Mirador), IdObra = Mirador, Nombre = "Edificio Mirador, Bloque B", Direccion = "Quito, Cumbayá, vía Interoceánica", FechaFin = new DateTime(2027, 6, 30),
                Latitud = -0.2016, Longitud = -78.4300, Radio = 200, VigenteDesde = Inicio, Motivo = "Registro inicial", IdResponsable = CuentaLogistica },
        new() { Id = IdConfiguracion(Galpon), IdObra = Galpon, Nombre = "Galpón Industrial Sur", Direccion = "Quito, Quitumbe, av. Cóndor Ñan", FechaFin = new DateTime(2027, 6, 30),
                Latitud = -0.2930, Longitud = -78.5470, Radio = 200, VigenteDesde = Inicio, Motivo = "Registro inicial", IdResponsable = CuentaLogistica },
    };

    // Cada obra tiene un turno diurno y uno nocturno que termina al día siguiente
    public static List<HorarioObra> Horarios() => new()
    {
        Horario(1, Mirador, "07:00", "12:00", "13:00", "16:00", false),
        Horario(2, Mirador, "17:00", "21:00", "22:00", "02:00", true),
        Horario(3, Galpon, "08:00", "12:00", "13:00", "17:00", false),
        Horario(4, Galpon, "18:00", "22:00", "23:00", "03:00", true),
    };

    private static HorarioObra Horario(int numero, string obra, string inicio, string salida, string regreso, string fin, bool diaSiguiente) => new()
    {
        Id = Id("d0000000", numero), IdHorario = Id("d1000000", numero), IdObra = obra, Dias = TodosLosDias,
        HoraInicio = inicio, HoraSalidaDescanso = salida, HoraRegresoDescanso = regreso, HoraFin = fin, FinalizaDiaSiguiente = diaSiguiente,
        VigenteDesde = Inicio, Motivo = "Registro inicial", IdResponsable = CuentaLogistica
    };

    public static List<AsignacionObra> Asignaciones(string repositorio)
    {
        // María supervisa el Edificio Mirador (modalidad QR); el Galpón no tiene Supervisor (modalidad enlace personal)
        var lista = new List<AsignacionObra>
        {
            new() { Id = IdAsignacion(Carlos), IdPersonal = Carlos, IdObra = Mirador, Funcion = "Albañilería", FechaInicio = Inicio },
            new() { Id = IdAsignacion(Maria), IdPersonal = Maria, IdObra = Mirador, Funcion = "Supervisión de obra", FechaInicio = Inicio },
            new() { Id = IdAsignacion(Luis), IdPersonal = Luis, IdObra = Galpon, Funcion = "Electricidad", FechaInicio = Inicio },
        };
        if (repositorio == "Excel") lista.Add(new() { Id = IdAsignacion(Extra), IdPersonal = Extra, IdObra = Galpon, Funcion = "Plomería", FechaInicio = Inicio });
        if (repositorio == "SqlServer") lista.Add(new() { Id = IdAsignacion(Extra), IdPersonal = Extra, IdObra = Mirador, Funcion = "Pintura", FechaInicio = Inicio });
        return lista;
    }

    public static List<CodigoQR> CodigosQR(string repositorio)
    {
        var lista = new List<CodigoQR>
        {
            new() { Id = Id("b0000000", 1), IdPersonal = Carlos, Token = "RBG-SCA-7f3a21c84de94b06a5d1e2f38c6b9047", FechaGeneracion = Inicio.AddHours(9), IdResponsable = CuentaGerente },
            new() { Id = Id("b0000000", 2), IdPersonal = Luis, Token = "RBG-SCA-2b9c47e1f06d4a83b7c5d9e80a14f362", FechaGeneracion = Inicio.AddHours(9), IdResponsable = CuentaGerente },
        };
        if (repositorio is "Excel" or "SqlServer")
            lista.Add(new() { Id = Id("b0000000", 3), IdPersonal = Extra, Token = "RBG-SCA-5d1e83b2a7f94c60918ed4c3b5f7a026", FechaGeneracion = Inicio.AddHours(9), IdResponsable = CuentaGerente });
        return lista;
    }

    // Cuatro jornadas completas (del 1 al 4 de diciembre) de Carlos, María y Luis: 8 horas cada una
    private static IEnumerable<(Jornada Jornada, HorarioObra Horario, string Cuenta, string Modalidad)> Semana()
    {
        int numero = 0;
        foreach (var (persona, obra, cuenta, modalidad) in new[] {
            (Carlos, Mirador, CuentaMaria, "QR por Supervisor"),
            (Maria, Mirador, CuentaMaria, "Cuenta autenticada del Supervisor"),
            (Luis, Galpon, CuentaLuis, "Enlace personal") })
            for (int dia = 1; dia <= 4; dia++)
                yield return (new Jornada
                {
                    Id = Id("e0000000", ++numero), IdPersonal = persona, IdObra = obra, IdAsignacion = IdAsignacion(persona),
                    IdVersionHorario = IdHorario(obra), IdConfiguracion = IdConfiguracion(obra), Fecha = new DateTime(2026, 12, dia),
                    Estado = "Cerrada", MinutosNomina = 480
                }, Horarios().First(h => h.Id == IdHorario(obra)), cuenta, modalidad);
    }

    public static List<Jornada> Jornadas() => Semana().Select(s => s.Jornada).ToList();

    public static List<MarcacionAsistencia> Marcaciones()
    {
        var lista = new List<MarcacionAsistencia>();
        foreach (var (j, h, cuenta, modalidad) in Semana())
        {
            var obra = Configuraciones().First(c => c.IdObra == j.IdObra);
            bool conUbicacion = modalidad != "QR por Supervisor";
            foreach (var (tipo, hora, puntos) in new[] {
                ("Entrada", h.HoraInicio, 15), ("Salida al descanso", h.HoraSalidaDescanso, 5),
                ("Regreso del descanso", h.HoraRegresoDescanso, 5), ("Salida final", h.HoraFin, 15) })
            {
                var fecha = j.Fecha + TimeSpan.Parse(hora);
                lista.Add(new()
                {
                    Id = Id("f0000000", lista.Count + 1), IdJornada = j.Id, IdPersonal = j.IdPersonal, IdObra = j.IdObra, Tipo = tipo,
                    FechaHora = fecha, FechaRegistro = fecha, Modalidad = modalidad, IdResponsable = cuenta, Puntos = puntos,
                    ResultadoUbicacion = conUbicacion ? "Validada" : "", Latitud = conUbicacion ? obra.Latitud : null,
                    Longitud = conUbicacion ? obra.Longitud : null, Precision = conUbicacion ? 12 : null, FechaUbicacion = conUbicacion ? fecha : null
                });
            }
        }
        return lista;
    }

    public static List<Novedad> Novedades() => new()
    {
        new() { Id = Id("90000000", 1), Clase = "Novedad", Tipo = "Atraso", IdPersonal = Luis, IdObra = Galpon, FechaJornada = new DateTime(2026, 12, 7),
                Justificacion = "El transporte público se retrasó por el cierre de la avenida.", FechaRegistro = new DateTime(2026, 12, 7, 18, 0, 0), IdResponsable = CuentaLuis },
    };

    public static List<Rol> Roles() => new()
    {
        Rol(RolGerente, "Gerente General", "Gestiona personal, usuarios, roles y códigos QR, y valida las novedades.",
            "Personal.Gestionar,Personal.Consultar,Personal.VerDocumento,QR.Gestionar,QR.Exportar,QR.Consultar,Usuarios.Gestionar,Usuarios.Consultar,Roles.Gestionar,Roles.Consultar," +
            "Novedades.Validar,Asistencia.ConsultarPersonal,Asistencia.AuditarUbicacion,Reportes.Generar,Reportes.Exportar,Bitacora.Consultar"),
        Rol(RolLogistica, "Jefe de Logística", "Gestiona las obras, sus horarios y las asignaciones de personal.", "Obras.Gestionar,Obras.Asignar,Obras.Consultar"),
        Rol(RolContable, "Asistente contable", "Genera y exporta los reportes de horas para nómina.", "Reportes.Generar,Reportes.Exportar,Asistencia.ConsultarPersonal"),
        Rol(RolSupervisor, "Supervisor de obra", "Procesa los códigos QR de su obra y registra su propia asistencia.",
            "Asistencia.ProcesarQR,Asistencia.MarcarSupervisor,Asistencia.ConsultarPropia,Asistencia.ConsultarObra,Novedades.Reportar,Novedades.SolicitarCorreccion"),
        Rol(RolColaborador, "Colaborador", "Marca con su enlace personal, consulta su asistencia y ve su código QR.",
            "Asistencia.MarcarEnlace,Asistencia.ConsultarPropia,QR.VerPropio,Novedades.Reportar,Novedades.SolicitarCorreccion"),
    };

    private static Rol Rol(string id, string nombre, string descripcion, string permisos) =>
        new() { Id = id, Nombre = nombre, Descripcion = descripcion, Permisos = permisos, FechaCreacion = Inicio, IdResponsable = CuentaGerente };

    /// <summary>Cuentas de prueba, ya activadas. La contraseña llega cifrada desde la lógica (Argon2id).</summary>
    public static List<CuentaUsuario> Usuarios(string repositorio, string claveHash)
    {
        CuentaUsuario Administrativa(string id, string correo, string rol, string nombres, string apellidos, string documento, string cargo, string telefono) => new()
        {
            Id = id, Correo = correo, IdRol = rol, Nombres = nombres, Apellidos = apellidos, Documento = documento, Cargo = cargo, Telefono = telefono,
            TipoDocumento = "Cédula ecuatoriana", PaisDocumento = "EC", Estado = "Activa", ClaveHash = claveHash
        };
        CuentaUsuario DePersonal(string id, string correo, string rol, string persona) =>
            new() { Id = id, Correo = correo, IdRol = rol, IdPersonal = persona, Estado = "Activa", ClaveHash = claveHash };

        var lista = new List<CuentaUsuario>
        {
            Administrativa(CuentaGerente, "gerente@rbg.com", RolGerente, "Ramiro", "Bustos", "1709876542", "Gerente General", "+593991234511"),
            Administrativa(CuentaLogistica, "logistica@rbg.com", RolLogistica, "Paola", "Gualotuña", "1710987650", "Jefa de Logística", "+593991234512"),
            Administrativa(CuentaContable, "contable@rbg.com", RolContable, "Sofía", "Herrera", "1721098760", "Asistente contable", "+593991234513"),
            DePersonal(CuentaMaria, "supervisor@rbg.com", RolSupervisor, Maria),
            DePersonal(CuentaCarlos, "carlos.andrade@rbg.com", RolColaborador, Carlos),
            DePersonal(CuentaLuis, "luis.perez@rbg.com", RolColaborador, Luis),
        };
        if (repositorio == "Excel") lista.Add(DePersonal(CuentaExtra, "diego.paredes@rbg.com", RolColaborador, Extra));
        if (repositorio == "SqlServer") lista.Add(DePersonal(CuentaExtra, "andrea.villacis@rbg.com", RolColaborador, Extra));
        return lista;
    }
}
