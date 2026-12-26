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
| Journal des actions | `AuditLogEntry` | `audit_log` | Non modifiable. À l'écran, rangé par sujet (`JournalTopic`) |

## Cas et communiqués

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Type de cas | `CaseType` | `case_types` | Sélection de champs du dictionnaire, modèle, motifs de clôture |
| Famille | `CaseFamily` | — | `Living`, `Deceased` |
| Champ du dictionnaire | `DictionaryField` | — | Liste fixe dans le code, règles dans `CaseDictionary` ; publiable ou interne |
| Dossier, cas | `Case` | `cases` | Porte la fiche de la personne et le brouillon de l'avis. `Case` s'écrit sans difficulté en C# (`case` est réservé, pas `Case`) |
| Référence d'un dossier | `CaseReference` | `case_counters` | `HL-2026-0142` ; le dernier numéro par établissement et par année est dans `CaseCounter` |
| État du dossier | `CaseStage` | `cases` | Actif, suspendu ou clôturé. Ouvert, diffusé ou en vérification se déduisent de l'avis et des retours |
| Événement du dossier | `CaseEvent` | `case_events` | Suspension, reprise, clôture ou réouverture |
| Fiche, informations sur la personne | `PersonInfoDto` | `cases` | Une colonne par champ du dictionnaire |
| Communiqué | `ReleaseContent` | `release_versions` | « Avis » à l'écran. Texte, référence et contact officiel |
| Texte ajusté | `AdjustedText` | `cases` | Texte écrit à la main, qui ne suit plus la fiche |
| Problème d'une fiche | `CaseProblem` | — | Ce qui empêche l'envoi pour validation |
| Modèle de communiqué | `CaseType.Title`, `CaseType.Body` | `case_types` | Titre et texte types ; composés par `ReleaseComposer` |
| Repère | `ReleaseToken` | — | `{nom}`, `{age}`… remplacé par une information de la fiche |
| Motif de clôture | `ClosureReason` | — | Liste fixe, dont chaque type choisit une partie |
| Version | `ReleaseVersion` | `release_versions` | Avis figé à l'envoi ; porte le statut et l'empreinte |
| Statut d'une version | `ReleaseStatus` | — | `Draft`, `PendingApproval`, `NeedsCorrection`, `Approved`, `Published`, `Withdrawn` (retirée après publication), `Recalled` (reprise pour être modifiée avant sa publication ; une approbation est alors annulée) |
| Décision | `Decision` | `release_versions` | Approbation ou retour : date, personne, motif (`CorrectionReason`) et commentaire, portés par la version |

Quand une nouvelle version est publiée, la précédente passe à `Withdrawn` avec le motif « remplacée ».

## Diffusion et public

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Canal | `Channel` | — | `Poster` (affiche), `Whatsapp`, `Media` (e-mail à un média). La page publique n'en est pas un : elle est toujours active |
| Diffusion | `Publication` | `publications` | Une version sur un canal. La page publique n'en a pas besoin : sa publication est portée par la version. État d'envoi et de retrait : `DeliveryState` |
| Média | `MediaContact` | `media_contacts` | Radio, journal ou site à qui l'établissement envoie ses avis |
| Adresse publique | `PublicCode` | `cases.public_code` | Fin de l'adresse d'un avis ; ne change jamais |
| Motif de retrait | `WithdrawalReason` | `release_versions.withdrawal_reason` | Pourquoi un avis n'est plus en ligne ; interne |
| Avis public | `PublicReleaseDto` | — | Ce que le public voit d'une version en ligne |
| Contact média | `MediaContact` | `media_contacts` | |
| Retour | `Feedback` | `feedbacks` | Appel, message, visite ou formulaire public |
| Compteur de page | `PageCounter` | `page_counters` | Consultations ou partages d'un avis en un jour. Rien sur le visiteur |
| Résultats | `StatisticsDto` | — | Chiffres de l'établissement sur une période, sans nom |
| Avis sans nouvelle | `Quiet` | `establishments.quiet_days` | En ligne sans retour ni action depuis ce délai. « Toujours d'actualité » : `cases.checked_at` |
| Notification | `Notification` | `notifications` | Un e-mail à une personne. Jamais de donnée de patient |

## Moteur de correspondance

| Terme | Code | Table | Remarques |
| --- | --- | --- | --- |
| Demande de recherche | `SearchRequest` | `search_requests` | Privée. Référence `DR-2026-0001` ; `SearchCounter` garde le dernier numéro |
| Personne recherchée | `SearchedPersonDto` | `search_requests` | Description donnée par la famille |
| Demandeur | `Requester…` | `search_requests` | Personne qui a fait la demande |
| Suivi | `TrackingCode`, `SearchToken` | `search_tokens` | Adresse reçue par SMS ; codes et sessions |
| Signalement | `SearchReport` | `search_reports` | Par un établissement, ou automatique |
| Proposition de correspondance | `MatchProposal` | `match_proposals` | « Piste » à l'écran, jamais une identification |
| Critère | `MatchCriterion` | `match_proposals.criteria` | Une information comparée, avec ses points |
| Réglages du moteur | `MatchingSettings` | `matching_settings` | Seuil, pistes par analyse, jours d'analyse |
