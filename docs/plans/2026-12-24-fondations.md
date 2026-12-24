# Fondations du projet — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Statut :** implémenté.
**Objectif :** un socle qui compile, tourne en local et est vérifié par un script, avec l'accès aux données et l'isolation par établissement, sans fonctionnalité métier.
**Spec :** [`docs/specs/2026-12-24-fondations-design.md`](../specs/2026-12-24-fondations-design.md)
**Branche :** `feature/fondations` (depuis `develop`)
**Stack :** .NET 10, EF Core 10 (Npgsql), xUnit v3, Shouldly, Angular 22, Vitest, PostgreSQL 16.

## Précisions apportées à la spec

1. **Journal** : au lieu de marquer les champs personnels à masquer, on déclare les champs dont la valeur **peut** être écrite (`HasAuditedValue()`). Un oubli masque une valeur au lieu de la divulguer.
2. **État de la base** : le contexte n'étant pas exposé aux services, `HealthService` s'appuie sur les contrôles de santé d'ASP.NET Core (`AddDbContextCheck`).
3. **Contexte technique** : `ICurrentContext` porte l'établissement, l'auteur et le type d'auteur (`User`, `Public`, `System`). Hors connexion, aucun établissement : les lectures filtrées sont vides et les créations refusées.
4. **Garde de `QueryAcrossEstablishments`** : le test analyse les fichiers source et compare les appelants à une liste fermée, vide pour l'instant.

## Écarts constatés à l'implémentation

1. **Pas de `DesignTimeDbContextFactory`** : `dotnet ef` utilise le démarrage de l'API, donc une seule configuration de la connexion (user-secrets).
2. **Transaction annulée automatiquement** si un `SaveAsync` y échoue, au lieu de compter sur une exception levée par le service. `InTransactionAsync` refuse aussi de démarrer avec des changements en attente.
3. **`SortMap`** remplace `SortOptions` : liste fermée de tris par entité, toujours terminée par l'identifiant.
4. **Journal** : `TRUNCATE` refusé aussi, et lecture soumise au même filtre d'établissement.
5. **Requête mal formée** : réponse 400 `request.invalid` au format commun, sans nom de type interne.
6. **Garde élargie** : `ArchitectureTests` interdit aussi aux services le contexte EF Core, `IgnoreQueryFilters`, le SQL brut et les mises à jour en masse.
7. **Un seul fichier d'environnement Angular** : l'adresse de production sera fixée par `mise-en-ligne`.
8. **Tâches 2, 6 et 7** : tests écrits avec le code, sans passage rouge préalable. Pour la tâche 6, le code a ensuite été cassé volontairement pour vérifier que les tests le détectent.
9. **`dotnet-tools.json`** fixe la version de `dotnet ef`, pour tous les postes.
10. **Pas d'intégration continue** : décision du propriétaire, GitHub Actions n'étant pas disponible sur le compte. `scripts/verify.sh` lance les mêmes contrôles en local ; `ci.yml` (tâche 9) est retiré.

## Contraintes globales

- Conventions : [BACKEND](../BACKEND.md), [DATABASE](../DATABASE.md), [FRONTEND](../FRONTEND.md), [TESTING](../TESTING.md), [GIT_WORKFLOW](../GIT_WORKFLOW.md).
- Versions NuGet uniquement dans `Directory.Packages.props`.
- Aucun secret versionné, même en exemple : seulement des marqueurs (`<mot-de-passe>`).
- Un commit par tâche, qui compile et dont les tests passent.

---

### Tâche 1 : Dépôt et solution

**Fichiers — créer :** `.gitignore`, `.editorconfig`, `global.json`, et dans `FamilyAlertBackend/` : `FamilyAlertBackend.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `src/FamilyAlert.{Models,Entities,Api}/`, `tests/FamilyAlert.Tests/`, `tests/.editorconfig`.

- [x] `.gitignore` : IDE, `bin/`, `obj/`, `node_modules/`, `dist/`, `.angular/`, `.env`, `*.local.json`.
- [x] `global.json` : SDK `10.0.100`, `rollForward: latestFeature`, exécution des tests par `Microsoft.Testing.Platform` (requis par xUnit v3).
- [x] `Directory.Build.props` : `net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended`, version `0.1.0`.
- [x] Références : `Entities` → `Models` ; `Api` → les deux ; `Tests` → `Api`.
- [x] Versions de départ, à actualiser au dernier correctif stable :

| Package | Version | Projet |
| --- | --- | --- |
| `Microsoft.EntityFrameworkCore`, `.Relational`, `.Design` | 10.0.16 | Entities, Api |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | Entities |
| `EFCore.NamingConventions` | 10.0.1 | Entities |
| `Microsoft.AspNetCore.OpenApi` | 10.0.16 | Api |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 10.0.16 | Api |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.16 | Tests |
| `Microsoft.Extensions.TimeProvider.Testing` | 10.11.1 | Tests |
| `xunit.v3` / `Shouldly` | 4.0.4 / 4.3.0 | Tests |

- [x] Vérification : `dotnet build` sans avertissement. Commit `chore: crée la solution backend`.

### Tâche 2 : Contrats partagés (`Models`)

**Fichiers — créer :** `ApiResponse.cs`, `Pagination.cs`, `JsonDefaults.cs`, `HealthModels.cs`, `CommonErrorCodes.cs` ; `tests/…/Services/JsonDefaultsTests.cs`.

**Interfaces produites :**

```csharp
public class ApiResponse { bool Success; string? ErrorCode; IReadOnlyDictionary<string, string[]>? Details; }
public sealed class ApiResponse<T> : ApiResponse { T? Data; static Ok(T data); static Fail(string errorCode, …); }

public record PageRequest(int Offset = 0, int Limit = 20) { public const int MaxLimit = 100; }
public sealed record PageMeta(int Offset, int Limit, int Total);
public sealed record PaginatedResponse<T>(PageMeta Meta, IReadOnlyList<T> Data);
```

- [x] Test qui échoue : une réponse est écrite en snake_case, une énumération en chaîne.
- [x] Implémenter, tests verts. Commit `feat(fondations): ajoute les contrats communs de l'API`.

### Tâche 3 : Entités de base et contexte

**Fichiers — créer dans `Entities` :** `Data/EntityBase.cs`, `Data/AuditableEntity.cs`, `Data/EstablishmentEntity.cs`, `Data/ISoftDeletable.cs`, `Data/IVersioned.cs`, `Data/ActorType.cs`, `Data/ICurrentContext.cs`, `FamilyAlertDataContext.cs`, `DesignTimeDbContextFactory.cs`.
**Tests — créer :** `Fixtures/TestDatabaseFixture.cs`, `Fixtures/TestDataContext.cs`, `Fixtures/TestCurrentContext.cs`, `Fixtures/TestNote.cs`, `Services/EntityBaseTests.cs`.

**Interfaces produites :**

```csharp
public interface ICurrentContext { Guid? EstablishmentId { get; } Guid? ActorId { get; } ActorType ActorType { get; } }
public abstract class EntityBase { public Guid Id { get; protected init; } = Guid.CreateVersion7(); }
public abstract class AuditableEntity : EntityBase { CreatedAt; UpdatedAt; CreatedBy; UpdatedBy; }
public abstract class EstablishmentEntity : AuditableEntity { public Guid EstablishmentId { get; internal set; } }
public interface ISoftDeletable { DateTimeOffset? DeletedAt { get; set; } }
public interface IVersioned { uint Version { get; } }   // colonne système xmin
```

- [x] `FamilyAlertDataContext` reste héritable et reçoit `DbContextOptions`, `ICurrentContext`, `TimeProvider`.
- [x] `TestDatabaseFixture` : crée `familyalert_test_<id>`, applique les migrations, puis les tables fictives par script ; supprime la base à la fin. Refuse une chaîne `Tests` absente ou identique à `Default`, avec un message explicite.
- [x] `TestNote` : entité fictive d'établissement, versionnée et supprimable logiquement, avec un champ à valeur journalisée et un champ personnel. Elle n'existe que dans le projet de tests.
- [x] Commit `feat(fondations): ajoute les entités de base et le contexte de données`.

### Tâche 4 : Isolation et enregistrement

**Fichiers — créer :** `Tests/Services/IsolationTests.cs`, `Tests/Services/SoftDeleteTests.cs`. **Modifier :** `FamilyAlertDataContext.cs`.

- [x] **Tests qui échouent :**
  - `Query_OtherEstablishment_ReturnsNothing`
  - `Query_WithoutEstablishment_ReturnsNothing`
  - `Add_SetsEstablishmentFromContext`
  - `Add_WithoutEstablishment_IsRefused`
  - `Save_EntityOfOtherEstablishment_IsRefusedAndNothingIsSaved`
  - `Save_ChangedEstablishment_IsRefused`
  - `IgnoreSoftDelete_KeepsEstablishmentFilter`
- [x] **Implémenter** les filtres nommés d'EF Core 10, posés dans `OnModelCreating` sur chaque type concerné :

```csharp
public static class QueryFilters { public const string Establishment = "establishment"; public const string SoftDelete = "soft_delete"; }

builder.Entity<T>().HasQueryFilter(QueryFilters.Establishment, e => e.EstablishmentId == CurrentEstablishmentId);
builder.Entity<T>().HasQueryFilter(QueryFilters.SoftDelete, e => e.DeletedAt == null);
```

- [x] À l'enregistrement, avant toute écriture : dates et auteur, établissement à la création, refus si l'établissement d'origine ou courant diffère du contexte, suppression transformée en `DeletedAt`.
- [x] Une écriture croisée est une erreur de programmation : exception `CrossEstablishmentWriteException`, traduite en 500 et journalisée, pas un refus métier.
- [x] Tests verts. Commit `feat(fondations): isole les données par établissement`.

### Tâche 5 : Journal des actions

**Fichiers — créer :** `Data/AuditLogEntry.cs`, `Configurations/AuditLogEntryConfiguration.cs`, `Extensions/AuditConfigurationExtensions.cs` (`HasAuditedValue()`), `Migrations/…_AddAuditLog.cs`, `Tests/Services/AuditLogTests.cs`.

- [x] **Tests qui échouent :**
  - `Save_WritesAuditEntryWithAction`
  - `Save_WhenSaveFails_WritesNoAuditEntry`
  - `Save_PersonalField_LogsNameWithoutValue`
  - `Save_AuditedField_LogsOldAndNewValue`
  - `AuditLog_UpdateOrDelete_IsRefusedByDatabase`
- [x] Table `audit_log` : date, type d'auteur, auteur, établissement, type et identifiant d'entité, action, changements en `jsonb`. Index sur `(establishment_id, occurred_at)` et `(entity_type, entity_id)`.
- [x] Migration `AddAuditLog`, complétée par le déclencheur SQL `BEFORE UPDATE OR DELETE` qui lève une erreur. `Down` le supprime.
- [x] `has-pending-model-changes` : aucun changement. Commit `feat(fondations): journalise les actions dans une table non modifiable`.

### Tâche 6 : `IRepository` et `BaseRepository`

**Fichiers — créer :** `Repositories/IRepository.cs`, `Repositories/Repository.cs`, `Repositories/BaseRepository.cs`, `Repositories/SaveOutcome.cs`, `Extensions/PaginationExtensions.cs`, `Extensions/SortOptions.cs`, `Tests/Services/RepositoryTests.cs`, `Tests/Services/PaginationTests.cs`, `Tests/Services/ArchitectureTests.cs`, `Tests/Fixtures/SqlCapture.cs`.

**Interface produite :** celle de la spec, sans exposition du contexte.

- [x] **Tests qui échouent :**
  - `Add_BeforeSave_WritesNothing`
  - `Save_ModifiedField_UpdatesOnlyChangedColumns` (sur le SQL capturé)
  - `Save_StaleVersion_ReturnsConcurrentUpdate`
  - `Save_Duplicate_ReturnsUniqueViolation`
  - `InTransaction_WhenWorkThrows_RollsBackEverything`
  - `InTransaction_WhenReplayed_StartsFromCleanTracker`
  - `Query_WithProjection_SelectsOnlyDtoColumns`
  - `Paginate_ClampsLimitAndReturnsTotal`
  - `QueryAcrossEstablishments_IsCalledOnlyByAllowedServices`
- [x] **Implémenter** l'enregistrement :

```csharp
public async Task<SaveOutcome> SaveAsync(CancellationToken ct)
{
    try
    {
        await context.SaveChangesAsync(ct);
        return SaveOutcome.Saved;
    }
    catch (DbUpdateConcurrencyException)
    {
        context.ChangeTracker.Clear();
        return SaveOutcome.ConcurrentUpdate;
    }
    catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
    {
        context.ChangeTracker.Clear();
        return SaveOutcome.UniqueViolation;
    }
}
```

- [x] `InTransactionAsync` : passe par la stratégie de reprise d'EF Core, vide le suivi avant chaque essai et ne valide qu'à la fin. Un `SaveAsync` en échec à l'intérieur doit conduire le bloc à lever une exception ; documenté sur l'interface.
- [x] `QueryAcrossEstablishments` lève le filtre d'établissement seulement.
- [x] `BaseRepository` : constructeur `(IRepository repository)`, propriété protégée `Repository`, rien d'autre.
- [x] Tests verts. Commit `feat(fondations): ajoute IRepository et BaseRepository`.

### Tâche 7 : API et état de santé

**Fichiers — créer dans `Api` :** `Program.cs`, `Controllers/HealthController.cs`, `Services/HealthService.cs`, `Services/CurrentContext.cs`, `Services/Interfaces/IHealthService.cs`, `Extensions/ServiceCollectionExtensions.cs`, `Extensions/ApplicationBuilderExtensions.cs`, `Extensions/GlobalExceptionHandler.cs`, `Extensions/DatabaseOptions.cs`, `appsettings.json`, `appsettings.Development.json` ; `Tests/Fixtures/ApiFactory.cs`, `Tests/Controllers/HealthControllerTests.cs`, `Tests/Controllers/ErrorHandlingTests.cs`.

- [x] **Tests qui échouent :** santé en 200 ; base injoignable en 503 (`health.database_unreachable`) ; exception en 500 (`server.unexpected`) sans message technique ; démarrage refusé sans `ConnectionStrings:Default` ; route `/api` inconnue en 404 JSON.
- [x] Câblage : Npgsql avec `EnableRetryOnFailure` (3 essais), snake_case, `IRepository` en `Scoped`, `TimeProvider.System`, CORS `http://localhost:4200` et OpenAPI en développement seulement.
- [x] Le contrôle de santé a un délai de 5 secondes, pour ne pas attendre toutes les reprises.
- [x] `CurrentContext` provisoire : aucun établissement, auteur `Public` pendant une requête, `System` sinon.
- [x] Tests verts. Commit `feat(fondations): expose l'état de santé et gère les erreurs`.

### Tâche 8 : Frontend

**Fichiers — créer :** `FamilyAlert.Web/` (Angular 22, `NgModule`, sans zone.js, SCSS, Vitest, sans rendu serveur), `core/`, `shared/shared-module.ts`, `public/`, `workspace/`, `super-admin/` (un module et un routage chacun), `environments/`, `proxy.conf.json`.

- [x] Schematics en `"standalone": false`, composants `OnPush`, `index.html` en `lang="fr"`.
- [x] Trois espaces chargés à la demande : `/`, `/espace`, `/superadmin`.
- [x] **Tests qui échouent :** la page provisoire affiche « vérification », « disponible », puis l'erreur avec un bouton « Réessayer » qui relance l'appel.
- [x] `HealthService` dans `public/data-access/`, URL construite sur `environment.apiBaseUrl`.
- [x] Budget du bundle initial : avertissement à 350 ko, erreur à 450 ko.
- [x] `ng build` et `ng test --watch=false` verts. Commit `feat(fondations): crée l'application Angular`.

### Tâche 9 : Intégration continue

**Fichiers — créer :** `.github/workflows/ci.yml`.

- [x] Déclenchée sur les pushs et PR vers `develop` et `master`, droits limités à `contents: read`.
- [x] Job backend : service `postgres:16`, build `Release`, tests, `has-pending-model-changes`.
- [x] Job frontend : Node 22, `npm ci`, `ng build`, `ng test --watch=false`.
- [x] Commit `ci: vérifie le backend et le frontend`.

### Tâche 10 : Documentation et vérification finale

**Fichiers — modifier :** `README.md`, `CLAUDE.md` (commandes), `docs/README.md`, la spec, ce plan. **Créer :** `FamilyAlertBackend/scripts/create-local-database.sql`, sans mot de passe.

- [x] README : prérequis, création de la base, user-secrets, lancement de l'API et du site.
- [x] Tests backend et frontend : 0 échec. Builds : 0 avertissement.
- [x] Parcours manuel : API et site lancés, page provisoire vérifiée sur téléphone et ordinateur, puis base arrêtée pour voir l'erreur.
- [x] Recherche de secrets dans les fichiers ajoutés : aucun.
- [x] Spec passée à `Implémentée`, écarts constatés notés en tête de ce plan.
- [x] Pull request de `feature/fondations` vers `develop`, `scripts/verify.sh` sans erreur. La fusion est faite par le propriétaire.
