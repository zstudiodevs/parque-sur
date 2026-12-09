/*
    Asigna roles de Identity a un usuario (PostgreSQL).

    Uso: completar user_id y la lista roles (al principio del bloque) y ejecutar contra la base de la API: con psql
    (psql -d parquesur -f sql/assign-roles.sql) o pegándolo en el editor SQL de Supabase.
    - Para el primer Admin: después, el Admin da y quita roles desde la app (Administración > Personal, /api/Staff).
    - Roles válidos: 'Admin' y 'Secretary'. Deben existir: los crea IdentitySeeder al arrancar la API (lista en Users.Contracts/Authorization/Roles.cs).
    - Es idempotente: los roles que el usuario ya tiene se ignoran.
    - Todo o nada: si algo no valida, no se asigna ningún rol.
    - El rol aparece en el JWT a partir del siguiente login o refresh del usuario.
    - Para buscar el Id por email: SELECT "Id" FROM "Users"."AspNetUsers" WHERE "NormalizedEmail" = UPPER('admin@club.com');
*/
DO $$
DECLARE
    user_id  uuid   := '00000000-0000-0000-0000-000000000000';
    roles    text[] := ARRAY['Admin'];

    unknown  text;
    assigned integer;
    current  text;
BEGIN
    -- Validaciones ---------------------------------------------------------------------------------

    IF NOT EXISTS (SELECT 1 FROM "Users"."AspNetUsers" WHERE "Id" = user_id AND "DeletedAt" IS NULL) THEN
        RAISE EXCEPTION 'No existe un usuario activo con Id %.', user_id;
    END IF;

    SELECT string_agg(r.name, ', ')
    INTO unknown
    FROM unnest(roles) AS r(name)
    WHERE NOT EXISTS (SELECT 1 FROM "Users"."AspNetRoles" ar WHERE ar."NormalizedName" = UPPER(r.name));

    IF unknown IS NOT NULL THEN
        RAISE EXCEPTION 'Roles inexistentes: %. Revisa el nombre o arranca la API para que se creen.', unknown;
    END IF;

    -- Asignación -----------------------------------------------------------------------------------

    INSERT INTO "Users"."AspNetUserRoles" ("UserId", "RoleId")
    SELECT user_id, ar."Id"
    FROM unnest(roles) AS r(name)
    JOIN "Users"."AspNetRoles" ar ON ar."NormalizedName" = UPPER(r.name)
    ON CONFLICT DO NOTHING;
    GET DIAGNOSTICS assigned = ROW_COUNT;

    -- Roles actuales del usuario
    SELECT string_agg(ar."Name", ', ' ORDER BY ar."Name")
    INTO current
    FROM "Users"."AspNetUserRoles" ur
    JOIN "Users"."AspNetRoles" ar ON ar."Id" = ur."RoleId"
    WHERE ur."UserId" = user_id;

    RAISE NOTICE '% rol(es) asignado(s). Roles actuales: %.', assigned, current;
END $$;
