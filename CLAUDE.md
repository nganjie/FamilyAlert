# FamilyAlert — instructions de travail

Plateforme de communiqués hospitaliers pour retrouver des proches : API ASP.NET Core (.NET 10) + PostgreSQL, frontend Angular 22.

## À lire avant de coder

- [`docs/README.md`](docs/README.md) : méthode de travail (spec → plan → branche → PR) et feuille de route.
- Conventions : [`ARCHITECTURE`](docs/ARCHITECTURE.md), [`BACKEND`](docs/BACKEND.md), [`DATABASE`](docs/DATABASE.md), [`FRONTEND`](docs/FRONTEND.md), [`TESTING`](docs/TESTING.md), [`GIT_WORKFLOW`](docs/GIT_WORKFLOW.md), [`GLOSSARY`](docs/GLOSSARY.md).
- Besoin : [`docs/produit/`](docs/produit/README.md). [`decisions.md`](docs/produit/decisions.md) l'emporte sur les DA en cas d'écart.

## Règles essentielles

- **Pas de code sans spec validée et plan** (`docs/specs/`, `docs/plans/`). Suivre le plan tâche par tâche et cocher les étapes.
- **Branches** : `master` (production), `develop` (intégration), `feature/<slug>` par fonctionnalité, créée depuis `develop`. Aucune branche nommée d'après un outil ou une personne.
- **Commits** en Conventional Commits, en français, au nom du propriétaire. Aucun outil n'apparaît comme auteur ou co-auteur, ni dans une signature de commit ou de PR.
- Code et identifiants en anglais ; documentation et interface en français. Utiliser les noms de [`GLOSSARY.md`](docs/GLOSSARY.md).
- Backend : projets `Models`, `Entities`, `Api`. Dans l'API : `Controllers/`, `Services/` (interfaces dans `Services/Interfaces/`) et `Extensions/` pour le câblage.
- **Accès aux données par `IRepository`** ; les services héritent de `BaseRepository`. Lecture projetée en SQL et sans suivi, un seul enregistrement par opération métier.
- **Isolation par établissement** : jamais contournée dans un service, sauf par la méthode dédiée, réservée aux cas listés dans [`ARCHITECTURE.md`](docs/ARCHITECTURE.md#isolation-par-établissement).
- Aucun secret ni donnée réelle de patient dans le dépôt : **il est public**.
- Frontend Angular en **`NgModule`**, sans rendu côté serveur.
- Tests d'intégration sur un vrai PostgreSQL, jamais EF InMemory.
- Une convention qui change est mise à jour dans `docs/` dans la même PR.

## Commandes

```bash
./scripts/verify.sh      # vérification complète, obligatoire avant une PR (pas de CI)
dotnet build FamilyAlertBackend/FamilyAlertBackend.slnx
dotnet test --solution FamilyAlertBackend/FamilyAlertBackend.slnx      # PostgreSQL et ConnectionStrings:Tests requis
dotnet ef migrations add <Nom> -p FamilyAlertBackend/src/FamilyAlert.Entities -s FamilyAlertBackend/src/FamilyAlert.Api -o Migrations
dotnet ef migrations has-pending-model-changes -p FamilyAlertBackend/src/FamilyAlert.Entities -s FamilyAlertBackend/src/FamilyAlert.Api
cd FamilyAlert.Web && npx ng build && npx ng test --watch=false && npx prettier --check src
```

Installation locale : [`README.md`](README.md#démarrer-en-local).
