/* Corrige el error 1785 del script original: la tabla SocioEntrenador no se creó
   porque tenía dos FK en cascada que llegan a dbo.Users por dos caminos. */
USE GimnasioDB;
GO
IF OBJECT_ID(N'dbo.SocioEntrenador', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SocioEntrenador (
        SocioId          INT NOT NULL,
        EntrenadorId     INT NOT NULL,
        FechaAsignacion  DATE NOT NULL CONSTRAINT DF_SocioEntrenador_FechaAsign DEFAULT(CONVERT(date, SYSDATETIME())),
        Activo           BIT NOT NULL CONSTRAINT DF_SocioEntrenador_Activo DEFAULT(1),
        PRIMARY KEY (SocioId, EntrenadorId),
        CONSTRAINT FK_SocioEntrenador_Socio FOREIGN KEY (SocioId) REFERENCES dbo.Socios(SocioId) ON DELETE CASCADE,
        CONSTRAINT FK_SocioEntrenador_Entr FOREIGN KEY (EntrenadorId) REFERENCES dbo.Entrenadores(EntrenadorId) ON DELETE NO ACTION
    );
END
GO
SELECT name FROM sys.tables ORDER BY name;  -- deben salir 12 tablas
