#!/usr/bin/env bash
# Vérification complète avant une pull request. Elle remplace une intégration continue (docs/TESTING.md).
# Prérequis : PostgreSQL démarré et ConnectionStrings:Tests configurée (README.md).
# Sous Windows, lancer depuis Git Bash.
set -euo pipefail
cd "$(dirname "$0")/.."

backend=FamilyAlertBackend

echo "== Backend : compilation"
dotnet tool restore
dotnet build "$backend/FamilyAlertBackend.slnx" -c Release

echo "== Backend : tests"
dotnet test --solution "$backend/FamilyAlertBackend.slnx" --no-build -c Release

echo "== Backend : migrations en attente"
# Le modèle est comparé sans connexion : la valeur n'est jamais utilisée.
ConnectionStrings__Default="Host=inutilise" dotnet ef migrations has-pending-model-changes \
  --no-build --configuration Release \
  -p "$backend/src/FamilyAlert.Entities" -s "$backend/src/FamilyAlert.Api"

echo "== Frontend"
node scripts/check-styles.mjs
cd FamilyAlert.Web
npm ci
npx prettier --check src
npx ng build
if grep -rqs "fa-catalogue-page" dist/family-alert-web; then
  echo "Le catalogue de développement est dans le site publié." >&2
  exit 1
fi
npx ng test --watch=false

echo "== Tout est vert."
