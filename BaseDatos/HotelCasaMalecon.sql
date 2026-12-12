/*
    Hotel Casa Malecón - Sistema de gestión de reservas
    Script de base de datos (SQL Server 2019 o superior)

    Se puede ejecutar varias veces: borra la base si existe y la crea de nuevo.
    Administrador:  usuario casamalecon (casamalecon@casamalecon.com) / Marcelo123
    Cliente de prueba:              laura.pena@gmail.com  / Cliente123*
*/

USE master;
GO

IF DB_ID('HotelCasaMalecon') IS NOT NULL
BEGIN
    ALTER DATABASE HotelCasaMalecon SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE HotelCasaMalecon;
END
GO

CREATE DATABASE HotelCasaMalecon;
GO

-- En SQL Express evita que la base se "duerma" y la primera conexión tarde.
ALTER DATABASE HotelCasaMalecon SET AUTO_CLOSE OFF;
GO

USE HotelCasaMalecon;
GO

/* ------------------------------------------------------------------
   Tablas
------------------------------------------------------------------ */

CREATE TABLE Usuarios
(
    IdUsuario   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Correo      NVARCHAR(120) NOT NULL CONSTRAINT UQ_Usuarios_Correo UNIQUE,
    Contrasena  NVARCHAR(256) NOT NULL,   -- sal:hash SHA-256, nunca texto plano
    Rol         NVARCHAR(20)  NOT NULL CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Administrador', 'Cliente')),
    Estado      BIT NOT NULL CONSTRAINT DF_Usuarios_Estado DEFAULT 1
);
GO

CREATE TABLE Servicios
(
    IdServicio  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicios PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Descripcion NVARCHAR(250) NULL,
    Precio      DECIMAL(10,2) NOT NULL CONSTRAINT CK_Servicios_Precio CHECK (Precio >= 0),
    Duracion    INT NOT NULL CONSTRAINT CK_Servicios_Duracion CHECK (Duracion > 0),   -- minutos
    Estado      BIT NOT NULL CONSTRAINT DF_Servicios_Estado DEFAULT 1
);
GO

CREATE TABLE Reservas
(
    IdReserva   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservas PRIMARY KEY,
    IdUsuario   INT NOT NULL CONSTRAINT FK_Reservas_Usuarios  FOREIGN KEY REFERENCES Usuarios(IdUsuario),
    IdServicio  INT NOT NULL CONSTRAINT FK_Reservas_Servicios FOREIGN KEY REFERENCES Servicios(IdServicio),
    FechaHora   DATETIME NOT NULL,
    Estado      NVARCHAR(20) NOT NULL CONSTRAINT DF_Reservas_Estado DEFAULT 'Confirmada'
                CONSTRAINT CK_Reservas_Estado CHECK (Estado IN ('Confirmada', 'Cancelada', 'Completada'))
);
GO

-- La validación de traslape busca por servicio y fecha; este índice la hace barata.
CREATE INDEX IX_Reservas_Servicio_Fecha ON Reservas (IdServicio, FechaHora) INCLUDE (Estado);
CREATE INDEX IX_Reservas_Usuario ON Reservas (IdUsuario);
GO

/* ------------------------------------------------------------------
   Procedimientos obligatorios
------------------------------------------------------------------ */

CREATE OR ALTER PROCEDURE sp_RegistrarReserva
    @IdUsuario  INT,
    @IdServicio INT,
    @FechaHora  DATETIME,
    @IdReserva  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Duracion INT, @Fin DATETIME;

    IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE IdUsuario = @IdUsuario AND Estado = 1)
        THROW 50001, 'El cliente no existe o está desactivado.', 1;

    IF @FechaHora < GETDATE()
        THROW 50002, 'No se puede reservar en una fecha u hora que ya pasó.', 1;

    BEGIN TRY
    BEGIN TRANSACTION;

        SELECT @Duracion = Duracion
        FROM Servicios
        WHERE IdServicio = @IdServicio AND Estado = 1;

        IF @Duracion IS NULL
            THROW 50003, 'El servicio no está disponible para nuevas reservas.', 1;

        SET @Fin = DATEADD(MINUTE, @Duracion, @FechaHora);

        -- UPDLOCK + HOLDLOCK: dos personas reservando el mismo hueco a la vez no pasan las dos.
        IF EXISTS (
            SELECT 1
            FROM Reservas r WITH (UPDLOCK, HOLDLOCK)
            WHERE r.IdServicio = @IdServicio
              AND r.Estado = 'Confirmada'
              AND r.FechaHora < @Fin
              AND DATEADD(MINUTE, @Duracion, r.FechaHora) > @FechaHora
        )
            THROW 50004, 'Ese horario ya está ocupado para este servicio. Prueba con otra fecha u hora.', 1;

        INSERT INTO Reservas (IdUsuario, IdServicio, FechaHora, Estado)
        VALUES (@IdUsuario, @IdServicio, @FechaHora, 'Confirmada');

        SET @IdReserva = SCOPE_IDENTITY();

    COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_ModificarReserva
    @IdReserva      INT,
    @NuevaFechaHora DATETIME = NULL,
    @NuevoEstado    NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EstadoActual NVARCHAR(20), @IdServicio INT, @Duracion INT, @Fin DATETIME;

    IF @NuevoEstado NOT IN ('Confirmada', 'Cancelada', 'Completada')
        THROW 50010, 'Estado de reserva no válido.', 1;

    BEGIN TRY
    BEGIN TRANSACTION;

        SELECT @EstadoActual = r.Estado, @IdServicio = r.IdServicio, @Duracion = s.Duracion
        FROM Reservas r WITH (UPDLOCK)
        INNER JOIN Servicios s ON s.IdServicio = r.IdServicio
        WHERE r.IdReserva = @IdReserva;

        IF @EstadoActual IS NULL
            THROW 50011, 'La reserva no existe.', 1;

        IF @EstadoActual <> 'Confirmada'
            THROW 50012, 'Solo se pueden modificar reservas confirmadas.', 1;

        IF @NuevaFechaHora IS NOT NULL
        BEGIN
            IF @NuevoEstado <> 'Confirmada'
                THROW 50013, 'Una reprogramación debe mantener la reserva confirmada.', 1;

            IF @NuevaFechaHora < GETDATE()
                THROW 50014, 'La nueva fecha ya pasó.', 1;

            SET @Fin = DATEADD(MINUTE, @Duracion, @NuevaFechaHora);

            IF EXISTS (
                SELECT 1
                FROM Reservas r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.IdServicio = @IdServicio
                  AND r.IdReserva <> @IdReserva          -- no chocar consigo misma
                  AND r.Estado = 'Confirmada'
                  AND r.FechaHora < @Fin
                  AND DATEADD(MINUTE, @Duracion, r.FechaHora) > @NuevaFechaHora
            )
                THROW 50015, 'El nuevo horario choca con otra reserva de este servicio.', 1;

            UPDATE Reservas SET FechaHora = @NuevaFechaHora WHERE IdReserva = @IdReserva;
        END
        ELSE
        BEGIN
            UPDATE Reservas SET Estado = @NuevoEstado WHERE IdReserva = @IdReserva;
        END

    COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_ReporteReservas
    @IdUsuario   INT = NULL,
    @FechaInicio DATETIME,
    @FechaFin    DATETIME,
    @Estado      NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Cliente, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, r.Estado
    FROM Reservas r
    INNER JOIN Usuarios  u ON u.IdUsuario  = r.IdUsuario
    INNER JOIN Servicios s ON s.IdServicio = r.IdServicio
    WHERE r.FechaHora >= @FechaInicio
      AND r.FechaHora <  DATEADD(DAY, 1, CAST(@FechaFin AS DATE))
      AND (@IdUsuario IS NULL OR r.IdUsuario = @IdUsuario)
      AND (@Estado    IS NULL OR r.Estado    = @Estado)
    ORDER BY r.FechaHora DESC;
END
GO

/* ------------------------------------------------------------------
   Procedimientos de apoyo (login, CRUD y consultas)
------------------------------------------------------------------ */

CREATE OR ALTER PROCEDURE sp_ObtenerUsuarioPorCorreo
    @Correo NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdUsuario, Nombre, Correo, Contrasena, Rol, Estado
    FROM Usuarios
    WHERE Correo = @Correo;
END
GO

CREATE OR ALTER PROCEDURE sp_ListarUsuarios
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdUsuario, Nombre, Correo, Contrasena, Rol, Estado
    FROM Usuarios
    ORDER BY Nombre;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertarUsuario
    @Nombre     NVARCHAR(100),
    @Correo     NVARCHAR(120),
    @Contrasena NVARCHAR(256),
    @Rol        NVARCHAR(20),
    @IdUsuario  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM Usuarios WHERE Correo = @Correo)
        THROW 50020, 'Ya existe una cuenta con ese correo.', 1;

    INSERT INTO Usuarios (Nombre, Correo, Contrasena, Rol, Estado)
    VALUES (@Nombre, @Correo, @Contrasena, @Rol, 1);

    SET @IdUsuario = SCOPE_IDENTITY();
END
GO

-- @Contrasena NULL significa "no cambiar la contraseña".
CREATE OR ALTER PROCEDURE sp_ActualizarUsuario
    @IdUsuario  INT,
    @Nombre     NVARCHAR(100),
    @Correo     NVARCHAR(120),
    @Contrasena NVARCHAR(256) = NULL,
    @Rol        NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM Usuarios WHERE Correo = @Correo AND IdUsuario <> @IdUsuario)
        THROW 50021, 'Ese correo ya lo usa otra cuenta.', 1;

    UPDATE Usuarios
    SET Nombre     = @Nombre,
        Correo     = @Correo,
        Contrasena = ISNULL(@Contrasena, Contrasena),
        Rol        = @Rol
    WHERE IdUsuario = @IdUsuario;
END
GO

CREATE OR ALTER PROCEDURE sp_CambiarEstadoUsuario
    @IdUsuario INT,
    @Estado    BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Usuarios SET Estado = @Estado WHERE IdUsuario = @IdUsuario;
END
GO

CREATE OR ALTER PROCEDURE sp_ListarServicios
    @SoloActivos BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdServicio, Nombre, Descripcion, Precio, Duracion, Estado
    FROM Servicios
    WHERE @SoloActivos = 0 OR Estado = 1
    ORDER BY Nombre;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertarServicio
    @Nombre      NVARCHAR(100),
    @Descripcion NVARCHAR(250) = NULL,
    @Precio      DECIMAL(10,2),
    @Duracion    INT,
    @Estado      BIT,
    @IdServicio  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Servicios (Nombre, Descripcion, Precio, Duracion, Estado)
    VALUES (@Nombre, @Descripcion, @Precio, @Duracion, @Estado);
    SET @IdServicio = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE sp_ActualizarServicio
    @IdServicio  INT,
    @Nombre      NVARCHAR(100),
    @Descripcion NVARCHAR(250) = NULL,
    @Precio      DECIMAL(10,2),
    @Duracion    INT,
    @Estado      BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Servicios
    SET Nombre = @Nombre, Descripcion = @Descripcion, Precio = @Precio,
        Duracion = @Duracion, Estado = @Estado
    WHERE IdServicio = @IdServicio;
END
GO

-- Para la reserva, el servicio se desactiva en lugar de borrarse:
-- las reservas viejas siguen apuntando a él.
CREATE OR ALTER PROCEDURE sp_CambiarEstadoServicio
    @IdServicio INT,
    @Estado     BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Servicios SET Estado = @Estado WHERE IdServicio = @IdServicio;
END
GO

CREATE OR ALTER PROCEDURE sp_ObtenerReserva
    @IdReserva INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Cliente, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, r.Estado
    FROM Reservas r
    INNER JOIN Usuarios  u ON u.IdUsuario  = r.IdUsuario
    INNER JOIN Servicios s ON s.IdServicio = r.IdServicio
    WHERE r.IdReserva = @IdReserva;
END
GO

-- @IdUsuario NULL devuelve todas (vista del administrador).
CREATE OR ALTER PROCEDURE sp_ListarReservas
    @IdUsuario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Cliente, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, r.Estado
    FROM Reservas r
    INNER JOIN Usuarios  u ON u.IdUsuario  = r.IdUsuario
    INNER JOIN Servicios s ON s.IdServicio = r.IdServicio
    WHERE @IdUsuario IS NULL OR r.IdUsuario = @IdUsuario
    ORDER BY r.FechaHora DESC;
END
GO

-- Devuelve las reservas confirmadas que chocarían con el rango pedido.
-- La pantalla de reservas lo usa para el botón "Verificar disponibilidad".
CREATE OR ALTER PROCEDURE sp_ConsultarChoques
    @IdServicio       INT,
    @FechaHora        DATETIME,
    @IdReservaExcluir INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Duracion INT = (SELECT Duracion FROM Servicios WHERE IdServicio = @IdServicio);
    DECLARE @Fin DATETIME = DATEADD(MINUTE, @Duracion, @FechaHora);

    SELECT r.IdReserva, r.FechaHora, DATEADD(MINUTE, @Duracion, r.FechaHora) AS FechaFin
    FROM Reservas r
    WHERE r.IdServicio = @IdServicio
      AND r.Estado = 'Confirmada'
      AND (@IdReservaExcluir IS NULL OR r.IdReserva <> @IdReservaExcluir)
      AND r.FechaHora < @Fin
      AND DATEADD(MINUTE, @Duracion, r.FechaHora) > @FechaHora
    ORDER BY r.FechaHora;
END
GO

/* ------------------------------------------------------------------
   Datos iniciales
   La contraseña se guarda como  SAL:SHA256(SAL + clave)  en hexadecimal,
   igual que lo hace la aplicación (Hotel.Negocio/Seguridad/Hasher.cs).
------------------------------------------------------------------ */

DECLARE @SalAdmin NVARCHAR(32) = N'7F3A9C21B4E05D68A1C2E3F4091B2D3E';
DECLARE @SalCliente NVARCHAR(32) = N'0C5E8B7A6D4F3E2A1B0C9D8E7F6A5B4C';

INSERT INTO Usuarios (Nombre, Correo, Contrasena, Rol) VALUES
(N'Marcelo', N'casamalecon@casamalecon.com',
    @SalAdmin + N':' + CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', @SalAdmin + N'Marcelo123'), 2), N'Administrador'),
(N'Laura Peña', N'laura.pena@gmail.com',
    @SalCliente + N':' + CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', @SalCliente + N'Cliente123*'), 2), N'Cliente'),
(N'Rafael Almonte', N'rafa.almonte@hotmail.com',
    @SalCliente + N':' + CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', @SalCliente + N'Cliente123*'), 2), N'Cliente');

-- Cada servicio es un recurso que no se puede usar dos veces a la vez
-- (una habitación concreta, el salón, la cabina del spa...).
INSERT INTO Servicios (Nombre, Descripcion, Precio, Duracion, Estado) VALUES
(N'Habitación 104 · Sencilla',      N'Cama queen, vista al patio interior. Desayuno incluido.',            3800.00, 1440, 1),
(N'Habitación 207 · Doble',         N'Dos camas full, balcón pequeño hacia la calle Arzobispo Meriño.',    5200.00, 1440, 1),
(N'Suite 301 · Frente al mar',      N'Sala aparte, bañera y terraza frente al Malecón.',                   9500.00, 1440, 1),
(N'Masaje relajante en cabina',     N'Sesión con aceites de coco y lavanda.',                              2500.00,   60, 1),
(N'Salón Las Damas',                N'Salón para 40 personas, con proyector y café.',                     12000.00,  240, 1),
(N'Traslado desde Las Américas',    N'Recogida en el aeropuerto en guagua del hotel.',                     1800.00,   90, 1),
(N'Habitación 110 · En remodelación', N'Fuera de servicio hasta nuevo aviso.',                              3500.00, 1440, 0);

-- Unas reservas en el pasado y otras próximas, para que los reportes no salgan vacíos.
DECLARE @Hoy DATETIME = CAST(CAST(GETDATE() AS DATE) AS DATETIME);

INSERT INTO Reservas (IdUsuario, IdServicio, FechaHora, Estado) VALUES
(2, 1, DATEADD(HOUR, 15, DATEADD(DAY, -40, @Hoy)), 'Completada'),
(3, 3, DATEADD(HOUR, 15, DATEADD(DAY, -32, @Hoy)), 'Completada'),
(2, 4, DATEADD(HOUR, 10, DATEADD(DAY, -25, @Hoy)), 'Completada'),
(3, 5, DATEADD(HOUR,  9, DATEADD(DAY, -20, @Hoy)), 'Cancelada'),
(2, 2, DATEADD(HOUR, 15, DATEADD(DAY, -14, @Hoy)), 'Completada'),
(3, 6, DATEADD(HOUR, 13, DATEADD(DAY, -10, @Hoy)), 'Completada'),
(2, 4, DATEADD(HOUR, 16, DATEADD(DAY,  -6, @Hoy)), 'Cancelada'),
(3, 1, DATEADD(HOUR, 15, DATEADD(DAY,  -3, @Hoy)), 'Completada'),
(2, 3, DATEADD(HOUR, 15, DATEADD(DAY,   4, @Hoy)), 'Confirmada'),
(3, 4, DATEADD(HOUR, 11, DATEADD(DAY,   5, @Hoy)), 'Confirmada'),
(2, 6, DATEADD(HOUR, 14, DATEADD(DAY,   9, @Hoy)), 'Confirmada'),
(3, 2, DATEADD(HOUR, 15, DATEADD(DAY,  12, @Hoy)), 'Cancelada');
GO
