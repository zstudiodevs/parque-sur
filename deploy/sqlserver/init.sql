/*
    Inicialización de SQL Server (idempotente; la ejecuta el servicio db-init como sa).
    - Base de "producción" ParqueSur y el login de la aplicación (parquesur_app, db_owner solo de esa base: la API y
      el migrador no tienen permisos sobre el resto del servidor).
    - Login de los tests (parquesur_tests, rol dbcreator): los tests de persistencia y de la API crean, migran y borran
      sus propias bases ParqueSur_Tests_<Nombre> en este mismo servidor.
    Variables de sqlcmd: APP_DB_PASSWORD, TESTS_DB_PASSWORD.
*/
SET NOCOUNT ON;

IF DB_ID(N'ParqueSur') IS NULL
    CREATE DATABASE [ParqueSur];
GO

IF SUSER_ID(N'parquesur_app') IS NULL
    CREATE LOGIN [parquesur_app] WITH PASSWORD = N'$(APP_DB_PASSWORD)', DEFAULT_DATABASE = [ParqueSur];
ELSE
    ALTER LOGIN [parquesur_app] WITH PASSWORD = N'$(APP_DB_PASSWORD)';
GO

USE [ParqueSur];
IF USER_ID(N'parquesur_app') IS NULL
    CREATE USER [parquesur_app] FOR LOGIN [parquesur_app];
ALTER ROLE [db_owner] ADD MEMBER [parquesur_app];
GO

USE [master];
IF SUSER_ID(N'parquesur_tests') IS NULL
    CREATE LOGIN [parquesur_tests] WITH PASSWORD = N'$(TESTS_DB_PASSWORD)';
ELSE
    ALTER LOGIN [parquesur_tests] WITH PASSWORD = N'$(TESTS_DB_PASSWORD)';
ALTER SERVER ROLE [dbcreator] ADD MEMBER [parquesur_tests];
GO

PRINT N'SQL Server inicializado: base ParqueSur, logins parquesur_app y parquesur_tests.';
