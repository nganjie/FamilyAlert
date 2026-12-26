# Glossaire : vocabulaire métier ↔ code

Chaque notion a **un seul nom** dans le code, l'API et la base. Les tables sont données à titre prévisionnel ; la spec de chaque fonctionnalité les confirme.

## Établissements et accès

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Établissement | `Establishment` | `establishments` | Vérifié par le superadmin avant de pouvoir publier |
| Utilisateur | `User` | `users` | Un seul établissement ; désactivable, jamais supprimé |
| Compte | `Account` | `accounts` | Ce qui permet de se connecter ; un `User` ou un superadmin |
| Session | `AccountSession` | `account_sessions` | Une par connexion |
| Lien ou code à usage unique | `AccountToken` | `account_tokens` | Activation, mot de passe, code de connexion |
| Appareil reconnu | `TrustedDevice` | `trusted_devices` | Dispense de code pendant 30 jours |
| Rôle | `Role` | `roles` | Propre à l'établissement, renommable |
| Permission | `Permission` | — | Énumération fixe ; seule chose vérifiée par le code |
| Superadmin | `SuperAdmin` | — | Niveau plateforme, sans établissement |
| Journal des actions | `AuditLogEntry` | `audit_log` | Non modifiable |

## Cas et communiqués

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Type de cas | `CaseType` | `case_types` | Sélection de champs du dictionnaire, modèle, motifs de clôture |
| Famille | `CaseFamily` | — | `Living`, `Deceased` |
| Champ du dictionnaire | `DictionaryField` | — | Liste fixe dans le code, règles dans `CaseDictionary` ; publiable ou interne |
| Dossier, cas | `Case` | `cases` | `Case` s'écrit sans difficulté en C# (`case` est réservé, pas `Case`) |
| Statut du dossier | `CaseStatus` | — | `Open`, `Published`, `UnderVerification`, `Closed`, `Suspended` |
| Informations sur la personne | `PersonInfo` | `person_infos` | Une ligne par dossier |
| Communiqué | `Release` | `releases` | « Avis » dans l'espace public |
| Modèle de communiqué | `CaseType.Title`, `CaseType.Body` | `case_types` | Titre et texte types ; composés par `ReleaseComposer` |
| Repère | `ReleaseToken` | — | `{nom}`, `{age}`… remplacé par une information de la fiche |
| Motif de clôture | `ClosureReason` | — | Liste fixe, dont chaque type choisit une partie |
| Version | `ReleaseVersion` | `release_versions` | Figée à la soumission ; porte le statut et l'empreinte |
| Statut d'une version | `ReleaseStatus` | — | `Draft`, `PendingApproval`, `NeedsCorrection`, `Approved`, `Published`, `Withdrawn` |
| Décision | `Decision` | `decisions` | `Approve` ou `Return` |

Quand une nouvelle version est publiée, la précédente passe à `Withdrawn` avec le motif « remplacée ».

## Diffusion et public

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Canal | `Channel` | `channels` | Page publique, Facebook, e-mail médias, WhatsApp, affichage |
| Diffusion | `Publication` | `publications` | Une version sur un canal |
| Contact média | `MediaContact` | `media_contacts` | |
| Retour | `Feedback` | `feedbacks` | Appel, message, visite ou formulaire public |
| Notification | `Notification` | `notifications` | Jamais de donnée de patient |

## Moteur de correspondance (dernière étape)

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Demande de recherche | `SearchRequest` | `search_requests` | Privée |
| Proposition de correspondance | `MatchProposal` | `match_proposals` | Une piste, jamais une identification |
