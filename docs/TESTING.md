# Stratégie de tests

| Niveau | Dossier | Ce qui y va |
| --- | --- | --- |
| Unitaire | `FamilyAlert.Tests/Services/` | Calculs purs : statut d'un dossier, composition d'un communiqué, score |
| Service + base | `FamilyAlert.Tests/Services/` | Services qui lisent ou écrivent, sur un vrai PostgreSQL |
| Intégration HTTP | `FamilyAlert.Tests/Controllers/` | Endpoints de bout en bout : codes HTTP, format JSON, permissions |
| Frontend | `FamilyAlert.Web` | Services `data-access`, logique des composants non triviale |

Outils : xUnit v3, Shouldly, `WebApplicationFactory`, Vitest.

## Base de test

- **Jamais EF InMemory** : il ignore contraintes, transactions et types PostgreSQL.
- `ConnectionStrings__Tests` désigne un compte qui peut créer des bases, jamais celui de développement ou de production.
- Une base temporaire `familyalert_test_<identifiant>` est créée, migrée, puis supprimée. Chaque test utilise ses propres établissements : rien n'est partagé ni vidé entre deux tests, et l'isolation est exercée en permanence.

## Tests obligatoires

Toute fonctionnalité qui ajoute une donnée d'établissement teste :

- **l'isolation** : un utilisateur de l'établissement A ne peut ni lire, ni modifier, ni deviner une donnée de B ;
- **la permission** : l'action est refusée sans elle ;
- **les actions simultanées**, quand la première doit faire foi : une réussit, l'autre reçoit 409.

Toute réponse de l'espace public est comparée à une **liste blanche** de champs : un champ interne ajouté par erreur fait échouer le test.

## Méthode

- Test d'abord pour les règles métier et l'API. Un bug corrigé arrive avec le test qui l'aurait détecté.
- Dates injectées (`FakeTimeProvider`). Données fictives seulement.
- Nommage : `Méthode_Situation_RésultatAttendu`, en anglais.
- Une affiche dont le dessin change est relue à la main : texte extrait avec `pdftotext`, image regardée, QR code scanné.

## Vérification avant fusion

Le projet n'a pas d'intégration continue. `scripts/verify.sh` lance tous les contrôles en local : compilation, tests, migrations en attente, format et build du frontend. Une PR n'est fusionnée que s'il se termine sans erreur sur son dernier commit.
