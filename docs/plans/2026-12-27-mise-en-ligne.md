# Mise en ligne — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** installer, mettre à jour, sauvegarder et restaurer FamilyAlert sur un serveur.
**Spec :** `docs/specs/2026-12-27-mise-en-ligne-design.md`
**Branche :** `feature/mise-en-ligne` (depuis `develop`)

## Écarts par rapport à la spec

1. *Aucun.*

---

### Tâche 1 : API

**Fichiers :** `Program.cs`, `Extensions/DatabaseMigration.cs`, `Extensions/SmsOptions.cs`, `Services/TwilioSmsSender.cs`, `Controllers/SitemapController.cs`, `PublicReleaseService.cs`, tests.

- [ ] Migration au démarrage
- [ ] Plan du site
- [ ] Envoi Twilio et contrôle de la configuration
- [ ] Commit

### Tâche 2 : site et conteneurs

**Fichiers :** `angular.json`, `scripts/verify.sh`, `.dockerignore`, `deploy/*`.

- [ ] `index.html` sans script intégré
- [ ] Images, composition, Nginx
- [ ] Essai sur de vrais conteneurs : installation, parcours dans un navigateur, limite par adresse
- [ ] Commit

### Tâche 3 : sauvegardes

- [ ] `backup.sh`, `test-restore.sh`, `restore.sh`
- [ ] Essais : sauvegarde, essai, restauration, fichier abîmé, mauvaise clé
- [ ] Commit

### Tâche 4 : documentation et vérification finale

- [ ] `docs/DEPLOIEMENT.md`, `README.md`, décisions, architecture, feuille de route
- [ ] `scripts/verify.sh` sans erreur
- [ ] Spec passée à `Implémentée`, PR vers `develop`
