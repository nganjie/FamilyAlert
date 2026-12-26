# Design — Validation

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/validation`
Plan : `docs/plans/2026-12-26-validation.md`

## Objectif

Une personne habilitée reçoit un e-mail, ouvre l'avis sur son téléphone, le lit tel que le public le verra, puis l'approuve ou demande une correction. Cible : moins d'une minute. Voir DA-02 §4.2, UC-03 et §8, DA-00 §5.3, DA-03 §4.

## État actuel

Un avis peut être envoyé et repris. Personne ne peut décider : il reste « En attente ».

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| V1 | Combien de niveaux ? (O-03) | Un seul. Deux niveaux ne figurent pas dans les cycles de vie de DA-03 et doubleraient l'attente d'une famille |
| V2 | Où ranger la décision ? | Sur la version décidée (`release_versions`) : une version a une seule décision, qui ne change plus. Pas de table `decisions` |
| V3 | Valider son propre avis (RP-D4, RP-D5) | Refusé par défaut. Un administrateur peut l'autoriser dans Réglages → Établissement ; la décision porte alors la mention « validé par son auteur » |
| V4 | Personne ne peut valider | L'écran le dit dès la fiche et sur le dossier, avec la solution. L'envoi reste possible |
| V5 | Motif d'un retour | Obligatoire, dans une liste : information manquante, formulation, donnée à retirer, autre. Commentaire facultatif, obligatoire pour « autre » |
| V6 | Modifier un avis approuvé | La fiche est verrouillée. « Reprendre l'avis » annule l'approbation, après confirmation. Un enregistrement automatique ne peut donc pas l'annuler par accident |
| V7 | Notifications dans l'application | Une rubrique « À faire » à l'accueil et un compteur dans le menu, calculés sur l'état réel. Pas de boîte de messages à vider : une tâche traitée par un collègue disparaît d'elle-même |
| V8 | Notifications hors de l'application | Par e-mail. SMS et WhatsApp attendent le choix d'un fournisseur (D-04 de DA-01) |
| V9 | Relance | Une seule, deux heures après l'envoi si rien n'est décidé. Le délai est un réglage du serveur |
| V10 | Contenu d'un e-mail (RG-14) | Type de cas, référence et lien. Le motif d'un retour y figure, jamais le commentaire, qui peut citer une personne |

## Périmètre

**Inclus :** écran de décision, approbation, retour avec motif, auto-validation, reprise d'un avis approuvé, « À faire », e-mails et relance.

**Exclu :** publication et liste « À publier » (`espace-public`) ; appels à traiter (`retours-cloture`) ; SMS et WhatsApp ; choix des canaux avant la décision (`canaux-diffusion`).

## Données

`release_versions` gagne la date de la décision, son auteur, le motif, le commentaire et la mention d'auto-validation. Le commentaire n'entre pas dans le journal.

`establishments` gagne l'autorisation de valider ses propres avis.

`notifications` (`EstablishmentEntity`, `IVersioned`) : destinataire, dossier, version, sujet (avis à valider, relance, approuvé, à corriger), état de l'envoi, nombre d'essais, date du prochain essai. C'est une file technique, absente du journal.

| Événement | Destinataires |
| --- | --- |
| Avis envoyé, puis relance | Tous ceux qui peuvent valider, sauf l'auteur |
| Avis approuvé | L'auteur et tous ceux qui peuvent publier, sauf qui a décidé |
| Avis à corriger | L'auteur, sauf s'il a décidé |

Les notifications sont préparées dans le même enregistrement que l'action. Une tâche de fond les envoie aussitôt, puis réessaie après 1, 5, 15 et 60 minutes. Avant chaque envoi, elle vérifie que l'information est encore vraie : un avis déjà décidé n'est plus annoncé, un compte désactivé ne reçoit rien.

## API

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| GET | `/api/cases/to-do` | `ReadCases` | Avis à valider et avis à corriger, selon les permissions : total et cinq premiers |
| POST | `/api/cases/{id}/releases/{number}/approve` | `ApproveReleases` | Dossier à jour |
| POST | `/api/cases/{id}/releases/{number}/return` | `ApproveReleases` | Dossier à jour |

Le dossier indique aussi si la personne connectée peut décider, et si quelqu'un le peut. Le profil de l'établissement porte l'autorisation d'auto-validation.

## Interface

- **Décision** (`/espace/dossiers/{id}/valider`) : l'avis exact, ce qu'il faut savoir pour décider (texte ajusté à la main, auteur, notes internes), et deux boutons toujours visibles sur mobile. Le lien de l'e-mail y mène, après connexion si besoin.
- **Dossier** : « Lire et décider » pour qui peut valider ; motif et commentaire d'un retour ; décisions dans l'historique.
- **Fiche** : le motif du retour reste visible pendant la correction.
- **Accueil** : « À valider » et « À corriger » en premier. Le total est repris dans le menu.
- **Dossiers** : filtres « À corriger » et « À publier ».

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Deux personnes décident en même temps | La première décision fait foi (RP-D2) ; l'autre reçoit 409 `case.already_decided` et l'écran affiche qui a décidé |
| Avis repris pendant la lecture | Même refus : le numéro de version décidé est celui qui a été lu |
| Décision renvoyée après une réponse perdue | Aucun second effet |
| Auteur qui décide sans autorisation | 422 `case.own_release` |
| Motif « autre » sans commentaire | 422 `case.comment_required` |
| Fiche modifiée alors que l'avis est approuvé | 409 `case.locked` |
| Panne de l'envoi d'e-mails | L'action réussit ; l'envoi est réessayé, puis abandonné après cinq essais |
| Établissement suspendu | Aucun e-mail |
| Dossier d'un autre établissement | 404 `case.not_found` |

## Tests

- API : approbation, retour, motif, décisions simultanées, renvoi, auto-validation, reprise après approbation, permissions, isolation, « À faire ».
- Notifications : destinataires, contenu sans donnée de la personne, relance, avis déjà décidé, panne et nouvel essai, compte désactivé.
- Écran : approuver, retourner avec motif, avis déjà décidé, auteur sans autorisation.
