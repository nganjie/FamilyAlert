# Branches, commits et versions

## Branches

| Branche | Rôle | Qui y écrit |
| --- | --- | --- |
| `master` | Version en production. Chaque fusion est étiquetée `vX.Y.Z`. | Fusion depuis `develop` par PR, par le propriétaire |
| `develop` | Branche d'intégration, base de travail. | Fusion des branches de fonctionnalité par PR |
| `feature/<slug>` | Une fonctionnalité, avec sa spec et son plan. | Développement |
| `fix/<slug>` | Correction d'un bug hors fonctionnalité en cours. | Développement |
| `chore/<slug>` | Outillage, dépendances, documentation seule. | Développement |

- Aucune branche nommée d'après un outil ou une personne : le nom dit **ce que fait** la branche.
- `<slug>` en kebab-case, identique à celui de la spec et du plan.
- Une branche part de `develop` à jour et y revient par une pull request.
- On ne pousse jamais directement sur `master`, sauf le commit initial du dépôt. Sur `develop`, seulement pour la documentation de pilotage (specs, plans, conventions) sans code.
- `push --force` interdit sur `master` et `develop`.

## Commits

Format [Conventional Commits](https://www.conventionalcommits.org/fr/), message en **français** :

```
<type>(<portée>): <résumé à l'impératif, sans point final>

<corps facultatif : le pourquoi, pas le comment>
```

Types : `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `ci`. Portées courantes : `api`, `web`, `db`, `docs`, `deploy`, ou le slug de la fonctionnalité.

- Un commit = une étape cohérente qui compile et dont les tests passent.
- **Auteur** : le propriétaire du projet. Aucun outil n'est auteur ni co-auteur ; pas de ligne `Co-Authored-By` ni de mention « généré par ».

## Pull requests

- Titre au format d'un commit.
- Description : lien vers la spec et le plan, résumé, écarts par rapport au plan, comment vérifier.
- Conditions de fusion : `scripts/verify.sh` sans erreur sur le dernier commit, résultat noté dans la description, plan coché, spec à jour.
- Fusion dans `develop` par **squash** : une fonctionnalité = un commit. Vérifier que le message proposé par GitHub ne contient pas de ligne `Co-authored-by`.

## Versions

- Version `MAJEUR.MINEUR.CORRECTIF`, la même dans le `package.json` du frontend et le `Directory.Build.props` du backend.
- Incrémentée une fois par PR vers `master`.
