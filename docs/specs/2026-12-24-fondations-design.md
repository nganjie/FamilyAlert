# Design — Fondations du projet

Date : 2026-12-24
Statut : Implémentée
Branche : `feature/fondations`
Plan : [`docs/plans/2026-12-24-fondations.md`](../plans/2026-12-24-fondations.md)

## Objectif

Disposer d'un socle qui compile, tourne en local et est vérifié automatiquement, sur lequel chaque fonctionnalité viendra se poser. Il fixe surtout l'**accès aux données** et l'**isolation par établissement**, qui coûteraient cher à corriger plus tard. Aucune fonctionnalité métier n'est livrée ici.

## État actuel

Le dépôt ne contient que de la documentation.

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| D1 | Accès aux données | `IRepository` léger et `BaseRepository` ; projection SQL, jeton de version, journal automatique | validée |
| D2 | Rendu côté serveur | Aucun | validée |
| D3 | Dossiers racine | `FamilyAlertBackend/` et `FamilyAlert.Web/` | validée |
| D4 | Projets backend | `Models`, `Entities`, `Api` et un projet de tests | validée |
| D5 | Angular | `NgModule`, sans zone.js, signals | validée |
| D6 | Base de données | PostgreSQL 16, extérieur au dépôt | validée |
| D7 | Journal des actions | Champs modifiés **sans leurs valeurs** pour les données de personnes ; table protégée par un déclencheur | validée |
| D8 | Clés primaires | UUID v7 générés par l'application | validée |
| D9 | Tests | xUnit v3, Shouldly, PostgreSQL réel ; Vitest pour le frontend | validée |

## Périmètre

### A. Dépôt

- `.gitignore`, `.editorconfig`, `global.json` (SDK .NET 10).
- `Directory.Build.props` (avertissements = erreurs) et `Directory.Packages.props` (versions centralisées).

### B. Accès aux données (`FamilyAlert.Entities`)

```csharp
public interface IRepository
{
    IQueryable<T> Query<T>() where T : class;                       // lecture, sans suivi
    IQueryable<T> Track<T>() where T : class;                       // lecture pour modification
    IQueryable<T> QueryAcrossEstablishments<T>() where T : class;   // usages listés dans ARCHITECTURE.md

    void Add<T>(T entity) where T : class;
    void AddRange<T>(IEnumerable<T> entities) where T : class;
    void Remove<T>(T entity) where T : class;
    void ExpectVersion<T>(T entity, uint version) where T : class, IVersioned;

    Task<SaveOutcome> SaveAsync(CancellationToken ct);              // Saved, ConcurrentUpdate, UniqueViolation
    Task<TResult> InTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken ct);
}
```

- `BaseRepository` : classe de base des services, donne accès à `Repository`.
- Classes de base : `EntityBase` (identifiant), `AuditableEntity` (dates et auteurs), `EstablishmentEntity` (`EstablishmentId`).
- `FamilyAlertDataContext` :
  - filtres globaux nommés pour l'établissement et la suppression logique, posés automatiquement sur les entités concernées ;
  - à l'enregistrement : dates, auteur, `EstablishmentId`, journal ;
  - refus d'une écriture vers un autre établissement.
- `ICurrentContext` : établissement et auteur en cours. Ici, seulement l'interface et une version de test ; la connexion réelle vient avec `comptes-etablissements`.
- Extensions communes : `PaginateAsync`, base de `Sort`.
- Première migration : `audit_log` et son déclencheur.

### C. API (`FamilyAlert.Api`)

- Câblage : EF Core avec reprise après coupure, JSON snake_case, énumérations en chaînes, CORS de développement, OpenAPI en développement, options validées au démarrage.
- `GlobalExceptionHandler` : erreur 500 sans détail technique.

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| GET | `/api/health` | publique | `ApiResponse<HealthDto>` ; 200, ou 503 si la base est injoignable |

### D. Frontend (`FamilyAlert.Web`)

- Application Angular 22, `AppModule`, `SharedModule`, espaces `public/`, `workspace/` et `super-admin/` chargés à la demande.
- Page provisoire qui affiche l'état de `/api/health`.
- Budget de taille contrôlé par le build.

### E. Vérification

Pas d'intégration continue (décision du propriétaire, 2026-12-24). `scripts/verify.sh`, à lancer en local avant chaque PR :

- backend : build, tests sur un vrai PostgreSQL 16, contrôle des migrations en attente ;
- frontend : `npm ci`, format, build, tests.

### F. Documentation

README racine : prérequis et démarrage local.

## Données personnelles

Aucune. Le journal est conçu pour ne jamais recevoir les valeurs de champs portant sur une personne.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Base injoignable | L'API démarre ; `/api/health` répond 503 |
| Chaîne de connexion absente | Échec immédiat au démarrage, message explicite |
| Aucun établissement dans le contexte | Une lecture ne renvoie rien ; une création est refusée |
| Écriture vers un autre établissement | Refusée, rien n'est enregistré |
| Deux modifications simultanées | La première réussit, la seconde reçoit `ConcurrentUpdate` |
| Coupure pendant une transaction | Le bloc est rejoué ; aucune donnée en double |

## Tests attendus

Les mécanismes sont testés avec des entités fictives, présentes seulement dans le projet de tests.

- **Isolation** : lecture filtrée, création rattachée au bon établissement, écriture croisée refusée, `EstablishmentId` immuable.
- **Filtres** : ignorer la suppression logique ne lève pas le filtre d'établissement.
- **Écriture** : rien n'est enregistré avant `SaveAsync` ; seules les colonnes modifiées sont écrites ; conflit et doublon correctement signalés.
- **Journal** : écrit avec l'action, absent si elle échoue, sans valeur de champ personnel, non modifiable en base.
- **Projection** : une liste ne lit que les colonnes de son DTO (vérifié sur le SQL produit).
- **Garde** : liste fermée des appelants de `QueryAcrossEstablishments`.
- **API** : `/api/health` en 200 ; exception non gérée en 500 sans détail.
- **Frontend** : la page provisoire affiche l'état et l'erreur.

## Non-objectifs

- Connexion, comptes, rôles et entité `Establishment` : `comptes-etablissements`.
- File des tâches de fond : ajoutée avec `validation`, première fonctionnalité qui envoie une notification.
- Style de l'interface : `design-system`.
- Déploiement : `mise-en-ligne`.

## Risques et limites connues

- Le filtre d'établissement est appliqué par l'application, pas par PostgreSQL : une requête SQL écrite à la main le contournerait. Une sécurité au niveau des lignes en base pourra s'y ajouter ; à décider dans `comptes-etablissements`.
- `IRepository` est une couche de plus au-dessus d'EF Core : elle doit rester légère et ne recevoir aucune méthode propre à une entité.
