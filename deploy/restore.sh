#!/usr/bin/env bash
# Remplace la base de l'application par une sauvegarde. Tout ce qui a été saisi depuis est perdu.
# La sauvegarde déchiffrée arrive par l'entrée standard, pour que la clé privée ne vienne pas sur le serveur :
#
#   age --decrypt --identity <clé-privée> <sauvegarde.dump.age> | ssh <serveur> 'cd familyalert && deploy/restore.sh --remplacer'
set -euo pipefail

if [[ "${1:-}" != "--remplacer" ]]; then
  echo "Cette commande remplace toute la base. Ajouter --remplacer pour confirmer." >&2
  exit 1
fi
compose=(docker compose -f "$(dirname "$0")/docker-compose.yml")

"${compose[@]}" stop api
trap '"${compose[@]}" start api' EXIT

# Une seule transaction, validée seulement si la sauvegarde a été lue jusqu'au bout. Sinon, la base reste telle qu'avant.
"${compose[@]}" exec -T db bash -c '
  set -euo pipefail
  {
    echo "SET client_min_messages = warning; BEGIN; SET ROLE familyalert; DROP SCHEMA public CASCADE; CREATE SCHEMA public;"
    pg_restore --no-owner --no-privileges -f - && echo "COMMIT;"
  } | psql -q -v ON_ERROR_STOP=1 -U postgres -d familyalert >/dev/null'
echo "Base restaurée."
