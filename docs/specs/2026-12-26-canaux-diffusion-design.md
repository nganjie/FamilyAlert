# Design — Canaux de diffusion

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/canaux-diffusion`
Plan : `docs/plans/2026-12-26-canaux-diffusion.md`

## Objectif

Faire sortir un avis du site : l'imprimer avec un QR code, l'envoyer aux médias et le partager sur WhatsApp, puis savoir où le retirer quand il n'est plus en cours. Voir DA-01 §8, DA-02 §4.3, §4.5, UC-04, UC-07, DA-03 §3.4, §8, RP-03 à RP-06.

## État actuel

Un avis publié a une page publique, et rien d'autre. Aucune trace de ce qui a été affiché ou transmis, donc aucun rappel au moment du retrait.

## Décisions

Le propriétaire a demandé le 2026-12-26 de réaliser cette étape jusqu'à la fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| C1 | Canaux | Affiche, médias, WhatsApp. La page publique reste la référence (RP-09). Facebook a sa propre étape |
| C2 | Quand diffuser | Seulement un avis en ligne : le QR code et le lien mènent à sa page |
| C3 | Affiche | PDF A4 : établissement, titre et texte exacts de la version publiée, téléphone, référence, date, QR code. Couleurs neutres pour un décès. Un texte trop long continue sur une autre page, il n'est jamais coupé |
| C4 | Aperçu par canal pour le validateur (DA-03 §8.2) | Aucun écran de plus : chaque canal reprend mot pour mot le titre et le texte approuvés, et n'ajoute que le contact, la référence et le lien |
| C5 | Médias | Un e-mail par média, qui ne voit pas les autres : texte prêt à lire, lien, affiche jointe. Expéditeur au nom de l'établissement, réponses vers son e-mail officiel |
| C6 | Choix à la publication | « Envoyer aussi aux médias », coché d'avance si l'établissement a des contacts, dans la confirmation de publication. L'envoi reste possible ensuite, média par média |
| C7 | Affiche et WhatsApp | La personne imprime ou partage, puis le confirme d'un clic. Rien n'est noté sans cette confirmation (RP-05) |
| C8 | WhatsApp | Texte et lien, sans image : WhatsApp n'accepte pas de pièce jointe par lien |
| C9 | Échec d'un envoi | Cinq essais, puis « Non envoyé », avec « Réessayer » et « Ignorer ». Les autres canaux ne sont pas touchés (RP-04) |
| C10 | Avis retiré, remplacé, suspendu ou clôturé | Le dossier liste ce qui reste à retirer. Affiches et partages se cochent à la main. « Prévenir les médias » leur envoie la consigne de ne plus diffuser, avec la référence seulement |
| C11 | Nouvelle version envoyée à un média | L'e-mail dit qu'elle remplace la précédente, qui n'est alors plus à retirer |
| C12 | Liste sur l'accueil | « Diffusion à vérifier » : échecs et retraits restants |
| C13 | Permissions | Tout passe par `PublishReleases`. Les contacts des médias et le texte d'accompagnement sont dans les réglages (`Administer`), 50 contacts au plus |

## Périmètre

**Inclus :** affiche PDF, e-mail aux médias, partage WhatsApp, suivi et retraits, contacts des médias.

**Exclu :** Facebook et son visuel carré (`facebook`) ; image pour WhatsApp ; compteurs (`pilotage`) ; diffusion déclarée sur un autre canal.

## Données

- `media_contacts` : nom, e-mail unique dans l'établissement.
- `publications` : version, canal, état (en attente, faite, échec, annulée), état du retrait, essais. Pour un média, le nom et l'e-mail sont copiés : la trace survit à la suppression du contact.
- `establishments` gagne le texte d'accompagnement.

Une version n'a qu'une diffusion en cours par canal et par média (index unique).

## Envoi

`PublicationSender` suit la règle des notifications : tout est préparé dans l'enregistrement de l'action, revérifié à l'envoi, et l'essai est compté avant l'envoi. Un avis qui n'est plus en ligne annule l'envoi ; un dossier repris annule la consigne de retrait.

## API

| Méthode | Route | Permission |
| --- | --- | --- |
| GET | `/api/cases/{id}/publications` | `ReadCases` |
| GET | `/api/cases/{id}/poster` | `ReadCases` ; PDF de la version en ligne |
| POST | `/api/cases/{id}/publications` | `PublishReleases` ; affiche ou WhatsApp, confirmé |
| POST | `/api/cases/{id}/publications/media` | `PublishReleases` ; contacts choisis |
| POST | `/api/cases/{id}/publications/{publicationId}/retry`, `/remove` | `PublishReleases` |
| POST | `/api/cases/{id}/publications/media-stop` | `PublishReleases` |
| GET, POST | `/api/admin/media-contacts` | `Administer` |
| PUT, DELETE | `/api/admin/media-contacts/{id}` | `Administer` |
| PUT | `/api/admin/media-contacts/message` | `Administer` |

`POST /api/cases/{id}/releases/{number}/publish` accepte `send_to_media`.

## Interface

- **Dossier** : carte « Diffusion », avec l'affiche, les médias et WhatsApp ; ce qui est fait, en échec ou à retirer.
- **Publication** : la case « Envoyer aussi aux médias ».
- **Accueil** : « Diffusion à vérifier ».
- **Réglages → Médias** : contacts et texte d'accompagnement.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Avis retiré ou suspendu avant l'affiche ou l'envoi | 409 `case.not_online` |
| Envoi ou confirmation renvoyés | Aucun doublon |
| Deux personnes envoient au même média au même instant | La seconde reçoit 409 `data.concurrent_update` et voit la liste à jour |
| Contact supprimé pendant le choix | 404 `media_contact.not_found` |
| Même e-mail deux fois dans les contacts | 409 `media_contact.email_taken` |
| Plus de 50 contacts | 422 `media_contact.too_many` |
| Retrait coché alors que l'avis est en ligne | 409 `publication.not_removable` |
| Réessayer un envoi qui n'est pas en échec | 409 `publication.not_failed` |
| Média qui reçoit déjà la nouvelle version | Pas de consigne de retrait contradictoire |

## Tests

- API : affiche, envoi unique par média, textes des e-mails, échec et nouvel essai, retrait, remplacement, suspension et reprise, isolation, permissions.
- Affiche : texte complet extrait du PDF, texte long, langues camerounaises ; QR code relu.
- Écran : publication avec médias, confirmation, retraits, réglages.
