# Design — Espace public

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/espace-public`
Plan : `docs/plans/2026-12-26-espace-public.md`

## Objectif

Un publicateur met en ligne un avis approuvé. Une famille le trouve sur le portail ou par un lien, le lit sans compte, appelle l'établissement et le partage. Voir DA-00 §6, DA-02 §3.1, §4.3, §4.6, §4.9, §4.10, UC-04, UC-07, UC-10 et UC-12, DA-03 RP-01 à RP-11.

## État actuel

Un avis approuvé reste « À publier ». L'accueil du site est une page provisoire.

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| E1 | Adresse d'un avis | `/avis/{code}`. Le code, tiré au hasard à la première publication, appartient au dossier : le lien partagé survit à une correction. La référence n'est unique que dans un établissement et se devine |
| E2 | Où ranger la publication ? | Sur la version (`release_versions`). La page publique est toujours active et ne peut pas échouer. La table `publications` viendra avec les autres canaux |
| E3 | Corriger un avis en ligne (P-07) | La fiche se modifie librement ; l'avis en ligne ne change pas. La nouvelle version est validée, puis publiée à la place de l'ancienne |
| E4 | Envoyer un texte identique à celui en ligne | Refusé : il n'y a rien à valider |
| E5 | Retirer un avis | Motif obligatoire : erreur dans l'avis, demande de la personne ou de sa famille, avis devenu inutile, autre. Le contenu disparaît aussitôt |
| E6 | Page d'un avis retiré (RP-11) | « Cet avis n'est plus en cours » et le téléphone actuel de l'établissement, rien d'autre |
| E7 | Établissement suspendu | Ses avis quittent le portail, et leur page ne donne plus de contact |
| E8 | Filtre « type de cas » | Remplacé par la situation, personne vivante ou décédée : chaque établissement renomme ses types, une famille ne les reconnaîtrait pas |
| E9 | Recherche | Tous les mots saisis doivent figurer dans l'avis publié, sans tenir compte des accents ni des majuscules |
| E10 | Moteurs de recherche (D-09, P-03) | Un avis en ligne est indexable. Une page fermée ou inconnue porte `noindex`, posé par le navigateur. Les espaces privés sont exclus par `robots.txt` |
| E11 | Partage | Partage du téléphone s'il existe, sinon WhatsApp, Facebook et copie du lien. Aucun script d'un réseau social |

## Périmètre

**Inclus :** publication et retrait, correction d'un avis en ligne, « À publier », portail avec recherche et filtres, page d'un avis, appel, itinéraire, partage.

**Exclu :** « J'ai une information », clôture et suspension d'un dossier (`retours-cloture`) ; autres canaux et liste des retraits à la main (`canaux-diffusion`) ; compteurs de consultations et de partages (`pilotage`) ; plan du site pour les moteurs (`mise-en-ligne`) ; « Je cherche un proche » (`moteur-correspondance`).

## Données

`release_versions` gagne la date et l'auteur de la publication, la date, l'auteur, le motif et le commentaire du retrait, et le texte de recherche, présent seulement tant que l'avis est en ligne. Le commentaire n'entre pas dans le journal.

`cases` gagne le code public, unique dans toute la plateforme.

Le statut affiché d'un dossier est celui de sa dernière version. Si elle a été reprise, c'est « En ligne » quand une version l'est encore, sinon « Brouillon ». La liste signale « En ligne » à côté du statut de la version en préparation.

## API

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| POST | `/api/cases/{id}/releases/{number}/publish` | `PublishReleases` | Dossier à jour |
| POST | `/api/cases/{id}/releases/{number}/withdraw` | `WithdrawPublications` | Dossier à jour |
| GET | `/api/public/releases` | publique | Avis en ligne, du plus récent au plus ancien : `q`, `region`, `establishment`, `family`, `days` |
| GET | `/api/public/releases/{code}` | publique | L'avis, ou le contact seul s'il n'est plus en cours |
| GET | `/api/public/releases/establishments` | publique | Établissements qui ont un avis en ligne |

`PublicReleaseService` est le seul service à lire les avis de tous les établissements. Il ne renvoie que le contenu figé, la famille du cas, la région et la date.

## Interface

- **Dossier** : « Publier… » avec confirmation, puis lien de la page, copie du lien, « Corriger l'avis » et « Retirer… ». Publications et retraits dans l'historique.
- **Fiche** d'un avis en ligne : un rappel dit que le public voit encore l'ancienne version.
- **Accueil** : liste « À publier », comptée dans le menu. **Dossiers** : filtre « En ligne ».
- **Portail** (`/`) : recherche en premier, filtres, avis en cartes. Les critères sont dans l'adresse : le retour arrière les garde.
- **Page d'un avis** (`/avis/{code}`) : texte, établissement, date. Sur mobile, « Appeler » et « Partager » restent visibles.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Deux personnes publient en même temps | La première fait foi (RG-17) ; l'autre reçoit 409 `case.already_published` |
| Avis repris juste avant la publication | 409 `case.not_approved` |
| Publication ou retrait renvoyé après une réponse perdue | Aucun second effet |
| Contenu qui ne correspond plus à son empreinte (RP-01) | 409 `case.not_approved` |
| Retrait d'un avis déjà retiré ou remplacé | 409 `case.not_online` |
| Motif « autre » sans commentaire | 422 `case.comment_required` |
| Envoi d'un texte identique à l'avis en ligne | 422 `case.unchanged` |
| Nouvelle version reprise ou retournée | L'avis en ligne n'est pas touché |
| Code inconnu | 404 `release.not_found` |
| Aucun résultat | Message neutre : seuls les avis en cours sont affichés |

## Tests

- API : publication, remplacement, retrait, simultanéité, renvoi, permissions, isolation, statut d'un dossier en correction.
- Public : aucun champ interne, brouillon ou avis non publié visible ; retrait immédiat ; suspension ; recherche, filtres, pages.
- Écran : publier, retirer, portail et ses critères, avis en ligne et fermé, `noindex`.
