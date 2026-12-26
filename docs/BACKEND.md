# Conventions backend (C# / ASP.NET Core)

## Langue

- Code et noms techniques : **anglais**. Documentation et messages affichés : **français**.
- Le serveur renvoie un **code d'erreur stable** ; l'interface compose le texte affiché.

## Style C#

- `net10.0`, `Nullable` et `ImplicitUsings` activés, avertissements traités comme erreurs.
- Espace de noms au niveau du fichier, qui suit le dossier. Un type public par fichier.
- Classes `sealed` par défaut ; `record` pour les DTO, `class` pour les entités.
- Méthodes asynchrones suffixées `Async`, `CancellationToken ct` en dernier paramètre, propagé jusqu'à EF Core.
- Injection par constructeur principal.
- Heure : `DateTimeOffset` en UTC, obtenue par un `TimeProvider` injecté, jamais `DateTime.Now`.
- Un commentaire explique une contrainte ou un « pourquoi », jamais ce que le code dit déjà.

Forme d'un service :

```csharp
public sealed class CaseService(IRepository repository, ICurrentUserService currentUser)
    : BaseRepository(repository), ICaseService
{
    public async Task<ApiResponse<PaginatedResponse<CaseListItemDto>>> SearchAsync(CaseFilter filter, CancellationToken ct)
    {
        var page = await Repository.Query<Case>()
            .Search(filter.Q)
            .Sort(filter.Sort)
            .Select(CaseExtensions.ToListItem)   // expression traduite en SQL
            .PaginateAsync(filter, ct);

        return ApiResponse<PaginatedResponse<CaseListItemDto>>.Ok(page);
    }
}
```

## API REST

- Préfixe `/api`, routes en kebab-case, ressources au pluriel.

| Espace | Préfixe | Accès |
| --- | --- | --- |
| Établissement | `/api/…` | Utilisateur connecté, selon ses permissions |
| Administration d'un établissement | `/api/admin/…` | Permission d'administrer |
| Superadmin | `/api/super-admin/…` | Superadmin |
| Public | `/api/public/…` | Sans connexion, avec limitation des envois |

- JSON en **snake_case**, énumérations en **chaînes**, dans l'adresse aussi (`?status=pending_approval`).
- Toutes les réponses utilisent `ApiResponse` ou `ApiResponse<T>`.
- Listes paginées par `limit` / `offset`, `limit` plafonné côté serveur, réponse avec `meta { offset, limit, total }`. Le tri se termine toujours par `id`, pour un ordre stable.

| Code | Usage |
| --- | --- |
| 200 / 201 | Succès |
| 400 | Requête mal formée |
| 401 / 403 | Non connecté / permission manquante |
| 404 | Introuvable, ou appartenant à un autre établissement |
| 409 | Conflit : modification simultanée, décision déjà prise |
| 422 | Règle métier refusée |
| 429 | Trop d'envois |

## Erreurs

- Un refus métier n'est pas une exception : le service renvoie un échec avec un code constant (ex. `release.already_decided`). `ToResult()` associe ce code au code HTTP dans `ApiResults`, 422 par défaut.
- Une exception non prévue remonte jusqu'au gestionnaire global, qui la journalise et renvoie une erreur 500 **sans détail technique**. Pas de `try/catch` général dans un service, et jamais de message d'exception renvoyé au client.

## Permissions

- Le code vérifie des **permissions**, jamais des noms de rôles : les rôles sont renommables et configurables par l'établissement (DA-00 §5).
- Sur une route : `[RequirePermission(…)]` ou `[SuperAdminOnly]`.
- L'utilisateur courant se lit par `ICurrentUserService`.

## Configuration et secrets

- Options typées, validées au démarrage.
- Aucun secret dans le dépôt, même en commentaire : `dotnet user-secrets` en local, variables d'environnement en production.

## Journalisation technique

- Messages structurés, sans interpolation de chaîne.
- Jamais de jeton, de mot de passe, de nom de patient ni de coordonnées dans les logs.
- À ne pas confondre avec le **journal des actions** (RG-10), stocké en base : voir [DATABASE.md](DATABASE.md#journal-des-actions).
