# Conventions base de données (PostgreSQL / EF Core)

## Nommage

- Tables et colonnes en **snake_case**, tables au pluriel, appliqué par `EFCore.NamingConventions`. Le code C# reste en PascalCase.
- Clés étrangères : `<entité>_id`. Index partiels ou fonctionnels nommés `ix_<table>_<colonnes>`.

## Colonnes communes

| Colonne | Type | Règle |
| --- | --- | --- |
| `id` | `uuid` | Clé primaire, `Guid.CreateVersion7()` côté application |
| `establishment_id` | `uuid` | Sur toute donnée d'établissement ; immuable ; en tête des index de recherche |
| `created_at` / `updated_at` | `timestamptz` | Renseignées par le contexte, en UTC |
| `created_by` / `updated_by` | `uuid` null | Utilisateur à l'origine de l'écriture, vide pour le système ou le public |
| `deleted_at` | `timestamptz` null | Suppression logique, seulement là où une spec la prévoit |
| `xmin` | colonne système | Jeton de version, sur les entités modifiables par plusieurs personnes |

Un utilisateur est désactivé, jamais supprimé.

## Types

- Énumérations stockées en **texte**, jamais en entier.
- Contenu figé d'une version de communiqué : `jsonb`, avec son empreinte.
- Longueur maximale imposée quand elle a un sens métier (dictionnaire de DA-03 §3).

## Règles métier portées par la base

Un contrôle dans le service donne un message clair ; la contrainte en base protège des actions simultanées. Il faut les deux.

| Règle | Contrainte |
| --- | --- |
| Référence de dossier unique, jamais réutilisée (RG-01) | Index unique ; numéro pris dans un compteur par établissement et par année |
| Une fiche modifiée pendant son envoi ne part pas | Jeton de version sur `cases`, dont `version_count` change à chaque envoi |
| Un seul numéro par version d'un avis | Index unique sur le dossier et le numéro |
| La première décision fait foi (RG-17) | Décision portée par la ligne de la version, départagée par son jeton `xmin` |
| Un établissement garde un administrateur | Jeton de version sur `Establishment.RightsRevision`, incrémenté à chaque changement de droits |
| La première publication fait foi (RG-17) | Jeton de version sur la version du communiqué |

## Filtres globaux

Deux filtres nommés dans le contexte : l'établissement et la suppression logique. Ignorer l'un n'ignore jamais l'autre. Voir [ARCHITECTURE.md](ARCHITECTURE.md#isolation-par-établissement).

## Journal des actions

- Table `audit_log`, écrite par le contexte dans le même enregistrement que l'action.
- Une nouvelle entité journalisée est rangée dans `JournalExtensions`, ou déclarée technique : un test le vérifie.
- **Non modifiable** : un déclencheur PostgreSQL refuse `UPDATE`, `DELETE` et `TRUNCATE`.
- Il contient l'auteur, la date, l'action, l'entité et la **liste des champs modifiés, sans leurs valeurs**. Sinon, les données d'un patient survivraient dans le journal après leur suppression (RG-12).
- Un champ sans donnée personnelle peut faire écrire ses valeurs, avec `HasAuditedValue()` dans la configuration de l'entité. Un oubli masque une valeur au lieu de la divulguer.
- Seules les entités qui héritent de `AuditableEntity` sont journalisées. `HasNoAudit()` exclut un champ technique (compteur d'essais, date de connexion) ; un changement qui ne touche que lui n'écrit rien. Appliqué à l'entité entière, il exclut une table technique, comme la file `notifications`.
- `IBelongsToEstablishment` rattache au bon établissement les lignes d'une entité de plateforme (`Establishment`, `Account`).
- Les lectures sensibles (révélation de coordonnées) et les connexions sont journalisées explicitement par le service.

## Migrations

- Une migration par branche de fonctionnalité quand c'est possible, nommée par ce qu'elle fait : `AddCases`.
- Ne jamais modifier une migration déjà appliquée ailleurs. Relire chaque migration générée.
- Avant chaque PR : `dotnet ef migrations has-pending-model-changes` répond « No changes ».
- Données de référence par un seed idempotent, pas par `HasData`.

## Environnements

- PostgreSQL 16 partout. En production, conteneur extérieur au dépôt, avec une base et un utilisateur réservés à FamilyAlert ; l'API y applique les migrations à son démarrage (`Database:MigrateOnStartup`).
- Avant une migration qui supprime ou transforme des données : sauvegarde ([`DEPLOIEMENT.md`](DEPLOIEMENT.md)).
- Connexion par `ConnectionStrings__Default`, jamais par un fichier versionné.
- Reprise automatique après une coupure passagère de la base (`EnableRetryOnFailure`).
