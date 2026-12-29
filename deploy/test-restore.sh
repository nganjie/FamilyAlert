#!/usr/bin/env bash
# Essaie une sauvegarde dans une base jetable, sans toucher à l'application.
# À lancer sur le poste qui garde la clé privée ; Docker et age suffisent.
#
#   deploy/test-restore.sh <sauvegarde.dump.age> <clé-privée>
set -euo pipefail

file="${1:?Indiquer la sauvegarde}"
key="${2:?Indiquer le fichier de la clé privée age}"
name="familyalert-essai-$$"
trap 'docker rm -f -v "$name" >/dev/null 2>&1 || true' EXIT

# Sans réseau, et les données restent en mémoire.
docker run -d --name "$name" --network none --tmpfs /var/lib/postgresql/data \
  -e POSTGRES_HOST_AUTH_METHOD=trust postgres:16-alpine >/dev/null
for _ in $(seq 60); do
  docker exec "$name" pg_isready -q -h 127.0.0.1 -U postgres && break
  sleep 1
done

age --decrypt --identity "$key" "$file" \
  | docker exec -i "$name" pg_restore -U postgres -d postgres --no-owner --no-privileges --exit-on-error

docker exec -i "$name" psql -U postgres -v ON_ERROR_STOP=1 -At -F ' : ' <<'SQL'
SELECT 'Dernière migration', max(migration_id) FROM "__EFMigrationsHistory";
SELECT 'Établissements', count(*) FROM establishments;
SELECT 'Comptes', count(*) FROM accounts;
SELECT 'Dossiers', count(*) FROM cases;
SELECT 'Dernière action au journal', max(occurred_at) FROM audit_log;
SQL
echo "La sauvegarde se restaure."
