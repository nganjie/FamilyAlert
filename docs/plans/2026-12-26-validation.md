# Validation — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** approuver un avis ou demander une correction depuis un téléphone, en étant prévenu.
**Spec :** `docs/specs/2026-12-26-validation-design.md`
**Branche :** `feature/validation` (depuis `develop`)
**Statut :** terminé.

**Écarts :**
- Le bouton s'appelle « À corriger… » : « Demander une correction » ne tient pas à côté d'« Approuver » sur un téléphone de 320 px.
- Le commentaire d'un retour n'est montré qu'à qui peut modifier un dossier ou valider un avis, comme les notes internes.

### Tâche 1 : Décision

**Fichiers — créer :** `Api/Services/ReleaseReviewService.cs`, `Tests/Controllers/ReviewTests.cs`, migration `AddReleaseReview`. **Modifier :** `ReleaseVersion`, `Establishment`, `CaseModels`, `CaseService`, `CasesController`, profil de l'établissement.

- [x] Approbation, retour, auto-validation, verrou et reprise d'un avis approuvé.
- [x] « À faire ».
- [x] Tests HTTP des cas limites de la spec.

### Tâche 2 : Notifications

**Fichiers — créer :** `Entities/Data/Notification.cs`, sa configuration, `Api/Services/{NotificationService,NotificationSender}.cs`, `Api/Extensions/NotificationWorker.cs`, `Tests/Controllers/NotificationTests.cs`. **Modifier :** `EmailTemplates`, `ArchitectureTests`.

- [x] File remplie avec l'action, envoi, nouvel essai, relance.
- [x] Tests des destinataires, du contenu et des pannes.
- [x] Commit `feat(validation): décide d'un avis et prévient les personnes concernées`.

### Tâche 3 : Écrans

**Fichiers — créer :** `workspace/pages/cases/review-page.*`, `workspace/data-access/to-do-service.ts`. **Modifier :** dossier, fiche, liste, accueil, menu, réglages de l'établissement.

- [x] Écran de décision, « À faire », compteur, motif du retour, réglage.
- [x] Commit `feat(validation): ajoute l'écran de décision et la liste à faire`.

### Tâche 4 : Vérification finale

- [x] Glossaire, architecture, base de données, décisions et feuille de route à jour.
- [x] Protections retirées une par une : les tests le détectent.
- [x] `scripts/verify.sh` sans erreur.
- [x] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px.
- [x] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
