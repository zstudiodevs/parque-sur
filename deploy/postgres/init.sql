/*
    Inicialización de PostgreSQL (idempotente; la ejecuta el servicio db-init como postgres en cada arranque).
    - Base de "producción" parquesur y su dueño parquesur_app: la API y el migrador solo tienen permisos sobre esa
      base (crean ahí los schemas de los módulos y la extensión citext, que es "trusted").
    - Rol de los tests (parquesur_tests, CREATEDB): los tests de persistencia y de la API crean, migran y borran sus
      propias bases parquesur_tests_<nombre> en este mismo servidor.
    Variables de psql: app_password, tests_password. Si cambian en .env, se actualizan.
*/
\set ON_ERROR_STOP on

SELECT format('CREATE ROLE parquesur_app LOGIN PASSWORD %L', :'app_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'parquesur_app') \gexec
SELECT format('ALTER ROLE parquesur_app WITH LOGIN PASSWORD %L', :'app_password') \gexec

SELECT format('CREATE ROLE parquesur_tests LOGIN CREATEDB PASSWORD %L', :'tests_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'parquesur_tests') \gexec
SELECT format('ALTER ROLE parquesur_tests WITH LOGIN CREATEDB PASSWORD %L', :'tests_password') \gexec

SELECT 'CREATE DATABASE parquesur OWNER parquesur_app'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'parquesur') \gexec
ALTER DATABASE parquesur OWNER TO parquesur_app;
-- Nadie más se conecta a la base de la app
REVOKE ALL ON DATABASE parquesur FROM PUBLIC;

\echo 'PostgreSQL inicializado: base parquesur, roles parquesur_app y parquesur_tests.'
