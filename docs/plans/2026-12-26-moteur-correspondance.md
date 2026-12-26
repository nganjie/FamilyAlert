# Moteur de correspondance — Plan d'implémentation

> Exécuter ce plan tâche par tâche et cocher les étapes au fur et à mesure.

**Objectif :** des demandes de recherche privées, comparées aux dossiers ouverts, examinées par l'établissement.
**Spec :** `docs/specs/2026-12-26-moteur-correspondance-design.md`
**Branche :** `feature/moteur-correspondance` depuis `develop`.
**Statut :** terminé.

**Écarts avec le plan :**

- Un nom d'un seul mot compte 15 points au plus : un prénom courant suffisait presque à dépasser le seuil.
- La session de suivi reste dans l'onglet jusqu'à sa fin : recharger la page ne coûte pas un SMS.

### Tâche 1 : Score

- [x] `MatchScorer` et comparaison des noms, sans base de données
- [x] Tests de chaque critère

### Tâche 2 : Demande et suivi

- [x] Entités, configurations, migration `AddSearchRequests`
- [x] `ISmsSender`, codes, sessions, file des SMS
- [x] Dépôt, confirmation, suivi ; tests

### Tâche 3 : Analyse et examen

- [x] Analyse planifiée, passage sur les nouveaux dossiers, effacement
- [x] Décisions, coordonnées, signalement, notifications ; tests
- [x] Modération et réglages du superadmin ; tests

### Tâche 4 : Écrans

- [x] Portail : dépôt et suivi
- [x] Espace : pistes, accueil, menu
- [x] Superadmin : recherches et réglages
- [x] Tests d'écran

### Tâche 5 : Finitions

- [x] Parcours dans un navigateur, du téléphone à l'ordinateur
- [x] Protections retirées une par une : les tests le détectent
- [x] Documentation : architecture, glossaire, décisions, feuille de route
- [x] `scripts/verify.sh`, pull request, fusion
