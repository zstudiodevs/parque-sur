#!/usr/bin/env bash
# Restaura un backup de backup.sh en una base VACÍA (sin los schemas de la app).
#
# Uso: restore.sh <archivo .dump.age> <identidad de age (clave privada)> <conexión de libpq de la base destino>
#   p. ej. restore.sh parquesur-20261203-060000.dump.age clave-backups.txt \
#            "postgresql://postgres:postgres@localhost:5432/parquesur_restore"
# Necesita pg_restore y psql de la versión 17 (o mayor) y age.
set -euo pipefail

backup="${1:?Uso: restore.sh <archivo .dump.age> <identidad age> <conexión destino>}"
identity="${2:?Falta la identidad de age (clave privada)}"
target="${3:?Falta la conexión de la base destino}"

# citext (nombres únicos sin distinguir mayúsculas) vive en el schema public, que no está en el dump
psql --dbname="$target" --quiet --set=ON_ERROR_STOP=1 --command="CREATE EXTENSION IF NOT EXISTS citext"

age --decrypt --identity "$identity" "$backup" \
  | pg_restore --dbname="$target" --no-owner --no-privileges --exit-on-error

echo "Restaurado $backup"
