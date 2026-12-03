#!/usr/bin/env bash
# Backup cifrado de la base de Parque Sur: pg_dump (formato custom) de los schemas de la app, cifrado con age.
# El dump sin cifrar no toca el disco (va por un pipe). Lo usa .github/workflows/backup.yml; también corre en local.
#
# Uso: backup.sh <carpeta de salida>
# Variables:
#   BACKUP_DATABASE_URL   conexión de libpq, p. ej. postgresql://usuario:clave@host:5432/base?sslmode=require
#   BACKUP_AGE_RECIPIENT  clave pública de age (age1…); la privada queda fuera de GitHub
# Necesita pg_dump de la misma versión mayor que el servidor (17) y age.
set -euo pipefail

out_dir="${1:?Uso: backup.sh <carpeta de salida>}"
: "${BACKUP_DATABASE_URL:?Falta BACKUP_DATABASE_URL}"
: "${BACKUP_AGE_RECIPIENT:?Falta BACKUP_AGE_RECIPIENT}"

# Un schema por módulo. Entre comillas dobles: sin ellas pg_dump pasa los nombres a minúsculas.
schemas=(Users Sports Members Notifications Schedule Billing)
schema_args=()
for schema in "${schemas[@]}"; do
  schema_args+=(--schema="\"${schema}\"")
done

mkdir -p "$out_dir"
file="$out_dir/parquesur-$(date -u +%Y%m%d-%H%M%S).dump.age"

pg_dump --dbname="$BACKUP_DATABASE_URL" --format=custom --no-owner --no-privileges "${schema_args[@]}" \
  | age --encrypt --recipient "$BACKUP_AGE_RECIPIENT" --output "$file"

# Un dump de las tablas de la app nunca pesa menos que unos pocos KB
size=$(wc -c < "$file")
if [ "$size" -lt 1024 ]; then
  echo "El backup quedó vacío o incompleto ($size bytes): $file" >&2
  exit 1
fi

echo "Backup: $file ($size bytes)"
