# Design — Dossiers et communiqués

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/dossiers-communiques`
Plan : `docs/plans/2026-12-26-dossiers-communiques.md`

## Objectif

Une personne chargée de la publication ouvre un cas, remplit une fiche courte et voit l'avis se composer en direct. Tout est enregistré sans qu'elle y pense. Quand l'avis est prêt, elle l'envoie pour validation : son texte est alors figé. Cible : moins de 3 minutes. Voir DA-02 §4.1, UC-01, UC-02 et DA-03 §3 à §6.

## État actuel

Les types de cas, le dictionnaire et `ReleaseComposer` existent. Aucun dossier ne peut être créé.

## Décisions

Le propriétaire a demandé le 2026-12-26 d'enchaîner spec, plan, code et fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| C1 | Quand le dossier est-il créé ? | À la première information saisie, avec sa référence (DA-02 §4.1). Ouvrir la page ou choisir un type ne crée rien |
| C2 | Forme de la référence | Initiales de l'établissement, année, numéro sur quatre chiffres au moins : `HL-2026-0142`. Le numéro vient d'un compteur par établissement et par année ; il n'est jamais réutilisé (RG-01) |
| C3 | Combien de tables ? | Deux : `cases` porte le type, la fiche et le brouillon du texte ; `release_versions` porte chaque version soumise. Un dossier a un seul avis, dont les versions se suivent : une relance sera une version de plus. Pas de table `releases` ni `person_infos` |
| C4 | Ajuster le texte | Le texte suit la fiche tant qu'il n'est pas ajusté. Ensuite il est libre, et l'écran signale que la fiche a changé depuis. « Reprendre le texte automatique » revient en arrière |
| C5 | Donnée interne dans le texte libre (O-04) | L'envoi est refusé si le texte contient la valeur d'un champ interne de la fiche. Une donnée tapée autrement reste possible : la version indique au validateur que le texte a été ajusté |
| C6 | Valeurs de remplissage (RG-03) | « Inconnu », « X », « néant »… sont enregistrées dans le brouillon, signalées, et bloquent l'envoi. Les refuser pendant la frappe gênerait la saisie de « Xavier » |
| C7 | Changer de type | Possible tant qu'aucune version n'a été envoyée. Les informations communes restent ; les autres sont masquées et reviennent si l'on reprend l'ancien type |
| C8 | Reprendre un avis envoyé | Permis tant qu'il n'est pas décidé. La version est conservée avec l'état « Reprise ». Sans cela, une faute vue juste après l'envoi attendrait le validateur |
| C9 | Contenu figé | Titre, texte, référence, nom, ville et téléphone officiel de l'établissement, avec une empreinte SHA-256. Changer le téléphone officiel ne modifie donc jamais un avis déjà envoyé |
| C10 | Notes internes | Visibles seulement de qui modifie les dossiers ou valide (DA-03 §3.2) |
| C11 | Brouillon sans réseau | Rien n'est gardé dans le navigateur : un poste d'hôpital est partagé. L'écran réessaie seul et avertit avant de fermer |

## Périmètre

**Inclus :** liste des dossiers avec recherche, création, fiche, enregistrement automatique, aperçu, texte ajusté, envoi pour validation, reprise, page du dossier avec son historique.

**Exclu :** décision du validateur et notifications (`validation`) ; publication (`espace-public`) ; appels, suspension, clôture et statut du dossier (`retours-cloture`) ; réattribution d'un dossier à une autre personne (`pilotage`).

## Données

`cases` (`EstablishmentEntity`, `IVersioned`) : référence (unique dans l'établissement), type de cas, informations du dictionnaire (une colonne par champ ; l'âge en trois), titre et texte ajustés, empreinte du texte automatique au moment de l'ajustement, nombre de versions. Aucune valeur de la fiche n'entre dans le journal.

`release_versions` (`EstablishmentEntity`, `IVersioned`) : dossier, numéro (unique dans le dossier), état, contenu figé (`jsonb`), empreinte, texte ajusté ou non. Seul l'état peut changer.

`case_counters` : dernier numéro par établissement et par année.

État affiché : celui de la dernière version, ou « Brouillon » s'il n'y en a pas ou si elle a été reprise.

## API

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| GET | `/api/cases` | `ReadCases` | Page de dossiers ; recherche par nom, surnom ou référence ; filtre par état |
| GET | `/api/cases/types` | `EditCases` | Types actifs |
| GET | `/api/cases/{id}` | `ReadCases` | Dossier complet : fiche, avis composé, problèmes, versions |
| POST | `/api/cases` | `EditCases` | Dossier créé |
| PUT | `/api/cases/{id}` | `EditCases` | Dossier à jour |
| POST | `/api/cases/{id}/submit` | `SubmitReleases` | Dossier à jour |
| POST | `/api/cases/{id}/recall` | `SubmitReleases` | Dossier à jour |

## Interface

- **Dossiers** (nouvelle entrée du menu) : recherche, filtre « Tous, Brouillons, En attente », bouton « Nouveau cas ».
- **Nouveau cas** : grandes cartes, personne vivante puis personne décédée.
- **Fiche** : à gauche les informations du type, publiques puis internes ; à droite l'avis en direct, avec l'en-tête et le téléphone officiel. Sur mobile, l'avis suit la fiche et un bouton y mène. L'état d'enregistrement est toujours visible. Une information obligatoire qui manque apparaît « … » dans l'avis.
- **Dossier** : avis, informations, historique. Une action principale selon l'état.
- **Accueil** : « Nouveau cas » et les derniers dossiers.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Deux créations en même temps | Deux numéros différents : la seconde recommence avec le numéro suivant |
| Deux personnes modifient la même fiche | La seconde reçoit 409 `data.concurrent_update` ; l'écran propose de recharger |
| Fiche modifiée pendant qu'un avis attend une décision | 409 `case.locked` |
| Envoi avec une information manquante, une date future, un numéro ou une donnée interne dans le texte | 422 `case.not_ready` ; l'écran liste quoi corriger |
| Reprise d'un avis déjà décidé | 409 `case.not_pending` |
| Demande renvoyée après une réponse perdue | Aucun second effet : ni second dossier, ni faux conflit |
| Type changé après un envoi | 409 `case.type_locked` |
| Type désactivé ou d'un autre établissement à la création | 404 `case_type.not_found` |
| Type désactivé après la création | Le dossier continue |
| Dossier d'un autre établissement | 404 `case.not_found` |

## Tests

- Référence : initiales, suite des numéros, créations simultanées, changement d'année.
- Problèmes d'une fiche : chacun, et une fiche correcte.
- API : permissions, isolation, brouillon, conflit, envoi figé, contact figé, reprise, verrou, notes internes masquées, journal sans valeur.
- Écran : création à la première saisie, un seul enregistrement à la fois, nouvel essai après une panne, conflit.
