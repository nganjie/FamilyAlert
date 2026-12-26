# Dossiers et communiqués — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** ouvrir un cas, voir l'avis se composer en direct et l'envoyer pour validation.
**Spec :** `docs/specs/2026-12-26-dossiers-communiques-design.md`
**Branche :** `feature/dossiers-communiques` (depuis `develop`)
**Statut :** en cours.

### Tâche 1 : Règles pures

**Fichiers — créer :** `Models/CaseModels.cs`, `Api/Services/{CaseReference,CaseReview,CameroonTime}.cs`, `Tests/Services/CaseRulesTests.cs`. **Modifier :** `ReleaseComposer`, `PersonValues`.

- [ ] Référence, problèmes d'une fiche, empreinte.
- [ ] Composition d'un brouillon : « … » à la place d'une information obligatoire absente.

### Tâche 2 : Données et API

**Fichiers — créer :** `Entities/Data/{Case,CaseCounter,ReleaseVersion}.cs`, leur configuration, `Extensions/CaseExtensions.cs`, migration `AddCases`, `CaseService`, `CasesController`, `Tests/Controllers/CaseTests.cs`.

- [ ] Création avec référence, brouillon, envoi, reprise, lecture, recherche.
- [ ] Tests HTTP de tous les cas limites de la spec. Migration relue.
- [ ] Commit `feat(dossiers-communiques): ouvre un dossier et fige ses versions`.

### Tâche 3 : Écrans

**Fichiers — créer :** `workspace/data-access/{cases,cases-api}.ts`, `workspace/pages/cases/*`. **Modifier :** routes, module, menu, accueil, messages, icônes.

- [ ] Liste, choix du type, fiche avec enregistrement automatique et aperçu, page du dossier.
- [ ] Commit `feat(dossiers-communiques): ajoute les écrans des dossiers`.

### Tâche 4 : Vérification finale

- [ ] Glossaire, base de données, décisions et feuille de route à jour.
- [ ] Protections retirées une par une : les tests le détectent.
- [ ] `scripts/verify.sh` sans erreur.
- [ ] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px, avec coupure du réseau et conflit.
- [ ] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
