-- =====================================================================
-- SCA RBG - Base de datos SQL Server
-- Crea las 8 tablas del sistema (una por entidad) y carga los datos de prueba.
-- La aplicación ejecuta este script sola la primera vez que se usa
-- "Repositorio": "SqlServer" y la base SCA_RBG todavía no tiene tablas.
-- También se puede ejecutar a mano en SQL Server Management Studio.
-- =====================================================================

-- ---------- Tablas ----------
CREATE TABLE PersonalObra (
    Id            NVARCHAR(20)  NOT NULL PRIMARY KEY,
    Nombres       NVARCHAR(100) NOT NULL,
    Documento     NVARCHAR(20)  NOT NULL UNIQUE,
    TipoPersonal  NVARCHAR(20)  NOT NULL,          -- Colaborador o Supervisor
    Funcion       NVARCHAR(60)  NOT NULL,
    Estado        NVARCHAR(10)  NOT NULL           -- Activo o Inactivo
);

CREATE TABLE Obra (
    Id           NVARCHAR(20)  NOT NULL PRIMARY KEY,
    Nombre       NVARCHAR(100) NOT NULL,
    Ubicacion    NVARCHAR(100) NOT NULL,
    HoraEntrada  NVARCHAR(5)   NOT NULL,           -- HH:mm
    Estado       NVARCHAR(12)  NOT NULL,           -- Activa o Finalizada
    Latitud      FLOAT         NOT NULL,           -- ubicación de la obra para marcar por ubicación
    Longitud     FLOAT         NOT NULL,
    HoraAnterior NVARCHAR(5)   NOT NULL,           -- horario que rige antes de HorarioDesde
    HorarioDesde DATETIME2     NOT NULL            -- desde qué día rige HoraEntrada
);

CREATE TABLE AsignacionObra (
    Id           NVARCHAR(20) NOT NULL PRIMARY KEY,
    IdPersonal   NVARCHAR(20) NOT NULL REFERENCES PersonalObra(Id),
    IdObra       NVARCHAR(20) NOT NULL REFERENCES Obra(Id),
    FechaInicio  DATETIME2    NOT NULL,
    Estado       NVARCHAR(10) NOT NULL,            -- Vigente o Retirada
    FechaRetiro  DATETIME2    NOT NULL,            -- último día en la obra
    Motivo       NVARCHAR(200) NOT NULL            -- motivo del retiro o de la reasignación
);

CREATE TABLE CodigoQR (
    Id               NVARCHAR(20) NOT NULL PRIMARY KEY,
    IdPersonal       NVARCHAR(20) NOT NULL REFERENCES PersonalObra(Id),
    Token            NVARCHAR(40) NOT NULL UNIQUE,
    FechaGeneracion  DATETIME2    NOT NULL,
    Estado           NVARCHAR(10) NOT NULL         -- Activo o Inactivo
);

CREATE TABLE MarcacionAsistencia (
    Id          NVARCHAR(20) NOT NULL PRIMARY KEY,
    IdPersonal  NVARCHAR(20) NOT NULL REFERENCES PersonalObra(Id),
    IdObra      NVARCHAR(20) NOT NULL REFERENCES Obra(Id),
    Tipo        NVARCHAR(30) NOT NULL,             -- Entrada, Inicio de descanso, Fin de descanso, Salida
    FechaHora   DATETIME2    NOT NULL,
    Modalidad   NVARCHAR(20) NOT NULL,             -- QR, Ubicación, Supervisor o Corrección
    Puntos      INT          NOT NULL,
    Observacion NVARCHAR(300) NOT NULL             -- corrección aprobada con una novedad
);

CREATE TABLE Novedad (
    Id           NVARCHAR(20)  NOT NULL PRIMARY KEY,
    IdPersonal   NVARCHAR(20)  NOT NULL REFERENCES PersonalObra(Id),
    Tipo         NVARCHAR(20)  NOT NULL,           -- Novedad, Corrección o Marcación omitida
    Descripcion  NVARCHAR(500) NOT NULL,
    Fecha        DATETIME2     NOT NULL,
    Estado       NVARCHAR(12)  NOT NULL,           -- Pendiente, Aprobada o Rechazada
    IdMarcacion  NVARCHAR(20)  NOT NULL,           -- marcación que se corrige
    TipoMarcacion NVARCHAR(30) NOT NULL,           -- marcación omitida que se pide agregar
    FechaHoraPropuesta DATETIME2 NOT NULL,         -- hora correcta que se pide
    Observacion  NVARCHAR(300) NOT NULL            -- observación del Gerente al decidir
);

CREATE TABLE Rol (
    Id           NVARCHAR(20)  NOT NULL PRIMARY KEY,
    Nombre       NVARCHAR(50)  NOT NULL UNIQUE,
    Descripcion  NVARCHAR(200) NOT NULL,
    Estado       NVARCHAR(10)  NOT NULL,           -- Activo o Inactivo
    Motivo       NVARCHAR(200) NOT NULL,           -- motivo de la desactivación
    Pantallas    NVARCHAR(300) NOT NULL            -- permisos: pantallas que puede abrir, separadas por coma
);

CREATE TABLE CuentaUsuario (
    Id          NVARCHAR(20)  NOT NULL PRIMARY KEY,
    Correo      NVARCHAR(100) NOT NULL UNIQUE,
    ClaveHash   NVARCHAR(64)  NOT NULL,            -- SHA-256, nunca la contraseña en texto (vacío si está Pendiente)
    Rol         NVARCHAR(50)  NOT NULL REFERENCES Rol(Nombre) ON UPDATE CASCADE,  -- si el rol cambia de nombre, la cuenta lo sigue
    IdPersonal  NVARCHAR(20)  NOT NULL,            -- vacío en cuentas administrativas
    Estado      NVARCHAR(10)  NOT NULL,            -- Pendiente, Activa o Inactiva
    Titular     NVARCHAR(100) NOT NULL,            -- titular de una cuenta administrativa
    Token       NVARCHAR(64)  NOT NULL,            -- enlace de activación o recuperación
    TokenVence  DATETIME2     NOT NULL
);
GO

-- ---------- Datos de prueba ----------
-- Son los mismos del ArrayList, más Andrea Villacís, que solo existe en la base de datos.
-- Así en la exposición se nota de dónde salen los datos.
INSERT INTO PersonalObra VALUES
 ('PER-001', N'Carlos Andrade',  '1712345678', 'Colaborador', N'Albañilería',          'Activo'),
 ('PER-002', N'María Torres',    '1723456789', 'Supervisor',  N'Supervisión de obra',  'Activo'),
 ('PER-003', N'Luis Pérez',      '1734567890', 'Colaborador', N'Electricidad',         'Activo'),
 ('PER-004', N'Andrea Villacís', '1745678901', 'Colaborador', N'Pintura',              'Activo');

INSERT INTO Obra VALUES
 ('OBR-001', N'Edificio Mirador, Bloque B', N'Quito, Cumbayá',  '07:00', 'Activa', -0.2016, -78.4300, '', '0001-01-01'),
 ('OBR-002', N'Galpón Industrial Sur',      N'Quito, Quitumbe', '08:00', 'Activa', -0.2930, -78.5470, '', '0001-01-01');

INSERT INTO AsignacionObra VALUES
 ('ASG-001', 'PER-001', 'OBR-001', '2026-11-02', 'Vigente', '0001-01-01', ''),
 ('ASG-002', 'PER-002', 'OBR-001', '2026-11-02', 'Vigente', '0001-01-01', ''),
 ('ASG-003', 'PER-003', 'OBR-002', '2026-11-09', 'Vigente', '0001-01-01', ''),
 ('ASG-004', 'PER-004', 'OBR-001', '2026-12-01', 'Vigente', '0001-01-01', '');

INSERT INTO CodigoQR VALUES
 ('QR-001', 'PER-001', 'RBG-QR-7F3A-21', '2026-11-02 09:00', 'Activo'),
 ('QR-002', 'PER-003', 'RBG-QR-2B9C-47', '2026-11-09 09:00', 'Activo'),
 ('QR-003', 'PER-004', 'RBG-QR-5D1E-88', '2026-12-01 09:00', 'Activo');

INSERT INTO Novedad VALUES
 ('NOV-001', 'PER-003', N'Marcación omitida', N'Olvidé marcar la salida el viernes a las 17:00.', '2026-12-05 18:00', 'Pendiente', '', 'Salida', '2026-12-04 17:00', '');

INSERT INTO Rol VALUES
 ('ROL-001', N'Gerente General',    N'Gestiona personal, usuarios, QR y aprueba novedades.', 'Activo', '', '/Asistencia,/Reportes,/CodigosQR,/Personal,/Obras,/Novedades,/Usuarios'),
 ('ROL-002', N'Jefe de Logística',  N'Gestiona obras y asignaciones.',                       'Activo', '', '/Obras'),
 ('ROL-003', N'Asistente contable', N'Genera reportes de horas.',                            'Activo', '', '/Reportes'),
 ('ROL-004', N'Supervisor de obra', N'Registra la asistencia con los QR y marca la suya por ubicación.', 'Activo', '', '/Asistencia,/Marcar,/Novedades'),
 ('ROL-005', N'Colaborador',        N'Consulta su asistencia, su QR y reporta novedades.',   'Activo', '', '/Marcar,/MiQR,/Novedades');

-- Contraseña de todas las cuentas: Rbg2026*  (guardada como SHA-256)
INSERT INTO CuentaUsuario VALUES
 ('USR-001', 'gerente@rbg.com',          'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Gerente General',    '',        'Activa', N'Ramiro Bustos', '', '0001-01-01'),
 ('USR-002', 'logistica@rbg.com',        'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Jefe de Logística',  '',        'Activa', N'Paola Gualotuña', '', '0001-01-01'),
 ('USR-003', 'contable@rbg.com',         'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Asistente contable', '',        'Activa', N'Sofía Herrera', '', '0001-01-01'),
 ('USR-004', 'supervisor@rbg.com',       'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Supervisor de obra', 'PER-002', 'Activa', '', '', '0001-01-01'),
 ('USR-005', 'carlos.andrade@rbg.com',   'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Colaborador',        'PER-001', 'Activa', '', '', '0001-01-01'),
 ('USR-006', 'andrea.villacis@rbg.com',  'E9A918FBCDAD146D006B42055488A1E451A1ADE3F69EA300D2CB87F0BE44BF41', N'Colaborador',        'PER-004', 'Activa', '', '', '0001-01-01');
GO
