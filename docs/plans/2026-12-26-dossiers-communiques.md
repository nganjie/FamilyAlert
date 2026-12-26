# Dossiers et communiqués — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** ouvrir un cas, voir l'avis se composer en direct et l'envoyer pour validation.
**Spec :** `docs/specs/2026-12-26-dossiers-communiques-design.md`
**Branche :** `feature/dossiers-communiques` (depuis `develop`)
**Statut :** implémenté.

## Écarts constatés à l'implémentation

1. **Tests écrits avec le code**, pas avant. Pour compenser, quatre protections de l'API et deux de l'écran ont été retirées : les tests ont détecté chaque retrait.
2. **État « Reprise »** (`Recalled`) distinct de « Retirée », réservé à un avis qui a été publié.
3. **Réponse perdue** : l'écran choisit l'identifiant du dossier et renvoie la même demande après une panne. Sans cela, une connexion faible ouvrait deux dossiers ou signalait un faux conflit.
4. **Énumérations dans l'adresse** : l'API refusait `pending_approval`. Corrigé pour toutes les routes (`EnumQueryBinder`).

### Tâche 1 : Règles pures

**Fichiers — créer :** `Models/CaseModels.cs`, `Api/Services/{CaseReference,CaseReview,CameroonTime}.cs`, `Tests/Services/CaseRulesTests.cs`. **Modifier :** `ReleaseComposer`, `PersonValues`.

- [x] Référence, problèmes d'une fiche, empreinte.
- [x] Composition d'un brouillon : « … » à la place d'une information obligatoire absente.

### Tâche 2 : Données et API

**Fichiers — créer :** `Entities/Data/{Case,CaseCounter,ReleaseVersion}.cs`, leur configuration, `Extensions/CaseExtensions.cs`, migration `AddCases`, `CaseService`, `CasesController`, `Tests/Controllers/CaseTests.cs`.

- [x] Création avec référence, brouillon, envoi, reprise, lecture, recherche.
- [x] Tests HTTP de tous les cas limites de la spec. Migration relue.
- [x] Commit `feat(dossiers-communiques): ouvre un dossier et fige ses versions`.

### Tâche 3 : Écrans

**Fichiers — créer :** `workspace/data-access/{cases,cases-api}.ts`, `workspace/pages/cases/*`. **Modifier :** routes, module, menu, accueil, messages, icônes.

- [x] Liste, choix du type, fiche avec enregistrement automatique et aperçu, page du dossier.
- [x] Commit `feat(dossiers-communiques): ajoute les écrans des dossiers`.

### Tâche 4 : Vérification finale

- [x] Glossaire, base de données, décisions et feuille de route à jour.
- [x] Protections retirées une par une : les tests le détectent.
- [x] `scripts/verify.sh` sans erreur.
- [x] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px, avec coupure du réseau et conflit.
- [x] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
