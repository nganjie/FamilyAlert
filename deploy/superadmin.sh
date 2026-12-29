#!/usr/bin/env bash
# Gère les comptes superadmin depuis le serveur, sans e-mail :
#   deploy/superadmin.sh creer <e-mail>        crée le compte, ou lui donne un nouveau mot de passe
#   deploy/superadmin.sh liste
#   deploy/superadmin.sh desactiver <e-mail>
set -euo pipefail

exec docker compose -f "$(dirname "$0")/docker-compose.yml" run --rm --no-deps familyalert-api superadmin "$@"
