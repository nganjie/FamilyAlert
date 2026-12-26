# Retours et clôture — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** recevoir et suivre les informations du public, puis suspendre ou clôturer un dossier.
**Spec :** `docs/specs/2026-12-26-retours-cloture-design.md`
**Branche :** `feature/retours-cloture` (depuis `develop`)
**Statut :** en cours.

### Tâche 1 : Suspension et clôture

**Fichiers — créer :** `Data/CaseEvent.cs`, `Api/Services/CaseStageService.cs`, `Tests/Controllers/CaseStageTests.cs`. **Modifier :** `Case`, `CaseExtensions`, `ReleaseExtensions`, `CaseService`, `PublicationService`, `ReleaseReviewService`, `CasesController`.

- [ ] Clôturer, rouvrir, suspendre, reprendre ; actions refusées sur un dossier inactif.
- [ ] Tests HTTP des cas limites et de la visibilité publique.

### Tâche 2 : Retours

**Fichiers — créer :** `Data/Feedback.cs`, `Models/FeedbackModels.cs`, `Extensions/FeedbackExtensions.cs`, `Api/Services/{FeedbackService,PublicFeedbackService}.cs`, `FeedbacksController`, migration `AddFeedback`, `Tests/Controllers/FeedbackTests.cs`. **Modifier :** `Notification` et ses services, `RateLimitingExtensions`, `ArchitectureTests`, `AccessTests`.

- [ ] Formulaire public, appels, traitement, coordonnées journalisées, notification.
- [ ] Tests de confidentialité, d'isolation et de doublon.
- [ ] Commit `feat(retours-cloture): enregistre les retours et clôture un dossier`.

### Tâche 3 : Écrans

**Fichiers — créer :** `public/pages/feedback/*`, `workspace/pages/feedback/*`, `workspace/pages/cases/{case-stage,case-feedbacks}.*`, `workspace/data-access/feedbacks*.ts`.

- [ ] Formulaire public et sa confirmation.
- [ ] Appels, nouvel appel, traitement, suspension, clôture, historique.
- [ ] Commit `feat(retours-cloture): ajoute les écrans des appels et de la clôture`.

### Tâche 4 : Vérification finale

- [ ] Glossaire, architecture, décisions et feuille de route à jour.
- [ ] Protections retirées une par une : les tests le détectent.
- [ ] `scripts/verify.sh` sans erreur.
- [ ] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px.
- [ ] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
