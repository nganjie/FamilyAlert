# FamilyAlert

Plateforme qui aide les établissements de santé à publier des communiqués lorsqu'ils recherchent les proches d'un patient ou d'un défunt, et qui permet au public de les consulter, de les partager et de transmettre une information.

- **Backend** : API ASP.NET Core (.NET 10), PostgreSQL.
- **Frontend** : Angular 22.

## État du projet

Le parcours complet est en place : inscription et validation des établissements, dossiers, validation et publication des avis, portail public, appels reçus, clôture, diffusion, résultats et demandes de recherche. Il reste la publication directe sur Facebook. Détail dans la [feuille de route](docs/README.md#feuille-de-route).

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

   Ajouter la clé qui signe les sessions (32 octets au moins) et l'adresse du premier superadmin :

   ```bash
   dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -hex 32)" --project FamilyAlertBackend/src/FamilyAlert.Api
   dotnet user-secrets set "SuperAdmin:Email" "superadmin@exemple.test" --project FamilyAlertBackend/src/FamilyAlert.Api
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

### Première connexion

En développement, aucun e-mail ni SMS ne part : liens et codes s'affichent dans le terminal de l'API.

1. Au premier démarrage, l'API y affiche le lien d'activation du superadmin. L'ouvrir et choisir un mot de passe. Si le lien a expiré, redémarrer l'API en affiche un nouveau.
2. Se connecter sur `/connexion` ; le code demandé est aussi dans le terminal.
3. Pour un établissement : remplir `/inscrire-un-etablissement`, accepter la demande dans l'espace superadmin, puis ouvrir le lien d'activation de son administrateur.

Hors développement, l'API refuse de démarrer sans `Email:Host`, `Email:From` et `Site:BaseUrl`, fournis comme les autres secrets par des variables d'environnement. `Notifications:ReminderMinutes` règle le délai avant la relance d'un avis non traité (120 par défaut). Sans compte Twilio (section `Sms`), les demandes de recherche y restent fermées.

## Mettre en ligne

Installation sur un serveur, HTTPS, sauvegardes et restauration : [`docs/DEPLOIEMENT.md`](docs/DEPLOIEMENT.md).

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
- [`docs/formation/`](docs/formation/README.md) : les guides de formation des utilisateurs, un par rôle.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) : structure du code et règles de dépendance.

Aucune donnée réelle de patient, aucun mot de passe et aucune clé ne doivent être ajoutés à ce dépôt, qui est public.
