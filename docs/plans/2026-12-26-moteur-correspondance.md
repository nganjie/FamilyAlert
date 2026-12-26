# Moteur de correspondance — Plan d'implémentation

> Exécuter ce plan tâche par tâche et cocher les étapes au fur et à mesure.

**Objectif :** des demandes de recherche privées, comparées aux dossiers ouverts, examinées par l'établissement.
**Spec :** `docs/specs/2026-12-26-moteur-correspondance-design.md`
**Branche :** `feature/moteur-correspondance` depuis `develop`.
**Statut :** en cours.

### Tâche 1 : Score

- [ ] `MatchScorer` et comparaison des noms, sans base de données
- [ ] Tests de chaque critère

### Tâche 2 : Demande et suivi

- [ ] Entités, configurations, migration `AddSearchRequests`
- [ ] `ISmsSender`, codes, sessions, file des SMS
- [ ] Dépôt, confirmation, suivi ; tests

### Tâche 3 : Analyse et examen

- [ ] Analyse planifiée, passage sur les nouveaux dossiers, effacement
- [ ] Décisions, coordonnées, signalement, notifications ; tests
- [ ] Modération et réglages du superadmin ; tests

### Tâche 4 : Écrans

- [ ] Portail : dépôt et suivi
- [ ] Espace : pistes, accueil, menu
- [ ] Superadmin : recherches et réglages
- [ ] Tests d'écran

### Tâche 5 : Finitions

- [ ] Parcours dans un navigateur, du téléphone à l'ordinateur
- [ ] Protections retirées une par une : les tests le détectent
- [ ] Documentation : architecture, glossaire, décisions, feuille de route
- [ ] `scripts/verify.sh`, pull request, fusion
