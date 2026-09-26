/*
    Asigna roles de Identity a un usuario.

    Uso: completar @UserId y los roles de @Roles, y ejecutar contra la base de datos de la API.
    - Los roles deben existir: los crea IdentitySeeder al arrancar la API (lista en Users.Contracts/Authorization/Roles.cs).
    - Es idempotente: los roles que el usuario ya tiene se ignoran.
    - El rol aparece en el JWT a partir del siguiente login o refresh del usuario.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @UserId UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000';

DECLARE @Roles TABLE (Name NVARCHAR(256) NOT NULL PRIMARY KEY);
INSERT INTO @Roles (Name) VALUES
    (N'Admin');

-- Validaciones ------------------------------------------------------------------------------------

IF NOT EXISTS (SELECT 1 FROM [Users].[AspNetUsers] WHERE [Id] = @UserId AND [DeletedAt] IS NULL)
BEGIN
    -- RAISERROR no acepta uniqueidentifier como parámetro
    DECLARE @UserIdText NVARCHAR(36) = CONVERT(NVARCHAR(36), @UserId);
    RAISERROR(N'No existe un usuario activo con Id %s.', 16, 1, @UserIdText);
    RETURN;
END;

DECLARE @UnknownRoles NVARCHAR(MAX) = (
    SELECT STRING_AGG(r.[Name], N', ')
    FROM @Roles r
    WHERE NOT EXISTS (SELECT 1 FROM [Users].[AspNetRoles] ar WHERE ar.[NormalizedName] = UPPER(r.[Name]))
);

IF @UnknownRoles IS NOT NULL
BEGIN
    RAISERROR(N'Roles inexistentes: %s. Revisa el nombre o arranca la API para que se creen.', 16, 1, @UnknownRoles);
    RETURN;
END;

-- Asignación --------------------------------------------------------------------------------------

BEGIN TRANSACTION;

INSERT INTO [Users].[AspNetUserRoles] ([UserId], [RoleId])
SELECT @UserId, ar.[Id]
FROM @Roles r
JOIN [Users].[AspNetRoles] ar ON ar.[NormalizedName] = UPPER(r.[Name])
WHERE NOT EXISTS (
    SELECT 1 FROM [Users].[AspNetUserRoles] ur WHERE ur.[UserId] = @UserId AND ur.[RoleId] = ar.[Id]
);

PRINT CONCAT(@@ROWCOUNT, N' rol(es) asignado(s).');

COMMIT TRANSACTION;

-- Roles actuales del usuario
SELECT u.[Email], ar.[Name] AS [Role]
FROM [Users].[AspNetUserRoles] ur
JOIN [Users].[AspNetUsers] u ON u.[Id] = ur.[UserId]
JOIN [Users].[AspNetRoles] ar ON ar.[Id] = ur.[RoleId]
WHERE ur.[UserId] = @UserId
ORDER BY ar.[Name];
