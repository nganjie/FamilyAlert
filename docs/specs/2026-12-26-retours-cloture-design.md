# Design — Retours et clôture

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/retours-cloture`
Plan : `docs/plans/2026-12-26-retours-cloture.md`

## Objectif

Un visiteur transmet une information depuis un avis. L'établissement note ses appels, suit chaque information jusqu'à sa conclusion, puis suspend ou clôture le dossier. Voir DA-00 §6 (RP-V3 à RP-V5), DA-02 §4.4, §4.5, §4.11, UC-05, UC-06, UC-11, DA-03 §3.4, §5, RG-07, RG-10, RG-11, RP-11 à RP-13.

## État actuel

Un avis se publie et se retire. Un dossier ne se termine jamais, et la page publique ne propose que l'appel.

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| R1 | Statuts d'un retour | Nouveau, à vérifier, concluant, non concluant. Traiter un retour, c'est choisir une suite (rappeler, convoquer, transmettre, aucune) et un statut. Une conclusion peut être corrigée |
| R2 | Retour « Concluant » (O-05) | Le dossier propose la clôture. Elle n'est jamais automatique : un retour ne confirme pas une identité (RG-07) |
| R3 | État d'un dossier (O-06) | Trois états enregistrés : actif, suspendu, clôturé. Le reste se déduit de l'avis et des retours. Un dossier dont l'avis est retiré reste actif |
| R4 | Suspension (P-08) | Motif écrit obligatoire. L'avis est masqué aussitôt, mais garde sa place : à la reprise, il est de nouveau visible sans nouvelle validation, car son texte n'a pas changé. Pendant la suspension, on peut seulement noter un appel, retirer l'avis (API) ou clôturer |
| R5 | Clôture | Motif parmi ceux du type de cas, ou « autre » avec un commentaire. L'avis en ligne est retiré, l'avis en attente ou approuvé est annulé. Pas d'avis de fin de recherche : la page dit seulement qu'il n'est plus en cours |
| R6 | Clôture par erreur | « Rouvrir » le dossier. L'avis ne revient pas seul : il repasse par la validation |
| R7 | Retours non traités à la clôture | Ils quittent la liste « À traiter » et restent dans le dossier. Un retour reçu après la clôture y apparaît |
| R8 | Coordonnées de l'appelant | Affichées à la demande, avec la permission `ViewCallerContacts`. Chaque consultation est journalisée (RG-10). Sans cette permission, un numéro écrit dans le message est masqué |
| R9 | Robots et envois répétés | Champ piège, 20 envois par heure et par adresse IP. Le même message du même numéro sur le même avis, dans la journée, n'est enregistré qu'une fois. Pas de service externe de contrôle |
| R10 | Notification | E-mail à qui peut enregistrer un retour : type de cas, référence, lien. Un seul e-mail par dossier et par quart d'heure |

## Périmètre

**Inclus :** formulaire « J'ai une information », appels, suivi des retours, suspension, reprise, clôture, réouverture.

**Exclu :** alerte « sans activité » et indicateurs (`pilotage`) ; retrait des autres canaux à la clôture (`canaux-diffusion`) ; durée de conservation et effacement (O-07, avant `mise-en-ligne`) ; correspondances (`moteur-correspondance`).

## Données

- `feedbacks` : dossier, canal, résumé (500), suite, statut, note de conclusion, nom et téléphone de l'appelant, lien avec la personne, date du consentement.
- `case_events` : clôture, réouverture, suspension, reprise ; motif et commentaire. L'auteur et la date sont ceux de la ligne.
- `cases` gagne l'état et sa date.
- `notifications` : la version devient facultative, le retour s'ajoute.

Aucun texte, nom ou numéro n'entre dans le journal.

## API

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| POST | `/api/public/releases/{code}/feedback` | publique | Rien |
| GET | `/api/feedbacks?pending=` | `ReadCases` | Retours de l'établissement, page par page |
| GET | `/api/cases/{id}/feedbacks` | `ReadCases` | Retours du dossier |
| POST | `/api/cases/{id}/feedbacks` | `RecordFeedback` | Le retour |
| PUT | `/api/feedbacks/{id}` | `RecordFeedback` | Le retour |
| POST | `/api/feedbacks/{id}/contact` | `ViewCallerContacts` | Nom et téléphone ; consultation journalisée |
| POST | `/api/cases/{id}/close`, `/reopen`, `/suspend`, `/resume` | `CloseCases` | Dossier à jour |

`GET /api/cases` accepte `stage`. Sans état ni texte cherché, les dossiers clôturés n'apparaissent pas.

## Interface

- **Page d'un avis** : « J'ai une information » ouvre `/avis/{code}/information`. Lien avec la personne, message, nom, téléphone, consentement ; puis confirmation et téléphone officiel, sans promesse.
- **Appels** (`/espace/appels`) : à traiter ou tous. **Nouvel appel** : depuis l'accueil, les appels ou un dossier ; on cherche le dossier s'il n'est pas donné.
- **Dossier** : informations reçues, « Traiter… », coordonnées à la demande ; « Suspendre… », « Clôturer… » ; événements dans l'historique.
- **Accueil** : liste « Appels à traiter », comptée dans le menu.
- Rappel affiché : « Un appel ne confirme pas une identité. »

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Avis retiré, suspendu ou clôturé pendant la saisie | 409 `release.not_online` ; l'écran donne le téléphone |
| Consentement absent | 422 `feedback.consent_required` |
| Trop d'envois | 429 `auth.too_many_requests` ; l'écran donne le téléphone |
| Envoi renvoyé après une réponse perdue | Aucun second retour |
| Deux personnes traitent le même retour | 409 `data.concurrent_update` |
| Action sur l'avis d'un dossier suspendu ou clôturé | 409 `case.not_active` |
| Dossier déjà clôturé, suspendu ou repris par un autre | 409 `case.stage_changed` |
| Clôture pendant une validation ou une publication | La première enregistrée gagne |
| Motif « autre » ou suspension sans commentaire | 422 `case.comment_required` |
| Motif absent du type de cas | 422 `request.invalid` |
| Avis à valider d'un dossier suspendu | Absent de « À faire » ; pas de relance |

## Tests

- API : formulaire public et ses refus, doublon, isolation, permissions, masquage et journal des coordonnées, traitement, clôture, réouverture, suspension, visibilité publique, notifications.
- Écran : formulaire public, nouvel appel, traitement, clôture et suspension, droits.
