# Ajout d'un établissement par le superadmin — Plan d'implémentation

**Objectif :** ajouter un établissement actif depuis l'espace superadmin.
**Spec :** `docs/specs/2026-12-29-creation-etablissement-design.md`
**Branche :** `feature/creation-etablissement` (depuis `develop`)

## Écarts par rapport à la spec

*Aucun.*

### Tâche 1 : API

- [x] `EstablishmentReviewService` : activation commune à `ApproveAsync` et `CreateAsync`
- [x] `POST /api/super-admin/establishments`
- [x] Tests : création complète, e-mail déjà utilisé, accès réservé au superadmin

### Tâche 2 : écran

- [x] Champs communs dans `EstablishmentFields`, repris par l'inscription publique
- [x] Page `nouveau`, bouton dans la liste
- [x] Tests : formulaire incomplet, lien affiché, refus du serveur

### Tâche 3 : vérification finale

- [x] `scripts/verify.sh`
- [x] Parcours sur téléphone et ordinateur : ajout, activation, inscription publique inchangée
