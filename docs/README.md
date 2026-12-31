# Documentation — FamilyAlert

Ce dossier est la référence du projet. Tout ce qui guide le code est écrit ici avant d'être codé.

## Organisation

```
docs/
├── README.md            ce fichier : méthode de travail et feuille de route
├── ARCHITECTURE.md      structure de la solution, dépendances, accès aux données, isolation
├── BACKEND.md           conventions C# / ASP.NET Core / API REST
├── DATABASE.md          conventions PostgreSQL / EF Core / migrations
├── FRONTEND.md          conventions Angular et style de l'interface
├── TESTING.md           stratégie et conventions de tests
├── GIT_WORKFLOW.md      branches, commits, pull requests, versions
├── DEPLOIEMENT.md       installer, mettre à jour, sauvegarder et restaurer
├── GLOSSARY.md          vocabulaire métier français ↔ noms dans le code
├── formation/           guides Word pour les utilisateurs, un par rôle
├── produit/             documents d'analyse et décisions (le « quoi »)
├── specs/               une spec (design) par fonctionnalité
└── plans/               un plan d'implémentation par fonctionnalité
```

Les fichiers à la racine de `docs/` valent pour toutes les fonctionnalités. Une règle propre à une seule fonctionnalité va dans sa spec.

## Cycle d'une fonctionnalité

1. **Spec** (`docs/specs/AAAA-MM-JJ-<slug>-design.md`) : objectif, décisions, périmètre, cas limites, tests attendus, non-objectifs. Statut `Brouillon` tant qu'elle n'est pas validée.
2. **Validation de la spec** par le propriétaire : statut `Validée`. Aucun code avant cette étape.
3. **Plan** (`docs/plans/AAAA-MM-JJ-<slug>.md`) : tâches ordonnées, fichiers touchés, étapes à cocher, vérification.
4. **Branche** `feature/<slug>` créée depuis `develop`.
5. **Implémentation** tâche par tâche, en cochant les étapes.
6. **Pull request** vers `develop` : `scripts/verify.sh` sans erreur, plan coché, spec passée à `Implémentée`, conventions mises à jour si besoin.

Le même `<slug>` relie la spec, le plan et la branche. Modèles à copier : [`specs/_TEMPLATE.md`](specs/_TEMPLATE.md) et [`plans/_TEMPLATE.md`](plans/_TEMPLATE.md).

| Statut d'une spec | Sens |
| --- | --- |
| Brouillon | En discussion, peut encore changer |
| Validée | Décisions verrouillées, le plan peut être écrit |
| En cours | Branche ouverte, implémentation commencée |
| Implémentée | Fusionnée dans `develop` |
| Abandonnée | Gardée pour l'historique, avec la raison |

## Feuille de route

Dans l'ordre de réalisation. Chaque ligne aura sa spec et son plan.

| # | Fonctionnalité (slug) | Résultat utilisable | Spec | Plan |
| --- | --- | --- | --- | --- |
| 0 | `fondations` | Le projet compile et tourne en local, avec l'accès aux données, les tests et un script de vérification | [spec](specs/2026-12-24-fondations-design.md) (implémentée) | [plan](plans/2026-12-24-fondations.md) |
| 1 | `comptes-etablissements` | Connexion, rôles et permissions, isolation, validation des établissements par le superadmin | [spec](specs/2026-12-24-comptes-etablissements-design.md) (implémentée) | [plan](plans/2026-12-24-comptes-etablissements.md) |
| 2 | `design-system` | Base visuelle commune, sur téléphone et ordinateur | [spec](specs/2026-12-26-design-system-design.md) (implémentée) | [plan](plans/2026-12-26-design-system.md) |
| 3 | `types-de-cas` | Dictionnaire de champs, catalogue par défaut, modèles de communiqué | [spec](specs/2026-12-26-types-de-cas-design.md) (implémentée) | [plan](plans/2026-12-26-types-de-cas.md) |
| 4 | `dossiers-communiques` | Fiche d'un cas, aperçu en direct, brouillon automatique, versions | [spec](specs/2026-12-26-dossiers-communiques-design.md) (implémentée) | [plan](plans/2026-12-26-dossiers-communiques.md) |
| 5 | `validation` | Approbation ou retour depuis un téléphone, notifications dans l'application et par e-mail | [spec](specs/2026-12-26-validation-design.md) (implémentée) | [plan](plans/2026-12-26-validation.md) |
| 6 | `espace-public` | Publication de la page d'un avis, portail et recherche | [spec](specs/2026-12-26-espace-public-design.md) (implémentée) | [plan](plans/2026-12-26-espace-public.md) |
| 7 | `retours-cloture` | Formulaire « J'ai une information », appels, suspension, clôture | [spec](specs/2026-12-26-retours-cloture-design.md) (implémentée) | [plan](plans/2026-12-26-retours-cloture.md) |
| 8 | `canaux-diffusion` | PDF avec QR code, e-mail aux médias, partage WhatsApp assisté | [spec](specs/2026-12-26-canaux-diffusion-design.md) (implémentée) | [plan](plans/2026-12-26-canaux-diffusion.md) |
| 9 | `facebook` | Publication directe sur la page de l'établissement, sous réserve de l'examen Meta | — | — |
| 10 | `pilotage` | Tableau de bord, indicateurs, consultation du journal | [spec](specs/2026-12-26-pilotage-design.md) (implémentée) | [plan](plans/2026-12-26-pilotage.md) |
| 11 | `mise-en-ligne` | Déploiement, HTTPS, sauvegardes, test de restauration | [spec](specs/2026-12-27-mise-en-ligne-design.md) (implémentée) | [plan](plans/2026-12-27-mise-en-ligne.md) |
| 12 | `moteur-correspondance` | Demandes de recherche, code SMS, analyse, relances, modération | [spec](specs/2026-12-26-moteur-correspondance-design.md) (implémentée) | [plan](plans/2026-12-26-moteur-correspondance.md) |
| 14 | `creation-etablissement` | Le superadmin ajoute un établissement depuis son espace | [spec](specs/2026-12-29-creation-etablissement-design.md) (implémentée) | [plan](plans/2026-12-29-creation-etablissement.md) |
| 13 | `conservation` | Effacement des dossiers clôturés et des coordonnées à l'échéance (RG-12), une fois la durée fixée | — | — |

Le parcours principal est complet à l'étape 7.

### Démarches à lancer tôt

Elles ne dépendent pas du code et leurs délais sont incertains :

- examen de l'application et vérification de l'entreprise par Meta (étape 9) ;
- avis juridique, dont le lieu d'hébergement (voir [`produit/decisions.md`](produit/decisions.md)) ;
- compte Twilio et enregistrement du nom d'expéditeur pour le Cameroun (demandes de recherche) ;
- entretiens de terrain avec l'établissement pilote (questions Q1 à Q10 de [DA-01](produit/da-01-processus.md)).
