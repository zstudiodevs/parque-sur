/*
    Busca textos guardados antes de las reglas de TextRules (18/12/2026) que hoy no se aceptarían: HTML o direcciones
    web en nombres, títulos y textos libres. Solo lee: no cambia nada. Con psql o en el editor SQL de Supabase.

    Sin filas = no hay nada que corregir. Si aparece algo, mirar quién es antes de tocarlo: puede ser un intento de
    phishing (una cuenta registrada con el email de otra persona) o un dato mal cargado.
*/
WITH texts ("Source", "Id", "Value", "IsName") AS (
    SELECT 'Users.FirstName', "Id", "FirstName", true FROM "Users"."AspNetUsers"
    UNION ALL SELECT 'Users.LastName', "Id", "LastName", true FROM "Users"."AspNetUsers"
    UNION ALL SELECT 'Users.Street', "Id", "Street", false FROM "Users"."AspNetUsers"
    UNION ALL SELECT 'Users.City', "Id", "City", false FROM "Users"."AspNetUsers"
    UNION ALL SELECT 'Users.Unit', "Id", "Unit", false FROM "Users"."AspNetUsers"
    UNION ALL SELECT 'Users.Email', "Id", "Email", false FROM "Users"."AspNetUsers" WHERE "Email" ~ '[<>"]'
    UNION ALL SELECT 'Members.FirstName', "Id", "FirstName", true FROM "Members"."Members"
    UNION ALL SELECT 'Members.LastName', "Id", "LastName", true FROM "Members"."Members"
    UNION ALL SELECT 'Plans.Name', "Id", "Name"::text, false FROM "Members"."Plans"
    UNION ALL SELECT 'Sports.Name', "Id", "Name"::text, false FROM "Sports"."Sports"
    UNION ALL SELECT 'Categories.Name', "Id", "Name"::text, false FROM "Sports"."Categories"
    UNION ALL SELECT 'Matches.Opponent', "Id", "Opponent", false FROM "Schedule"."Matches"
    UNION ALL SELECT 'SportEvents.Title', "Id", "Title", false FROM "Schedule"."SportEvents"
), free_texts ("Source", "Id", "Value") AS (
    SELECT 'Plans.Description', "Id", "Description" FROM "Members"."Plans"
    UNION ALL SELECT 'Memberships.RejectionReason', "Id", "RejectionReason" FROM "Members"."Memberships"
    UNION ALL SELECT 'Enrollments.RejectionReason', "Id", "RejectionReason" FROM "Members"."Enrollments"
    UNION ALL SELECT 'Matches.Location', "Id", "Location" FROM "Schedule"."Matches"
    UNION ALL SELECT 'Matches.Notes', "Id", "Notes" FROM "Schedule"."Matches"
    UNION ALL SELECT 'SportEvents.Description', "Id", "Description" FROM "Schedule"."SportEvents"
    UNION ALL SELECT 'SportEvents.Location', "Id", "Location" FROM "Schedule"."SportEvents"
)
SELECT "Source", "Id", "Value"
FROM texts
WHERE "Value" ~* '<[a-z/!?]|://|www\.|[[:alnum:]_-]{2}\.[[:alpha:]]{2}'
   OR ("IsName" AND "Value" ~ '[^[:alpha:] .''’-]')
   OR ("Source" = 'Users.Email')
UNION ALL
SELECT "Source", "Id", "Value"
FROM free_texts
WHERE "Value" ~* '<[a-z/!?]'
ORDER BY 1, 2;
