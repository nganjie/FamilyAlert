#!/usr/bin/env bash
# Sauvegarde chiffrée de la base, à lancer chaque jour par cron (docs/DEPLOIEMENT.md).
#
#   BACKUP_PUBLIC_KEY=age1… deploy/backup.sh
#
#   BACKUP_PUBLIC_KEY  clé publique age (obligatoire). La clé privée ne doit jamais être sur ce serveur.
#   DB_CONTAINER       conteneur PostgreSQL (lu dans deploy/.env)
#   BACKUP_DIR         dossier des sauvegardes (/var/backups/familyalert)
#   BACKUP_KEEP_DAYS   durée de conservation, sur le serveur et sur la copie (30)
#   BACKUP_REMOTE      destination rclone hors du serveur, par exemple coffre:familyalert (aucune)
#   BACKUP_PING_URL    adresse appelée après une sauvegarde réussie, pour être prévenu si elle manque (aucune)
set -euo pipefail

: "${BACKUP_PUBLIC_KEY:?Définir BACKUP_PUBLIC_KEY (clé publique age)}"
dir="${BACKUP_DIR:-/var/backups/familyalert}"
keep="${BACKUP_KEEP_DAYS:-30}"
[[ "$keep" =~ ^[1-9][0-9]*$ ]] || { echo "BACKUP_KEEP_DAYS doit être un nombre de jours." >&2; exit 1; }
container="${DB_CONTAINER:-$(sed -n 's/^DB_CONTAINER=//p' "$(dirname "$0")/.env")}"
: "${container:?Définir DB_CONTAINER dans deploy/.env}"

umask 077
mkdir -p "$dir"
target="$dir/familyalert-$(date -u +%Y%m%d-%H%M%S).dump.age"
partial="$target.partial"
trap 'rm -f "$partial"' EXIT

# Chiffré au vol : aucune donnée lisible n'est écrite sur le disque.
docker exec "$container" pg_dump -U familyalert -d familyalert --format=custom --no-owner --no-privileges \
  | age --encrypt --recipient "$BACKUP_PUBLIC_KEY" > "$partial"
mv "$partial" "$target"
echo "Sauvegarde : $target ($(du -h "$target" | cut -f1))"

if [[ -n "${BACKUP_REMOTE:-}" ]]; then
  rclone copy "$target" "$BACKUP_REMOTE"
  rclone delete "$BACKUP_REMOTE" --min-age "${keep}d" --include 'familyalert-*.dump.age'
  echo "Copiée vers $BACKUP_REMOTE"
fi

# Le nettoyage vient après une sauvegarde réussie : un échec répété ne vide jamais le dossier.
find "$dir" -maxdepth 1 -name 'familyalert-*.dump.age' -mtime "+$((keep - 1))" -print -delete

if [[ -n "${BACKUP_PING_URL:-}" ]]; then
  curl -fsS --max-time 20 -o /dev/null "$BACKUP_PING_URL"
fi
