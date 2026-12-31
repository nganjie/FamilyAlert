# Architecture

Structure du code et règles de dépendance. Le besoin est dans [`produit/`](produit/README.md).

## Vue d'ensemble

```
   Public (sans compte)      Établissements, superadmin
            └──────────┬──────────┘
                ┌──────▼───────┐
                │  Angular 22  │   application servie en fichiers statiques
                └──────┬───────┘
                       │ HTTPS / JSON
                ┌──────▼───────┐       ┌───────────────────────────┐
                │ API .NET 10  │──────►│ E-mail, Facebook, SMS     │
                │ + tâches de  │       │ (derrière des interfaces) │
                │   fond       │       └───────────────────────────┘
                └──┬────────┬──┘
          ┌────────▼───┐ ┌──▼──────────────┐
          │ PostgreSQL │ │ Fichiers privés │
          └────────────┘ └─────────────────┘
```

**Seule l'API touche la base et les fichiers.** Une règle métier n'existe qu'à un seul endroit : un service de l'API.

## Structure du dépôt

```
FamilyAlert/
├── FamilyAlertBackend/
│   ├── FamilyAlertBackend.slnx
│   ├── Directory.Build.props        réglages communs
│   ├── Directory.Packages.props     versions NuGet centralisées
│   ├── src/
│   │   ├── FamilyAlert.Models/
│   │   ├── FamilyAlert.Entities/
│   │   └── FamilyAlert.Api/
│   └── tests/
│       └── FamilyAlert.Tests/
├── FamilyAlert.Web/                 application Angular (voir FRONTEND.md)
├── docs/
└── scripts/                         vérification avant une PR
```

## Projets backend

```
FamilyAlert.Models  ◄───  FamilyAlert.Entities  ◄───  FamilyAlert.Api
```

| Projet | Rôle | Dépend de |
| --- | --- | --- |
| `Models` | Ce qui circule sur le réseau : DTO, requêtes, `ApiResponse`, pagination, énumérations | rien |
| `Entities` | Ce qui est stocké : entités, contexte EF Core, configurations, migrations, `IRepository`, extensions de requêtes | `Models` |
| `Api` | Ce qui est exposé et décidé : contrôleurs, services, tâches de fond | `Models`, `Entities` |

```
FamilyAlert.Entities/
├── FamilyAlertDataContext.cs     audit, jeton de version et filtres globaux
├── Data/                         entités et classes de base
├── Configurations/               une classe IEntityTypeConfiguration<T> par entité
├── Repositories/                 IRepository, Repository, BaseRepository
├── Extensions/                   Search, Sort, projection en DTO, Paginate
├── Seeding/                      données initiales idempotentes
└── Migrations/

FamilyAlert.Api/
├── Program.cs
├── Controllers/                  Admin…, SuperAdmin…, Public… selon l'espace
├── Services/
│   └── Interfaces/
└── Extensions/                   câblage de démarrage et tâches de fond, sans règle métier
```

## Règles des services

- **Tout le métier est dans un service.** Un contrôleur vérifie la forme de la requête, appelle un service et traduit le résultat en code HTTP.
- Chaque service a son interface dans `Services/Interfaces/`. Contrôleurs et services ne dépendent que d'interfaces.
- Un service par domaine fonctionnel, découpé quand il dépasse quelques centaines de lignes.
- Les calculs purs (statut d'un dossier, composition d'un communiqué, score) n'accèdent pas à la base et reçoivent l'heure par `TimeProvider`.
- Les services externes passent par une interface, remplacée par un faux dans les tests.

## Accès aux données

Les services qui lisent ou écrivent héritent de `BaseRepository` et passent par `IRepository`. Le contexte EF Core n'est jamais exposé aux services.

| Besoin | Règle |
| --- | --- |
| Lire | `Query<T>()` : sans suivi, avec les filtres globaux. Terminer par une projection en DTO **traduite en SQL**, pour ne lire que les colonnes utiles. |
| Lire pour modifier | `Track<T>()` : entité suivie. EF Core n'écrit que les colonnes modifiées. |
| Écrire | `Add`, `AddRange`, `Remove` **préparent** ; seul `SaveAsync` enregistre, **une fois** à la fin de l'opération métier. Changements et journal partent dans la même transaction. |
| Modification simultanée | `ExpectVersion` compare le jeton de version lu par l'appelant. Un conflit renvoie un refus métier (409), jamais une écriture silencieuse. Si la demande ne change rien (`HasChanges`), elle réussit : c'est un renvoi après une réponse perdue. |
| Plusieurs enregistrements indispensables | `InTransactionAsync`, compatible avec la reprise après coupure. Tout est annulé si un `SaveAsync` y échoue. Le bloc peut être rejoué : aucun appel externe à l'intérieur. |
| Requête réutilisée | Extension dans `Entities/Extensions/` : `Search`, `Sort` (déclaré avec `SortMap`), projection, `PaginateAsync`. |

Interdits : `.Result` et `.Wait()`, une conversion en DTO exécutée en mémoire sur une liste, une mise à jour en masse (`ExecuteUpdate`, `ExecuteDelete`) sur une entité journalisée.

## Isolation par établissement

Chaque donnée d'établissement porte `establishment_id` (RG-16). L'isolation est assurée à un seul endroit, le contexte EF Core :

- **En lecture**, un filtre global nommé limite chaque requête à l'établissement de l'utilisateur connecté. Sans établissement connu, la requête ne renvoie rien.
- **En écriture**, `establishment_id` est renseigné à la création, puis immuable. Une écriture qui vise un autre établissement est refusée.
- **Pour relier deux données**, un identifiant reçu du client est d'abord relu par `Query` ou `Track` : une clé étrangère seule ne vérifie pas l'établissement.

La seule exception est `QueryAcrossEstablishments<T>()`, réservée à :

| Usage | Limite |
| --- | --- |
| Espace public et plan du site | Versions publiées de dossiers en cours, champs publiés seulement (`PublicReleaseService`, filtre `VisibleToPublic`) |
| « J'ai une information » | L'avis visible dont on connaît l'adresse, pour trouver son dossier ; le retour est ensuite écrit dans le périmètre de cet établissement (`PublicFeedbackService`) |
| Superadmin et session | Établissements, comptes et statistiques agrégées (`PlatformStatisticsService`), jamais le contenu des dossiers |
| Tâches de fond | Traitement technique ; un établissement à la fois quand le métier est concerné |
| Moteur de correspondance | Champs comparés seulement (`MatchingService`) ; chaque piste est écrite dans le périmètre de l'établissement du dossier |
| Modération des recherches | Nombre de pistes d'une demande, jamais les dossiers (`SearchModerationService`) |

`IEstablishmentScope.RunAsync` sert le cas inverse : agir **au nom d'un seul établissement** quand l'appelant n'en a pas, par exemple pour créer ses rôles à l'acceptation ou envoyer une notification. L'isolation reste active pendant le bloc.

`IPageCounter` écrit les compteurs d'un avis en une instruction SQL, sans passer par `IRepository` : deux visiteurs au même instant comptent tous les deux. Le filtre d'établissement ne le protège pas ; seul `PublicReleaseService` l'appelle, pour un avis qu'il vient de relire.

`Account`, `AccountSession`, `AccountToken` et `TrustedDevice` ne portent pas d'établissement : le filtre ne les protège pas. Seuls les services de compte les interrogent. Ailleurs, un compte s'atteint à travers son `User`, qui est filtré.

`SearchRequest` et ses codes, SMS et signalements n'appartiennent à aucun établissement. Un établissement n'atteint une demande qu'à travers sa `MatchProposal`, qui est filtrée ; une piste écartée ou expirée ne montre plus la personne recherchée.

`ArchitectureTests` vérifie les appelants de ces accès, et qu'aucun service ne contourne `IRepository`. En ajouter un exige de modifier ce test et ce tableau.

## Tâches de fond et services externes

- Notifications, publications et relances passent par une **file stockée en base**, remplie dans le même enregistrement que l'action métier. Rien n'est perdu si l'API s'arrête.
- Une tâche de fond prend les travaux un par un, avec un nombre d'essais limité. L'échec d'un canal ne bloque pas les autres (RP-04).
- Une notification est revérifiée au moment de l'envoi : elle est ignorée si l'avis a changé d'état, ou si la personne ou l'établissement n'a plus accès. L'essai est compté avant l'envoi ; après cinq échecs, elle est abandonnée. Un envoi aux médias suit la même règle : annulé si l'avis n'est plus en ligne.
- Un travail peut être rejoué : il vérifie d'abord s'il a déjà été exécuté.
- Le moteur relit les dossiers à chaque passage et n'enregistre une piste qu'une fois par demande et par dossier. Un SMS suit la même file ; sans fournisseur (`ISmsSender.IsAvailable`), aucune demande ne peut être déposée.

## Session

- Un jeton JWT, sans cookie, qui ne porte que le compte et la session. Il est gardé dans l'onglet, ou dans le navigateur sur un appareil personnel.
- **Tout est relu en base à chaque requête** : session, compte, établissement et permissions. Un droit retiré, un compte désactivé ou un établissement suspendu prend effet aussitôt.
- Se déconnecter ferme la session de cet appareil seulement ; changer de mot de passe ferme toutes les autres.
- Liens et jetons d'appareil : seule leur empreinte est en base. Codes à 6 chiffres : HMAC avec une clé du serveur.

## Sécurité

- **Toute route est fermée par défaut.** Une route publique porte `[AllowAnonymous]` et figure dans la liste d'`AccessTests` ; les autres portent `[RequirePermission(…)]` ou `[SuperAdminOnly]` si la connexion ne suffit pas.
- Le serveur vérifie la permission à chaque requête ; l'interface ne fait que masquer.
- Une ressource d'un autre établissement répond 404, pas 403.
- En production, `deploy/web/security-headers.conf` interdit tout script intégré ou extérieur : un nouveau service appelé par le navigateur doit y être ajouté. L'API y est autorisée d'après `environment.prod.ts`.
- L'API n'accepte les navigateurs que depuis `Site:BaseUrl` (CORS).
- L'API croit `X-Forwarded-For` parce que son port n'est ouvert que sur `127.0.0.1`, derrière le Nginx du serveur. Les autres applications reliées au réseau de la base peuvent la joindre : elles doivent être de confiance.
- Jetons des réseaux sociaux chiffrés en base et jamais renvoyés (RP-07).
- Une demande de recherche se suit sans compte : un code par SMS ouvre une session de 30 minutes, dont seule l'empreinte est en base.
- Une notification ne contient aucune donnée de patient (RG-14). L'e-mail à un média reprend un avis déjà public, mot pour mot ; la consigne de retrait ne donne que la référence.

## Décisions d'architecture

| Date | Décision |
| --- | --- |
| 2026-12-24 | Solution en 3 projets : `Models`, `Entities`, `Api` |
| 2026-12-24 | `IRepository` léger et `BaseRepository` pour les services ; projection SQL, jeton de version et journal automatique dans le contexte EF Core |
| 2026-12-24 | Sessions enregistrées en base et droits relus à chaque requête, plutôt que portés par le jeton |
| 2026-12-24 | Isolation par filtre global et contrôle à l'écriture |
| 2026-12-24 | Pas de rendu côté serveur |
| 2026-12-29 | Site et API sur deux sous-domaines et dans deux conteneurs. Le site connaît l'API par `environment.prod.ts` |
