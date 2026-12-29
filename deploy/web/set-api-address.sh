#!/usr/bin/env bash
# Pendant la construction de l'image web : autorise dans la politique de sécurité l'API d'environment.prod.ts, et elle seule.
set -euo pipefail

source_file="$1"
headers="$2"
origin="$(sed -nE "s#^ *apiBaseUrl: *['\"](https://[A-Za-z0-9.:-]+)/api['\"],?.*#\1#p" "$source_file")"
if [[ -z "$origin" || "$origin" == "https://api.example.com" ]]; then
  echo "Écrire l'adresse de l'API dans FamilyAlert.Web/src/environments/environment.prod.ts, sous la forme https://…/api" >&2
  exit 1
fi
sed -i "s#__API__#$origin#" "$headers"
echo "API autorisée : $origin"
