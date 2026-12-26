# Design — Moteur de correspondance

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/moteur-correspondance`
Plan : `docs/plans/2026-12-26-moteur-correspondance.md`

## Objectif

Une famille décrit une seule fois la personne qu'elle cherche. Le système compare cette description aux dossiers ouverts de tous les établissements, aujourd'hui et pendant trois mois. L'établissement concerné examine la piste et appelle lui-même la famille. Voir DA-00 §7 (RC-01 à RC-09), DA-02 §4.12 à §4.15, UC-13 à UC-17, DA-03 §11, RG-22 à RG-27.

## État actuel

Le portail permet de chercher parmi les avis publiés. Une famille dont le proche n'a pas encore d'avis, ou n'est pas identifié, ne trouve rien.

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| M1 | Envoi des SMS | Aucun fournisseur n'est choisi. L'application passe par `ISmsSender` ; en développement, le SMS s'affiche dans la console. Sans fournisseur, le formulaire reste fermé et le portail ne le propose pas : aucune demande n'existe sans téléphone vérifié (RC-01) |
| M2 | Score trop facile entre deux inconnus (O-08) | Le score est rapporté aux critères comparables, **mais à 60 points au moins**. Même âge, même ville et même période donnent 58 : il faut un indice de plus (nom, origine, signe) pour atteindre 60 |
| M3 | Cas au-delà de la limite de 3 (O-09) | Chaque analyse relit tous les dossiers ouverts, sauf ceux déjà proposés : un cas laissé de côté revient à l'analyse suivante |
| M4 | Nouveau cas (O-10) | Un dossier créé ou modifié est comparé à toutes les demandes actives environ dix minutes après, sans consommer de tentative |
| M5 | Date de référence d'un dossier | Admission, sinon décès ou dépôt. Plus de 3 jours avant les dernières nouvelles : éliminatoire, car une famille se trompe facilement d'un jour ou deux |
| M6 | Surnom et signes | Comptés seulement s'ils concordent, sauf deux surnoms différents. Deux descriptions de vêtements sans mot commun ne prouvent rien |
| M7 | Statut supposé | « Je ne sais pas » est choisi au départ. « Vivante » écarte les dossiers de personnes décédées (DA-03 §11.4) |
| M8 | Suivi par le demandeur | Le lien reçu par SMS ouvre la page, un code SMS ouvre une session de 30 minutes. Aucun détail sur les cas examinés |
| M9 | Limites | 3 demandes actives par numéro ; 6 codes par numéro et par jour ; 5 essais par code ; 10 envois par heure et par adresse IP. La quatrième demande est refusée après vérification du code et signalée au superadmin |
| M10 | Coordonnées du demandeur | Affichées à la demande, après la décision « Plausible », avec la permission `ReviewMatches`. Chaque affichage est journalisé |
| M11 | Retour au dossier | « Plausible » ajoute une information « à vérifier » au dossier, sans nom ni numéro. « Confirmée » la rend concluante : le dossier propose alors la clôture. « Non concordante » la rend non concluante |
| M12 | Proposition expirée | Déduite, jamais enregistrée : la demande est close ou le dossier est clôturé |
| M13 | Conservation (D-14) | Les données d'une demande sont effacées 90 jours après sa fin. Une demande jamais confirmée est supprimée après 24 heures |
| M14 | E-mail du demandeur | Non demandé : rien ne l'utilise |
| M15 | Rappel avant la fin | Un SMS 7 jours avant la dernière analyse |

## Périmètre

**Inclus :** dépôt vérifié par SMS, suivi, analyse et relances, examen par l'établissement, signalement, modération et réglages du superadmin, effacement.

**Exclu :** branchement d'un fournisseur de SMS (`mise-en-ligne`) ; photographies et biométrie ; notification du demandeur en cas de piste (DA-00 §7.6).

## Données

- `search_requests` : référence `DR-2026-0001` donnée à la confirmation, demandeur, description, statut, tentatives, dates d'analyse, motif de fin, code de suivi. Aucun établissement.
- `search_tokens` : codes et sessions, par leur empreinte.
- `search_messages` : SMS à envoyer, avec nouveaux essais.
- `search_reports` : signalements, avec le nom de l'établissement qui signale.
- `match_proposals` : demande, dossier, score, critères, décision. Un couple demande-dossier n'existe qu'une fois. Appartient à l'établissement du dossier.
- `matching_settings` : seuil, calendrier, propositions par analyse. `matching_cursors` : dernier passage sur les dossiers.
- `notifications` gagne la proposition ; `feedbacks` gagne le canal `Match`.

Aucun nom, numéro ou description n'entre dans le journal.

## Score

Les poids sont ceux de DA-03 §11.4. Score = points × 100 ÷ max(points comparables, 60).

| Critère | Points | Éliminatoire |
| --- | --- | --- |
| Sexe, statut supposé | 0 | Contraires |
| Nom (ordre indifférent, orthographe et son proches) | 35 | — |
| Nom réduit à un seul mot, d'un côté ou de l'autre | 15 au plus | — |
| Surnom | 15 | — |
| Âge | 15 à 5 ans d'écart, 7 à 10 ans | Plus de 15 ans |
| Origine | 10 même localité, 5 même région | — |
| Chronologie | 10 jusqu'à 14 jours après, 5 jusqu'à 60 | Plus de 3 jours avant |
| Lieu | 10 même ville, 5 même région | — |
| Signes | 3 pour un mot commun, 5 pour deux | — |

## API

| Méthode | Route | Accès |
| --- | --- | --- |
| GET | `/api/public/searches/availability` | publique |
| POST | `/api/public/searches`, `/{id}/code`, `/{id}/confirm` | publique |
| POST | `/api/public/searches/track/{code}/code`, `/track/{code}/session` | publique |
| GET, PUT | `/api/public/searches/mine` | session de suivi (`X-Search-Session`) |
| POST | `/api/public/searches/mine/resolve`, `/withdraw`, `/reactivate` | session de suivi |
| GET | `/api/matches?pending=`, `/api/matches/{id}` | `ReviewMatches` |
| POST | `/api/matches/{id}/plausible`, `/confirm`, `/dismiss`, `/contact`, `/report` | `ReviewMatches` |
| GET | `/api/super-admin/searches`, `/{id}` | superadmin |
| POST | `/api/super-admin/searches/{id}/disable`, `/clear-reports` | superadmin |
| GET, PUT | `/api/super-admin/searches/settings` | superadmin |

`GET /api/cases/to-do` gagne la liste des pistes à examiner.

## Interface

- **Portail** : « Je cherche un proche » ouvre `/je-cherche`. Trois étapes : la personne, vous, le code. Puis la référence et ce qui va se passer, sans promesse.
- **Suivi** (`/ma-recherche/{code}`) : statut, prochaine analyse, description à compléter, « J'ai retrouvé la personne », retirer, relancer une fois.
- **Pistes** (`/espace/pistes`) : à examiner ou toutes. Une piste met côte à côte la personne recherchée et le dossier, avec le score et chaque information.
- **Superadmin → Recherches** : liste, demandes signalées, désactivation avec motif, réglages.
- Rappel affiché : « Une piste n'est pas une identification. Ne donnez aucune information sur un patient avant d'avoir vérifié et, si possible, obtenu son accord. »

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Aucun fournisseur de SMS | 503 `search.not_available` |
| Code faux, expiré ou épuisé | 422 `search.code_invalid` |
| Trop de codes ou de demandes | 422 `search.too_many_codes`, `search.too_many` |
| Session de suivi expirée | 401 `search.session_expired` |
| Description sans aucun élément comparable | 422 `search.too_vague` : il faut un nom, un surnom, ou l'âge avec le lieu ou l'origine |
| Demande déjà close | 409 `search.closed` |
| Deux personnes décident en même temps | 409 `match.already_decided` ; l'écran montre qui a décidé |
| Demande close ou dossier clôturé avant la décision | 409 `match.expired` |
| Établissement suspendu | Ses dossiers ne sont pas comparés |
| Deux passages simultanés | L'unicité du couple évite un doublon |

## Tests

- Score : chaque critère, éliminations, plancher de 60, orthographes proches.
- API : dépôt, code, limites, suivi, analyse, relances, nouveau cas, décisions, coordonnées et journal, isolation, signalement, désactivation, effacement, SMS et e-mails sans donnée personnelle.
- Écran : dépôt, suivi, examen, modération.
