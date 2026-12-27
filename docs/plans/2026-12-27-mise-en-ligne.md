# Mise en ligne — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** installer, mettre à jour, sauvegarder et restaurer FamilyAlert sur un serveur.
**Spec :** `docs/specs/2026-12-27-mise-en-ligne-design.md`
**Branche :** `feature/mise-en-ligne` (depuis `develop`)

## Écarts par rapport à la spec

1. HTTPS essayé avec un certificat local, sur un faux domaine : l'obtention réelle par Certbot ne peut être essayée que sur le serveur.
2. `index.html` charge une feuille de styles au lieu de styles intégrés : le script qu'Angular ajoutait pour cela était refusé par la politique de contenu.

---

### Tâche 1 : API

**Fichiers :** `Program.cs`, `Extensions/DatabaseMigration.cs`, `Extensions/SmsOptions.cs`, `Services/TwilioSmsSender.cs`, `Controllers/SitemapController.cs`, `PublicReleaseService.cs`, tests.

- [x] Migration au démarrage
- [x] Plan du site
- [x] Envoi Twilio et contrôle de la configuration
- [x] Commit

### Tâche 2 : site et conteneurs

**Fichiers :** `angular.json`, `scripts/verify.sh`, `.dockerignore`, `deploy/*`.

- [x] `index.html` sans script intégré
- [x] Images, composition, Nginx
- [x] Essai sur de vrais conteneurs : installation, parcours dans un navigateur, limite par adresse
- [x] Commit

### Tâche 3 : sauvegardes

- [x] `backup.sh`, `test-restore.sh`, `restore.sh`
- [x] Essais : sauvegarde, essai, restauration, fichier abîmé, mauvaise clé
- [x] Commit

### Tâche 4 : documentation et vérification finale

- [x] `docs/DEPLOIEMENT.md`, `README.md`, décisions, architecture, feuille de route
- [x] `scripts/verify.sh` sans erreur
- [x] Spec passée à `Implémentée`, PR vers `develop`
