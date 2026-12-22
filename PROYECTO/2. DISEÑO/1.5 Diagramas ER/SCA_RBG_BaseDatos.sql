-- =====================================================================
-- SCA RBG - Base de datos SQL Server
-- Crea las 13 tablas del sistema (una por entidad). Los tamaños de los campos
-- son los del diccionario de datos del SRS (ANX-DATOS).
-- La aplicación ejecuta este script sola la primera vez que se usa
-- "Repositorio": "SqlServer", y después carga los datos de prueba.
-- También se puede ejecutar a mano en SQL Server Management Studio.
-- Un campo NULL significa "sin valor".
-- =====================================================================

CREATE TABLE PersonalObra (
    Id             NVARCHAR(40)  NOT NULL PRIMARY KEY,            -- PER- + UUIDv4
    Nombres        NVARCHAR(60)  NOT NULL,
    Apellidos      NVARCHAR(60)  NOT NULL,
    TipoPersonal   NVARCHAR(11)  NOT NULL CHECK (TipoPersonal IN ('Colaborador', 'Supervisor')),
    TipoDocumento  NVARCHAR(40)  NOT NULL,
    Documento      NVARCHAR(20)  NOT NULL,
    PaisDocumento  NVARCHAR(2)   NOT NULL,
    Telefono       NVARCHAR(16)  NOT NULL,
    Cargo          NVARCHAR(80)  NOT NULL,
    Estado         NVARCHAR(8)   NOT NULL CHECK (Estado IN ('Activo', 'Inactivo')),
    UNIQUE (TipoDocumento, PaisDocumento, Documento)
);

CREATE TABLE Rol (
    Id                   NVARCHAR(36)   NOT NULL PRIMARY KEY,
    Nombre               NVARCHAR(50)   NOT NULL,
    Descripcion          NVARCHAR(250)  NOT NULL,
    Estado               NVARCHAR(8)    NOT NULL CHECK (Estado IN ('Activo', 'Inactivo')),
    Permisos             NVARCHAR(2000) NULL,                     -- claves Módulo.Acción separadas por coma
    FechaCreacion        DATETIME2      NOT NULL,
    IdResponsable        NVARCHAR(36)   NULL,
    MotivoDesactivacion  NVARCHAR(250)  NULL
);

CREATE TABLE CuentaUsuario (
    Id                NVARCHAR(36)  NOT NULL PRIMARY KEY,
    Correo            NVARCHAR(254) NOT NULL UNIQUE,
    Estado            NVARCHAR(24)  NOT NULL CHECK (Estado IN (N'Pendiente de activación', 'Activa', 'Inactiva')),
    IdRol             NVARCHAR(36)  NULL REFERENCES Rol(Id),
    IdPersonal        NVARCHAR(40)  NULL REFERENCES PersonalObra(Id),   -- NULL en titulares administrativos
    Nombres           NVARCHAR(60)  NULL,
    Apellidos         NVARCHAR(60)  NULL,
    TipoDocumento     NVARCHAR(40)  NULL,
    Documento         NVARCHAR(20)  NULL,
    PaisDocumento     NVARCHAR(2)   NULL,
    Telefono          NVARCHAR(16)  NULL,
    Cargo             NVARCHAR(80)  NULL,
    ClaveHash         NVARCHAR(200) NULL,                         -- Argon2id, nunca la contraseña en texto
    Token             NVARCHAR(64)  NULL,                         -- enlace de activación o recuperación
    TokenVence        DATETIME2     NULL,
    IntentosFallidos  INT           NOT NULL,
    BloqueadaHasta    DATETIME2     NULL,
    VersionSesion     INT           NOT NULL
);
CREATE UNIQUE INDEX UnaCuentaPorPersona ON CuentaUsuario(IdPersonal) WHERE IdPersonal IS NOT NULL;

CREATE TABLE Obra (
    Id                 NVARCHAR(36) NOT NULL PRIMARY KEY,
    FechaInicio        DATETIME2    NOT NULL,
    Estado             NVARCHAR(10) NOT NULL CHECK (Estado IN ('Activa', 'Finalizada')),
    FechaFinalizacion  DATETIME2    NULL
);

CREATE TABLE ConfiguracionObra (                                  -- versiones de los datos y del perímetro
    Id             NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdObra         NVARCHAR(36)  NOT NULL REFERENCES Obra(Id),
    Version        INT           NOT NULL,
    Nombre         NVARCHAR(120) NOT NULL,
    Direccion      NVARCHAR(250) NOT NULL,
    FechaFin       DATETIME2     NOT NULL,
    Latitud        FLOAT         NOT NULL CHECK (Latitud BETWEEN -90 AND 90),
    Longitud       FLOAT         NOT NULL CHECK (Longitud BETWEEN -180 AND 180),
    Radio          FLOAT         NOT NULL CHECK (Radio BETWEEN 1 AND 5000),
    VigenteDesde   DATETIME2     NOT NULL,
    VigenteHasta   DATETIME2     NULL,
    Motivo         NVARCHAR(250) NOT NULL,
    IdResponsable  NVARCHAR(36)  NOT NULL,
    UNIQUE (IdObra, Version)
);

CREATE TABLE HorarioObra (                                        -- versiones de los horarios
    Id                    NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdHorario             NVARCHAR(36)  NOT NULL,                 -- el mismo en todas sus versiones
    Version               INT           NOT NULL,
    IdObra                NVARCHAR(36)  NOT NULL REFERENCES Obra(Id),
    Dias                  NVARCHAR(70)  NOT NULL,
    HoraInicio            NVARCHAR(5)   NOT NULL,                 -- HH:mm
    HoraSalidaDescanso    NVARCHAR(5)   NOT NULL,
    HoraRegresoDescanso   NVARCHAR(5)   NOT NULL,
    HoraFin               NVARCHAR(5)   NOT NULL,
    FinalizaDiaSiguiente  BIT           NOT NULL,
    VigenteDesde          DATETIME2     NOT NULL,
    VigenteHasta          DATETIME2     NULL,
    Motivo                NVARCHAR(250) NOT NULL,
    IdResponsable         NVARCHAR(36)  NOT NULL,
    UNIQUE (IdHorario, Version)
);

CREATE TABLE AsignacionObra (
    Id           NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdPersonal   NVARCHAR(40)  NOT NULL REFERENCES PersonalObra(Id),
    IdObra       NVARCHAR(36)  NOT NULL REFERENCES Obra(Id),
    Funcion      NVARCHAR(100) NOT NULL,
    FechaInicio  DATETIME2     NOT NULL,
    FechaFin     DATETIME2     NULL,
    FechaCierre  DATETIME2     NULL,
    Motivo       NVARCHAR(250) NULL
);

CREATE TABLE CodigoQR (
    Id                         NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdPersonal                 NVARCHAR(40)  NOT NULL REFERENCES PersonalObra(Id),
    Token                      NVARCHAR(40)  NOT NULL UNIQUE,     -- RBG-SCA- + 32 hexadecimales
    Estado                     NVARCHAR(8)   NOT NULL CHECK (Estado IN ('Activo', 'Inactivo')),
    FechaGeneracion            DATETIME2     NOT NULL,
    IdResponsable              NVARCHAR(36)  NOT NULL,
    FechaDesactivacion         DATETIME2     NULL,
    MotivoDesactivacion        NVARCHAR(250) NULL,
    IdResponsableDesactivacion NVARCHAR(36)  NULL
);
CREATE UNIQUE INDEX UnQRActivoPorPersona ON CodigoQR(IdPersonal) WHERE Estado = 'Activo';

CREATE TABLE Jornada (
    Id                        NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdPersonal                NVARCHAR(40)  NOT NULL REFERENCES PersonalObra(Id),
    IdObra                    NVARCHAR(36)  NOT NULL REFERENCES Obra(Id),
    IdAsignacion              NVARCHAR(36)  NOT NULL REFERENCES AsignacionObra(Id),
    IdVersionHorario          NVARCHAR(36)  NOT NULL REFERENCES HorarioObra(Id),
    IdConfiguracion           NVARCHAR(36)  NOT NULL REFERENCES ConfiguracionObra(Id),
    Fecha                     DATETIME2     NOT NULL,
    Estado                    NVARCHAR(20)  NOT NULL CHECK (Estado IN ('En curso', 'En descanso', 'Reanudada', 'Cerrada', 'Cerrada incompleta')),
    MinutosAtraso             INT           NOT NULL,             -- componentes del cálculo, en minutos
    DescuentoAtraso           INT           NOT NULL,
    SalidaDescansoAnticipada  INT           NOT NULL,
    RegresoTardio             INT           NOT NULL,
    SalidaAnticipada          INT           NOT NULL,
    MinutosNomina             INT           NULL,                 -- NULL mientras no esté completa
    MinutosFueraHorario       INT           NOT NULL,
    EstadoAdicionales         NVARCHAR(10)  NULL,
    MinutosAdicionales        INT           NOT NULL,             -- solo los aprobados
    ObservacionAdicionales    NVARCHAR(500) NULL
);

CREATE TABLE Novedad (                                            -- novedades y solicitudes de corrección
    Id                  NVARCHAR(36)  NOT NULL PRIMARY KEY,
    Clase               NVARCHAR(10)  NOT NULL CHECK (Clase IN ('Novedad', N'Corrección')),
    Tipo                NVARCHAR(30)  NOT NULL,
    IdPersonal          NVARCHAR(40)  NOT NULL REFERENCES PersonalObra(Id),
    IdObra              NVARCHAR(36)  NOT NULL REFERENCES Obra(Id),
    IdJornada           NVARCHAR(36)  NULL REFERENCES Jornada(Id),
    FechaJornada        DATETIME2     NOT NULL,
    Justificacion       NVARCHAR(500) NOT NULL,
    Estado              NVARCHAR(10)  NOT NULL CHECK (Estado IN ('Pendiente', 'Aprobada', 'Rechazada')),
    FechaRegistro       DATETIME2     NOT NULL,
    IdResponsable       NVARCHAR(36)  NOT NULL,
    IdMarcacion         NVARCHAR(36)  NULL,                       -- cambio propuesto
    TipoMarcacion       NVARCHAR(30)  NULL,
    FechaHoraPropuesta  DATETIME2     NULL,
    ModalidadPropuesta  NVARCHAR(40)  NULL,
    LatitudPropuesta    FLOAT         NULL,
    LongitudPropuesta   FLOAT         NULL,
    Observacion         NVARCHAR(500) NULL,                       -- decisión
    FechaDecision       DATETIME2     NULL,
    IdDecisor           NVARCHAR(36)  NULL
);

CREATE TABLE MarcacionAsistencia (
    Id                   NVARCHAR(36) NOT NULL PRIMARY KEY,
    IdJornada            NVARCHAR(36) NOT NULL REFERENCES Jornada(Id),
    IdPersonal           NVARCHAR(40) NOT NULL REFERENCES PersonalObra(Id),
    IdObra               NVARCHAR(36) NOT NULL REFERENCES Obra(Id),
    Tipo                 NVARCHAR(30) NOT NULL CHECK (Tipo IN ('Entrada', 'Salida al descanso', 'Regreso del descanso', 'Salida final')),
    FechaHora            DATETIME2    NOT NULL,
    Modalidad            NVARCHAR(40) NOT NULL,
    Estado               NVARCHAR(12) NOT NULL,                   -- Registrada, Sincronizada o Ajustada
    Origen               NVARCHAR(12) NOT NULL,                   -- En línea, Sin conexión o Corrección
    IdResponsable        NVARCHAR(36) NOT NULL,
    FechaRegistro        DATETIME2    NOT NULL,
    ResultadoUbicacion   NVARCHAR(30) NULL,
    Latitud              FLOAT        NULL,
    Longitud             FLOAT        NULL,
    [Precision]          FLOAT        NULL,
    FechaUbicacion       DATETIME2    NULL,
    IdMarcacionOriginal  NVARCHAR(36) NULL REFERENCES MarcacionAsistencia(Id),
    IdNovedad            NVARCHAR(36) NULL REFERENCES Novedad(Id),
    Puntos               INT          NOT NULL
);

CREATE TABLE Evidencia (                                          -- el archivo está en la carpeta Evidencias
    Id         NVARCHAR(36)  NOT NULL PRIMARY KEY,
    IdNovedad  NVARCHAR(36)  NOT NULL REFERENCES Novedad(Id),
    Nombre     NVARCHAR(120) NOT NULL,
    TipoMime   NVARCHAR(20)  NOT NULL,
    Bytes      INT           NOT NULL CHECK (Bytes <= 10485760)   -- 10 MB
);

CREATE TABLE EventoBitacora (
    Id             NVARCHAR(36)   NOT NULL PRIMARY KEY,
    FechaHora      NVARCHAR(25)   NOT NULL,                       -- ISO 8601 con zona
    IdResponsable  NVARCHAR(36)   NULL,
    Responsable    NVARCHAR(254)  NOT NULL,
    Titular        NVARCHAR(300)  NULL,
    Accion         NVARCHAR(80)   NOT NULL,
    Resultado      NVARCHAR(10)   NOT NULL CHECK (Resultado IN ('Correcto', 'Rechazado')),
    ValorAnterior  NVARCHAR(MAX)  NULL,
    ValorNuevo     NVARCHAR(MAX)  NULL,
    Detalle        NVARCHAR(1000) NULL
);
GO

-- La bitácora no se puede modificar ni borrar, ni siquiera desde la base de datos (RNF-15)
CREATE TRIGGER BitacoraInmutable ON EventoBitacora INSTEAD OF UPDATE, DELETE AS
    THROW 50001, N'La bitácora no se modifica ni se elimina.', 1;
GO
