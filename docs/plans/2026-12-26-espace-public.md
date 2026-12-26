# Espace public — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** publier un avis approuvé et permettre aux familles de le trouver.
**Spec :** `docs/specs/2026-12-26-espace-public-design.md`
**Branche :** `feature/espace-public` (depuis `develop`)
**Statut :** en cours.

### Tâche 1 : Publication et retrait

**Fichiers — créer :** `Api/Services/PublicationService.cs`, migration `AddPublication`, `Tests/Controllers/PublicationTests.cs`. **Modifier :** `ReleaseVersion`, `Case`, `CaseExtensions`, `CaseService`, `CasesController`, `CaseModels`.

- [ ] Publier, remplacer, retirer, corriger un avis en ligne, « À publier ».
- [ ] Tests HTTP des cas limites de la spec.

### Tâche 2 : Lecture publique

**Fichiers — créer :** `Models/PublicModels.cs`, `Entities/Extensions/ReleaseExtensions.cs`, `Api/Services/PublicReleaseService.cs`, `PublicReleasesController`, `Tests/Controllers/PublicReleaseTests.cs`. **Modifier :** `ArchitectureTests`, `AccessTests`.

- [ ] Portail, page d'un avis, établissements, limite de débit.
- [ ] Tests de confidentialité, de recherche et de suspension.
- [ ] Commit `feat(espace-public): publie un avis et l'ouvre au public`.

### Tâche 3 : Écrans de l'établissement

- [ ] Publier, retirer, corriger, historique, « À publier », filtre « En ligne ».
- [ ] Commit `feat(espace-public): publie et retire un avis depuis le dossier`.

### Tâche 4 : Portail et page d'un avis

**Fichiers — créer :** `public/data-access/releases-api.ts`, `public/pages/{portal,release}/*`, `public/robots.txt`. **Supprimer :** la page provisoire et son service.

- [ ] Recherche, filtres dans l'adresse, cartes, pages.
- [ ] Avis en ligne, avis fermé, appel, itinéraire, partage, balises.
- [ ] Commit `feat(espace-public): ajoute le portail et la page d'un avis`.

### Tâche 5 : Vérification finale

- [ ] Glossaire, architecture, décisions et feuille de route à jour.
- [ ] Protections retirées une par une : les tests le détectent.
- [ ] `scripts/verify.sh` sans erreur.
- [ ] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px.
- [ ] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
