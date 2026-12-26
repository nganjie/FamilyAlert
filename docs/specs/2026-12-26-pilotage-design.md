# Design — Pilotage

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/pilotage`
Plan : `docs/plans/2026-12-26-pilotage.md`

## Objectif

Montrer à l'établissement si ses avis servent, ce qui bloque et qui a fait quoi. Voir DA-01 §8, DA-02 §3 (S2), UC sur la consultation publique, DA-03 §5 (« sans activité »), RG-10, RG-15, RP-14.

## État actuel

Les dates des actions et le journal existent en base, mais aucun écran ne les montre. Les consultations et les partages ne sont pas comptés. Un avis en ligne oublié n'est jamais signalé.

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et de la maquette « Résultats », et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| I1 | Consultations et partages | Un compteur par dossier, par jour et par sorte. Rien sur le visiteur : ni adresse IP, ni appareil, ni cookie |
| I2 | Quand compter | À l'ouverture d'un avis en ligne, une fois par onglet ; au clic sur un partage. Une personne connectée n'est pas comptée. Les chiffres sont indicatifs : un robot peut les gonfler, un clic ne prouve pas l'envoi |
| I3 | Périodes | 30 jours, 3 mois ou 12 mois jusqu'à aujourd'hui, en heure du Cameroun |
| I4 | Délais | La **médiane** : un seul dossier resté ouvert un mois fausserait une moyenne |
| I5 | Taux et parts | Toujours avec les nombres (« 2 sur 14 ») : un pourcentage seul trompe sur de petits volumes |
| I6 | Qui voit les résultats | `ReadCases` ou `Administer` : les chiffres ne nomment personne (RG-15). Les avis les plus consultés sont donnés par référence |
| I7 | Journal | Dans les réglages (`Administer`), en phrases, filtré par sujet, personne et date. Il ne contient déjà aucune donnée de patient |
| I8 | Une action qui touche plusieurs tables | Une seule ligne à l'écran : même personne, même instant |
| I9 | Avis sans activité | En ligne sans retour ni action depuis 7 jours, réglable de 2 à 90. Sur l'accueil, pour qui peut clôturer. « Toujours d'actualité » relance le délai |
| I10 | Superadmin | Totaux de la plateforme, sans détail par établissement |

## Périmètre

**Inclus :** compteurs publics, page « Résultats », journal, avis sans activité, chiffres de la plateforme.

**Exclu :** durée de saisie d'un cas (il faudrait mesurer le temps passé sur l'écran) ; indicateurs du moteur (`moteur-correspondance`) et de Facebook (`facebook`) ; export ; journal de la plateforme pour le superadmin ; statistiques publiques.

## Indicateurs

| Indicateur | Calcul sur la période |
| --- | --- |
| Dossiers ouverts | Dossiers créés |
| Avis publiés | Dossiers dont la première publication est dans la période |
| De l'ouverture à la publication | Médiane, pour ces dossiers |
| Réponse du validateur | Médiane entre l'envoi et la décision, pour les décisions de la période |
| Retours pour correction | Versions retournées / versions décidées |
| Informations reçues | Total, part du formulaire public, moyenne par dossier diffusé (en ligne au moins un moment dans la période) |
| Envois aux médias en échec | Échecs / envois terminés |
| Dossiers clôturés | Par motif, s'ils le sont encore |
| Consultations, partages | Sommes des compteurs ; évolution par jour, semaine ou mois |

## Données

- `page_counters` : dossier, jour, sorte (consultation, WhatsApp, Facebook, lien, autre partage), nombre. Une ligne par dossier, jour et sorte. `IPageCounter` l'augmente en une seule instruction SQL, sans perte si deux visiteurs arrivent ensemble.
- `cases.checked_at` : dernier « Toujours d'actualité ».
- `establishments.quiet_days` : 7 par défaut.

## API

| Méthode | Route | Accès |
| --- | --- | --- |
| POST | `/api/public/releases/{code}/count` | Public, même limite que la lecture |
| GET | `/api/statistics?period=` | `ReadCases` ou `Administer` |
| GET | `/api/admin/journal` | `Administer` ; `topic`, `actor`, `from`, `to`, `before` |
| GET | `/api/super-admin/statistics?period=` | Superadmin |
| POST | `/api/cases/{id}/still-current` | `CloseCases` |

`GET /api/cases/to-do` gagne `quiet`, `GET /api/cases/{id}/publications` gagne les compteurs de l'avis, et le profil de l'établissement gagne `quiet_days`.

## Interface

- **Résultats** (menu) : période, chiffres clés, évolution des consultations, motifs de clôture, avis les plus consultés. Graphiques en HTML et SVG, sans bibliothèque, avec leurs valeurs en tableau.
- **Dossier** : consultations et partages dans la carte « Diffusion ».
- **Accueil** : « Sans nouvelle », avec « Toujours d'actualité ».
- **Réglages → Journal**, et le délai dans **Réglages → Établissement**.
- **Superadmin → Chiffres**.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Avis inconnu, retiré ou suspendu | Rien n'est compté ; la réponse ne le révèle pas |
| Le comptage échoue | La page de l'avis n'en montre rien |
| Aucune donnée sur la période | « — » pour un délai, jamais « 0 » ; message à la place d'un graphique vide |
| Dossier rouvert | Il ne compte plus parmi les clôturés |
| « Toujours d'actualité » sur un avis qui n'est plus en ligne | 409 `case.not_online` |
| Nouvelle action pendant la lecture du journal | La suite ne saute ni ne répète aucune ligne |
| Personne désactivée | Son nom reste dans le journal |

## Tests

- Compteurs : visites simultanées, avis fermé, aucune donnée du visiteur.
- Indicateurs : chaque calcul sur un cas connu, bornes de la période, isolation, permissions.
- Journal : filtres, suite, isolation, aucune donnée de patient ; toute entité journalisée a un sujet.
- Sans activité : délai, chaque action qui le relance, permission.
- Écran : phrases du journal, regroupement, états vides.
