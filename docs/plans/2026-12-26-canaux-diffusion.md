# Canaux de diffusion — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** imprimer un avis, l'envoyer aux médias, le partager sur WhatsApp, et savoir où le retirer.
**Spec :** `docs/specs/2026-12-26-canaux-diffusion-design.md`
**Branche :** `feature/canaux-diffusion` (depuis `develop`)
**Statut :** en cours.
**Bibliothèques :** PDFsharp 6.2.4 et QRCoder (licence MIT, sans composant natif). PDFsharp reste à cette version : dès la 6.5, il passe sous AGPL ou licence payante. Police Noto Sans (licence OFL), incorporée : elle contient les lettres des langues camerounaises, absentes de Figtree.

### Tâche 1 : Affiche

**Fichiers — créer :** `Api/Services/PosterRenderer.cs`, `Api/Resources/fonts/*`, `Tests/Services/PosterTests.cs`.

- [ ] PDF A4 avec QR code, texte long sur plusieurs pages.

### Tâche 2 : Diffusions et médias

**Fichiers — créer :** `Data/{MediaContact,Publication}.cs`, `Models/ChannelModels.cs`, `Api/Services/{ChannelService,MediaContactService,MediaEmails,PublicationSender}.cs`, `AdminMediaContactsController`, migration `AddChannels`, `Tests/Controllers/ChannelTests.cs`. **Modifier :** `PublicationService`, `CasesController`, `SmtpEmailSender`, `NotificationWorker`, `ArchitectureTests`.

- [ ] Contacts, envoi, confirmation, retrait, liste « À faire ».
- [ ] Tests des doublons, des échecs, de l'isolation et des textes envoyés.
- [ ] Commit `feat(canaux-diffusion): …`.

### Tâche 3 : Écrans

**Fichiers — créer :** `workspace/pages/cases/case-channels.*`, `workspace/pages/settings/media-settings.*`, `workspace/data-access/channels*.ts`.

- [ ] Carte « Diffusion », case à la publication, accueil, réglages.
- [ ] Commit `feat(canaux-diffusion): …`.

### Tâche 4 : Vérification finale

- [ ] Glossaire, architecture, décisions et feuille de route à jour.
- [ ] Protections retirées une par une : les tests le détectent.
- [ ] `scripts/verify.sh` sans erreur.
- [ ] Parcours dans Chromium à 320, 360, 768, 1024 et 1440 px ; QR code relu sur l'affiche.
- [ ] PR vers `develop`, puis fusion par squash, demandée par le propriétaire.
