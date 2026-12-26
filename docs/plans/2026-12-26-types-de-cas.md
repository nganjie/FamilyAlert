# Types de cas — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** régler les types de cas d'un établissement et composer le texte de leurs avis.
**Spec :** `docs/specs/2026-12-26-types-de-cas-design.md`
**Branche :** `feature/types-de-cas` (depuis `develop`)
**Statut :** implémenté.

## Écarts constatés à l'implémentation

1. **Tests écrits avec le code**, pas avant. Pour compenser, quatre protections ont été retirées une par une : chaque retrait fait échouer au moins un test.
2. **Un numéro de téléphone** est reconnu à partir de neuf chiffres : à huit, une date comme « 24-12-2026 » était refusée.
3. **Fichiers réunis** : `case-types.ts` porte les types et les libellés du frontend.
4. **Commits regroupés** : tâches 1 et 2 ensemble.
5. **Ordre du catalogue** rétabli après la lecture : la base range les énumérations par ordre alphabétique.

### Tâche 1 : Dictionnaire et composition du texte

**Fichiers — créer :** `Models/{CaseEnums,CaseDictionary,CaseTypeModels}.cs`, `Api/Services/{PersonValues,ReleaseComposer,ReleaseTokens}.cs`, `Tests/Services/ReleaseComposerTests.cs`.

- [x] Énumérations, dictionnaire (classe et familles), motifs de clôture par famille.
- [x] Tests de composition et de refus, vus échouer.
- [x] `ReleaseComposer.Compose(modèle, valeurs)` et `ReleaseComposer.Check(modèle, champs, champs minimaux)` : calculs purs.
- [x] Commit `feat(types-de-cas): compose le texte d'un avis à partir d'un modèle`.

### Tâche 2 : Données, catalogue et API

**Fichiers — créer :** `Entities/Data/CaseType.cs`, `Entities/Configurations/CaseTypeConfiguration.cs`, migration `AddCaseTypes`, `Api/Services/{DefaultCaseTypes,CaseTypeService}.cs`, `Interfaces/ICaseTypeService.cs`, `Controllers/AdminCaseTypesController.cs`, `Tests/Controllers/CaseTypeTests.cs`. **Modifier :** `EstablishmentReviewService`, `ApiResults`, `ServiceCollectionExtensions`, `ErrorCodes`.

- [x] Six types du catalogue, vérifiés par test pour chaque sexe et chaque fiche.
- [x] Tests HTTP vus échouer : permission, isolation, refus, conflit, acceptation, ajout du catalogue.
- [x] Service et contrôleur. Migration relue.
- [x] Commit `feat(types-de-cas): règle les types de cas d'un établissement`.

### Tâche 3 : Écrans

**Fichiers — créer :** `workspace/data-access/{case-types-api,case-type-labels}.ts`, `workspace/pages/settings/{case-types-settings,case-type-page}.*` et leurs tests. **Modifier :** routes, module, menu des réglages, accueil, `error-messages.ts`, `icons.ts`.

- [x] Liste par famille, ajout du catalogue manquant.
- [x] Page d'un type : champs, texte avec insertion au curseur, aperçu à jour après une courte pause, motifs.
- [x] Commit `feat(types-de-cas): ajoute les écrans de réglage`.

### Tâche 4 : Vérification finale

- [x] `GLOSSARY.md`, `DATABASE.md`, `decisions.md` et feuille de route à jour.
- [x] `scripts/verify.sh` sans erreur.
- [x] Parcours dans Chromium à 320, 360, 768 et 1440 px : établissement neuf, établissement ancien, modification, modèle incorrect, enregistrement.
- [x] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
