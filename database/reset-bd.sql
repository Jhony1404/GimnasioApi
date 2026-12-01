/* =========================================================
   Reinicia la base GimnasioDB (BORRA TODOS LOS DATOS).
   Úselo solo si necesita volver a ejecutar script-bdgym.sql desde cero:
   el script original falla en una 2.ª ejecución porque intenta borrar
   dbo.Roles/dbo.Users antes que las tablas que las referencian.
   ========================================================= */
USE master;
GO
IF DB_ID(N'GimnasioDB') IS NOT NULL
BEGIN
    ALTER DATABASE GimnasioDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE GimnasioDB;
END
GO
-- Ahora vuelva a ejecutar database/script-bdgym.sql
