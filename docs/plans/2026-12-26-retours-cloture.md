# Retours et clôture — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** recevoir et suivre les informations du public, puis suspendre ou clôturer un dossier.
**Spec :** `docs/specs/2026-12-26-retours-cloture-design.md`
**Branche :** `feature/retours-cloture` (depuis `develop`)
**Statut :** terminé.

**Écart avec le plan :** les tâches 1 et 2 tiennent dans une seule migration, `AddFeedback`, et un seul commit : le nombre d'appels à traiter dépend de l'état du dossier.

### Tâche 1 : Suspension et clôture

**Fichiers — créer :** `Data/CaseEvent.cs`, `Api/Services/CaseStageService.cs`, `Tests/Controllers/CaseStageTests.cs`. **Modifier :** `Case`, `CaseExtensions`, `ReleaseExtensions`, `CaseService`, `PublicationService`, `ReleaseReviewService`, `CasesController`.

- [x] Clôturer, rouvrir, suspendre, reprendre ; actions refusées sur un dossier inactif.
- [x] Tests HTTP des cas limites et de la visibilité publique.

### Tâche 2 : Retours

**Fichiers — créer :** `Data/Feedback.cs`, `Models/FeedbackModels.cs`, `Extensions/FeedbackExtensions.cs`, `Api/Services/{FeedbackService,PublicFeedbackService}.cs`, `FeedbacksController`, migration `AddFeedback`, `Tests/Controllers/FeedbackTests.cs`. **Modifier :** `Notification` et ses services, `RateLimitingExtensions`, `ArchitectureTests`, `AccessTests`.

- [x] Formulaire public, appels, traitement, coordonnées journalisées, notification.
- [x] Tests de confidentialité, d'isolation et de doublon.
- [x] Commit `feat(retours-cloture): enregistre les retours et clôture un dossier`.

### Tâche 3 : Écrans

**Fichiers — créer :** `public/pages/feedback/*`, `workspace/pages/feedback/*`, `workspace/pages/cases/{case-stage,case-feedbacks}.*`, `workspace/data-access/feedbacks*.ts`.

- [x] Formulaire public et sa confirmation.
- [x] Appels, nouvel appel, traitement, suspension, clôture, historique.
- [x] Commit `feat(retours-cloture): ajoute les écrans des appels et de la clôture`.

### Tâche 4 : Vérification finale

- [x] Glossaire, architecture, décisions et feuille de route à jour.
- [x] Protections retirées une par une : les tests le détectent.
- [x] `scripts/verify.sh` sans erreur.
- [x] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px.
- [x] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
