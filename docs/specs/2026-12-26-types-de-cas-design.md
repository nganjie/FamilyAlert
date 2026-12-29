# Design — Types de cas

Date : 2026-12-26
Statut : Implémentée
Branche : `feature/types-de-cas`
Plan : `docs/plans/2026-12-26-types-de-cas.md`

## Objectif

L'administrateur d'un établissement choisit les situations que son équipe pourra traiter, les informations demandées pour chacune et le texte type de l'avis. Il voit l'avis se composer pendant qu'il règle. Voir DA-00 §4, DA-02 §6, DA-03 §3.

Cette étape fournit aussi le dictionnaire des champs et la composition du texte, que `dossiers-communiques` utilisera tels quels.

## État actuel

Les établissements, les rôles et les réglages existent (`workspace/pages/settings/`). Rien ne décrit un cas.

## Décisions

Le propriétaire a demandé le 2026-12-26 d'enchaîner spec, plan, code et fusion : les choix ci-dessous sont faits sur la base des DA et restent modifiables.

| # | Question | Décision |
| --- | --- | --- |
| T1 | Créer librement un type ? | Non : activer et adapter les six types du catalogue (proposition D-06 de DA-00). Un type se désactive, il ne se supprime pas |
| T2 | Où vit le dictionnaire ? | Dans le code : une énumération fixe. Aucun champ libre, donc aucune donnée exclue possible (RG-19) |
| T3 | Quels types sont actifs au départ ? | Personne vivante, sauf pour une morgue rattachée : personne décédée. Les autres attendent que l'administrateur relise leur texte (Q9 et Q10 de DA-01) |
| T4 | Modèle de communiqué | Un seul par type, porté par le type : pas de table séparée |
| T5 | Information manquante | Un passage entre crochets disparaît si l'une de ses informations manque. Une information facultative doit être entre crochets : l'avis n'a jamais de trou (RG-03) |
| T6 | Qui compose le texte ? | Le serveur seul. L'aperçu, la validation et la publication donneront donc exactement le même texte |
| T7 | Motifs de clôture | Liste fixe de DA-02 §4.5, dont chaque type choisit une partie. « Autre » est toujours proposé. Une liste fixe garde des statistiques comparables |
| T8 | Circonstances d'un décès | Seulement « trouvé sur la voie publique » et « trouvé seul ». Un accident ou un malaise indiquerait la cause du décès, exclue par DA-00 §4 |
| T9 | Numéro dans un modèle | Refusé : le contact publié est toujours celui des réglages de l'établissement (DA-03 §7) |
| T10 | Délai avant dispositions | Une date, pas une durée : un lecteur ne sait pas quand une durée a commencé |

## Périmètre

### A. Dictionnaire

| Champ | Code | Classe | Famille | Repères dans le modèle |
| --- | --- | --- | --- | --- |
| Nom et prénoms | `FullName` | Publiable | Toutes | `{nom}` : précédé de « M. » ou « Mme » si le sexe est connu |
| Surnom ou nom d'usage | `Nickname` | Publiable | Toutes | `{surnom}` |
| Sexe | `Sex` | Publiable | Toutes | `{personne}`, `{e}`, `{il}` |
| Âge, exact ou estimé | `Age` | Publiable | Toutes | `{age}` |
| Date de naissance | `BirthDate` | Publiable | Toutes | `{date_naissance}` |
| Origine géographique | `Origin` | Publiable | Toutes | `{origine}` |
| Date d'admission | `AdmissionDate` | Publiable | Vivante | `{date_admission}` |
| Date de fin de soins | `CareEndDate` | Publiable | Vivante | `{date_fin_soins}` |
| Date du décès ou du dépôt | `DeathOrDepositDate` | Publiable | Décédée | `{deces_ou_depot}` |
| Délai avant dispositions | `DispositionDeadline` | Publiable | Décédée | `{delai}` |
| Circonstance générale | `Circumstance` | Publiable | Toutes | `{circonstance}` |
| Signes descriptifs | `DescriptiveSigns` | Publiable | Toutes | `{signes}` |
| Accompagnant présent | `CompanionPresent` | Interne | Vivante | — |
| Autorité ayant déposé le corps | `DepositingAuthority` | Interne | Décédée | — |
| Service d'origine | `OriginService` | Interne | Toutes | — |
| Source de l'information | `InformationSource` | Interne | Toutes | — |
| Notes internes | `InternalNotes` | Interne | Toutes | — |

L'ordre du tableau est celui de la fiche. Un champ interne n'a aucun repère : il ne peut pas entrer dans un modèle (RG-08).

### B. Composition du texte

- Accords : « admis{e} » donne « admis » ou « admise ». Sans sexe connu, le texte dit « une personne », au féminin.
- Une majuscule est mise au repère qui commence une phrase ; « de » devient « d' » devant une voyelle.
- Une ligne dont tout le contenu a disparu est retirée.
- Une valeur saisie n'est jamais réinterprétée : ses accolades et ses crochets restent du texte.

Un modèle est refusé, à la saisie comme à l'enregistrement, pour : repère inconnu, champ non choisi pour ce type, information facultative hors crochets, crochets mal fermés ou imbriqués, crochets sans repère, numéro de téléphone.

### C. Données

`case_types` (`EstablishmentEntity`, `IVersioned`) : nom (80, unique dans l'établissement sans tenir compte de la casse), famille, origine dans le catalogue (unique dans l'établissement), actif, champs, champs minimaux, motifs de clôture, titre (150) et texte (2 000) du modèle.

Les six types sont créés avec l'établissement, dans le même enregistrement que son acceptation. Un établissement accepté avant cette étape les ajoute par un bouton ; l'opération ne crée que ce qui manque et servira aussi aux futurs types du catalogue.

### D. API

| Méthode | Route | Permission | Réponse |
| --- | --- | --- | --- |
| GET | `/api/admin/case-types` | `Administer` | Types, avec leur texte d'origine, et nombre de types du catalogue absents |
| GET | `/api/admin/case-types/dictionary` | `Administer` | Champs, classe, familles, repères ; motifs de clôture |
| PUT | `/api/admin/case-types/{id}` | `Administer` | — |
| POST | `/api/admin/case-types/preview` | `Administer` | Avis avec une fiche complète, avis avec une fiche minimale, problèmes du modèle |
| POST | `/api/admin/case-types/catalog` | `Administer` | — |

### E. Écrans, web et mobile

- **Réglages → Types de cas** : les types par famille, leur état, leur nombre de champs, « Modifier ».
- **Un type** : nom et état ; champs de la fiche, avec « Obligatoire » et l'étiquette « Interne » ; titre et texte de l'avis, avec un bouton par information à insérer ; motifs de clôture. L'aperçu est à côté sur le web, dessous sur mobile, avec « Fiche complète » ou « Fiche minimale ».
- « Reprendre le texte d'origine » remet le texte du catalogue, sans enregistrer.

## Données personnelles

Aucune. Les exemples de l'aperçu sont fictifs. Le journal écrit les réglages modifiés, mais ni le titre ni le texte du modèle, où un nom pourrait être tapé par erreur.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Champ d'une autre famille | 422 `case_type.field_not_allowed` |
| Champ minimal non choisi, ou aucun champ minimal | 422 `case_type.required_fields_invalid` |
| Modèle incorrect | 422 `case_type.template_invalid` ; l'aperçu liste les problèmes |
| Nom déjà pris | 409 `case_type.name_taken` |
| Type d'un autre établissement | 404 `case_type.not_found` |
| Deux administrateurs en même temps | Le second reçoit 409 `data.concurrent_update` |
| Tous les types désactivés | Permis : l'équipe ne pourra pas ouvrir de dossier, l'écran le dit |

## Tests attendus

- Composition : accords, âge, élision, majuscule, crochets, ligne vide, valeur contenant des accolades, chaque refus.
- Les six modèles du catalogue sont valides et ne laissent aucun trou, fiche complète ou minimale, pour chaque sexe.
- API : permission, isolation, champs refusés, conflit, création à l'acceptation, ajout du catalogue répété sans doublon.
- Interface : insertion d'un repère, retrait d'un champ, envoi.

## Non-objectifs

Création d'un type (T1), saisie d'un dossier, aperçu dans un dossier, en-tête et contact de l'avis (ajoutés par `dossiers-communiques`), type pour les mineurs (D-02 de DA-00).

## Risques et limites connues

- Les textes et les champs proposés doivent être relus par l'établissement pilote, surtout pour les personnes décédées (DA-03 §10).
- Rien n'empêche de taper un nom ou une information médicale dans un modèle. La validation de chaque avis reste le contrôle.
- L'élision ne tient pas compte du « h » muet : « de Henri ».
