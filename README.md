# FamilyAlert

Plateforme qui aide les établissements de santé à publier des communiqués lorsqu'ils recherchent les proches d'un patient ou d'un défunt, et qui permet au public de les consulter, de les partager et de transmettre une information.

- **Backend** : API ASP.NET Core (.NET 10), PostgreSQL.
- **Frontend** : Angular 22.

## État du projet

Les fondations techniques sont en place : accès aux données, isolation par établissement, journal des actions, tests et script de vérification. Aucune fonctionnalité métier n'est encore disponible. La suite est dans la [feuille de route](docs/README.md#feuille-de-route).

## Démarrer en local

Prérequis : SDK .NET 10, Node.js 22.22.3 ou plus récent (branche 22), PostgreSQL 16. Toutes les commandes se lancent depuis la racine du dépôt.

1. Créer le compte et la base (le mot de passe est demandé à l'écran) :

   ```bash
   psql -U postgres -f FamilyAlertBackend/scripts/create-local-database.sql
   ```

2. Enregistrer les connexions, hors du dépôt :

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=familyalert;Username=familyalert;Password=<mot-de-passe>" --project FamilyAlertBackend/src/FamilyAlert.Api
   dotnet user-secrets set "ConnectionStrings:Tests" "Host=localhost;Database=postgres;Username=familyalert;Password=<mot-de-passe>" --project FamilyAlertBackend/tests/FamilyAlert.Tests
   ```

3. Créer les tables :

   ```bash
   dotnet tool restore
   dotnet ef database update -p FamilyAlertBackend/src/FamilyAlert.Entities -s FamilyAlertBackend/src/FamilyAlert.Api
   ```

4. Lancer l'API (`http://localhost:5180`) :

   ```bash
   dotnet run --project FamilyAlertBackend/src/FamilyAlert.Api
   ```

5. Dans un autre terminal, lancer le site (`http://localhost:4200`) :

   ```bash
   cd FamilyAlert.Web
   npm ci
   npm start
   ```

La page d'accueil doit afficher « Le service est disponible. »

## Tests

```bash
dotnet test --solution FamilyAlertBackend/FamilyAlertBackend.slnx
```

```bash
cd FamilyAlert.Web && npx ng test --watch=false
```

Tout vérifier avant une pull request (sous Windows, depuis Git Bash) :

```bash
./scripts/verify.sh
```

## Documentation

- [`docs/README.md`](docs/README.md) : méthode de travail et feuille de route.
- [`docs/produit/`](docs/produit/README.md) : le besoin (documents d'analyse DA-00 à DA-03) et les décisions prises depuis.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) : structure du code et règles de dépendance.

Aucune donnée réelle de patient, aucun mot de passe et aucune clé ne doivent être ajoutés à ce dépôt, qui est public.
