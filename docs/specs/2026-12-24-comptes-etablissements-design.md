# Design — Comptes et établissements

Date : 2026-12-24
Statut : Implémentée
Dépend de : `fondations`
Branche : `feature/comptes-etablissements`
Plan : [`docs/plans/2026-12-24-comptes-etablissements.md`](../plans/2026-12-24-comptes-etablissements.md), qui précise le stockage des sessions

## Objectif

Un établissement de santé **demande son inscription** ; le superadmin la vérifie et l'accepte. L'établissement crée ensuite **ses utilisateurs**, leur donne des **rôles**, et chacun ne voit que ce que ses permissions et son établissement autorisent.

Références : DA-00 §2 et §5, DA-02 §2 et UC-09, DA-03 §3.5 et §9, règles RG-09, RG-10, RG-16, RG-18 et RG-20.

## État actuel

Le socle (`fondations`) filtre déjà les données par établissement et journalise les actions, mais personne ne peut se connecter : `CurrentContext` répond toujours « aucun établissement ». Les espaces `/espace` et `/superadmin` sont des pages provisoires, ouvertes à tous.

## Décisions

Validées par le propriétaire le 2026-12-24.

| # | Question | Décision |
| --- | --- | --- |
| C1 | Inscription d'un établissement | **Formulaire public**, puis décision du superadmin. La demande signée de la direction (D-03 de DA-00) est échangée **hors plateforme** ; le superadmin confirme l'avoir vérifiée. Aucun compte n'existe avant l'acceptation. |
| C2 | Session | **Jeton JWT seul, sans cookie.** Ordinateur partagé, par défaut : déconnexion après **60 minutes** sans activité, et au plus tard après 12 heures. Avec la case « C'est mon appareil personnel » : 7 jours sans activité, 30 jours au maximum. |
| C3 | Code de vérification (O-02) | **Code à 6 chiffres par e-mail**, à la première connexion sur un appareil, pour le superadmin et pour qui peut valider, publier ou administrer. L'appareil est ensuite reconnu 30 jours. |
| C4 | Envoi d'e-mails | **SMTP dès cette étape**, fournisseur au choix par configuration : le code et le mot de passe oublié en dépendent. Les liens d'activation peuvent aussi être **copiés** par l'administrateur, pour les transmettre autrement. |
| C5 | Identifiant de connexion | **Adresse e-mail**, unique sur toute la plateforme. Nom et téléphone obligatoires (DA-02, UC-09). |
| C6 | Création d'un utilisateur | L'administrateur crée le compte et choisit les rôles ; la personne reçoit un **lien d'activation** (72 heures, usage unique) et choisit son mot de passe. L'administrateur ne connaît jamais un mot de passe. |
| C7 | Mot de passe | 10 caractères au minimum, sans règle de composition, refus des plus courants. Verrouillage 15 minutes après 5 échecs. |
| C8 | Stockage des comptes | Tables et services propres au projet, avec le **hachage de mots de passe de Microsoft** (`PasswordHasher`). ASP.NET Core Identity complet n'est pas retenu : il enregistre lui-même en base, hors `IRepository`, du journal et de l'enregistrement unique. |
| C9 | Compte et utilisateur | Deux entités : `Account` (e-mail, mot de passe, sécurité), de niveau plateforme, et `User` (nom, téléphone, rôles), **donnée d'établissement isolée**. Le superadmin est un `Account` sans `User`. La connexion n'exige ainsi aucune lecture entre établissements. |
| C10 | Droits | Relus **en base à chaque requête** : un retrait de rôle, une désactivation ou une suspension prend effet aussitôt. Le jeton ne contient aucun droit. |
| C11 | Accès par défaut | Toute route est **fermée** ; une route publique le déclare explicitement. |
| C12 | Rôles | Les quatre rôles par défaut sont créés à l'acceptation. L'établissement peut les renommer, changer leurs permissions, en créer et en désactiver. |
| C13 | Suspension d'un établissement | Ses utilisateurs ne peuvent plus se connecter et voient pourquoi. Ses données sont conservées. Ses pages publiques seront masquées (`espace-public`). |
| C14 | Premier superadmin | Adresse lue dans la configuration `SuperAdmin:Email`. Au démarrage, si aucun superadmin n'existe, le compte est créé et le lien d'activation envoyé par e-mail. |
| C15 | Apparence | Écrans sobres et accessibles, sans style définitif : `design-system` les habillera ensuite. |

## Périmètre

### A. Données

| Table | Contenu | Isolation |
| --- | --- | --- |
| `establishments` | Nom, type, région, ville, adresse, téléphone et e-mail officiels, statut, motif de la dernière décision, demandeur (nom, téléphone, e-mail) | Entité de plateforme ; un établissement ne lit et ne modifie que le sien |
| `accounts` | E-mail normalisé (unique), mot de passe haché, type (`User`, `SuperAdmin`), établissement (vide pour un superadmin), tampon de sécurité, activation, désactivation, échecs et verrouillage, dernière connexion | Entité de plateforme, lue seulement par les services de compte |
| `users` | Compte (unique), nom, téléphone | Donnée d'établissement |
| `roles` | Nom (unique dans l'établissement, 60 caractères), permissions, actif | Donnée d'établissement |
| `user_roles` | Utilisateur, rôle | Donnée d'établissement |
| `account_tokens` | Compte, usage (`Activation`, `PasswordReset`, `DeviceCode`), empreinte, expiration, utilisation, essais | Lue seulement par les services de compte |
| `trusted_devices` | Compte, empreinte, expiration | Idem |

- Statuts d'un établissement : `Pending`, `Active`, `Rejected`, `Suspended`.
- Types : hôpital public, clinique ou hôpital privé ou confessionnel, centre médical ou centre de santé, morgue rattachée à un établissement de santé (D-01 : les autres morgues sont exclues).
- Région : liste fixe des dix régions du Cameroun, qui servira aux filtres du portail.
- Téléphones au format international, `+237` proposé par défaut.

**Permissions** (énumération fixe) et rôles par défaut, selon DA-02 §2.3 :

| Permission | Publication | Validation | Administration | Consultation |
| --- | --- | --- | --- | --- |
| `ReadCases` | Oui | Oui | — | Oui |
| `ViewCallerContacts` | Oui | Oui | — | — |
| `EditCases` | Oui | — | — | — |
| `SubmitReleases` | Oui | — | — | — |
| `ApproveReleases` | — | Oui | — | — |
| `PublishReleases` | Oui | — | — | — |
| `WithdrawPublications` | Oui | — | — | — |
| `RecordFeedback` | Oui | — | — | — |
| `ReviewMatches` | Oui | — | — | — |
| `CloseCases` | Oui | — | — | — |
| `Administer` | — | — | Oui | — |

Toutes les permissions sont définies ici ; seule `Administer` est utilisée par cette étape. Une permission sur les dossiers entraîne toujours `ReadCases`.

### B. Services

| Service | Rôle |
| --- | --- |
| `EstablishmentRegistrationService` | Demande publique d'inscription |
| `EstablishmentReviewService` | Superadmin : liste, acceptation, refus, suspension, réactivation |
| `EstablishmentProfileService` | L'établissement consulte et corrige ses coordonnées. Nom et type sont modifiables seulement par le superadmin, car ils ont été vérifiés |
| `AuthService` | Connexion, code, renouvellement, déconnexion |
| `AccountTokenService` | Liens et codes : création, vérification, usage unique |
| `PasswordService` | Activation, mot de passe oublié, changement |
| `UserService` / `RoleService` | Gestion des utilisateurs et des rôles |
| `CurrentUserService` | Utilisateur connecté, permissions ; alimente `ICurrentContext` |
| `IEmailSender` | Envoi SMTP ; faux dans les tests, écriture dans la console en développement |

**Ajustements du socle :**

- `ActorType` reçoit `SuperAdmin`.
- Le journal reçoit les actions `SignedIn`, `SignInFailed`, `SignedOut`. Les champs techniques (échecs, dernière connexion) en sont exclus.
- Une action du superadmin sur un établissement est rattachée à cet établissement dans le journal.
- À l'acceptation, le superadmin crée des données **dans** un établissement qui n'est pas le sien. Un mécanisme dédié, limité à `EstablishmentReviewService` et contrôlé par `ArchitectureTests`, fixe l'établissement en cours pour cette seule opération.

### C. Contrôleurs

| Méthode | Route | Accès |
| --- | --- | --- |
| POST | `/api/public/establishment-requests` | public, limité |
| POST | `/api/auth/login` | public, limité |
| POST | `/api/auth/verify-device` | public, limité |
| POST | `/api/auth/activate` | public, limité |
| POST | `/api/auth/forgot-password`, `/api/auth/reset-password` | public, limité |
| POST | `/api/auth/refresh`, `/api/auth/logout` | connecté |
| GET, PUT | `/api/me` | connecté ; nom et téléphone modifiables |
| PUT | `/api/me/password` | connecté |
| GET, PUT | `/api/admin/establishment` | `Administer` |
| GET, POST | `/api/admin/users` | `Administer` |
| PUT | `/api/admin/users/{id}`, `/{id}/roles`, `/{id}/disabled` | `Administer` |
| POST | `/api/admin/users/{id}/activation-link` | `Administer` ; annule le lien précédent |
| GET, POST | `/api/admin/roles` | `Administer` |
| PUT | `/api/admin/roles/{id}` | `Administer` |
| GET | `/api/super-admin/establishments`, `/{id}` | superadmin |
| POST | `/api/super-admin/establishments/{id}/approve`, `/reject`, `/suspend`, `/reactivate` | superadmin ; motif obligatoire pour refuser et suspendre |
| PUT | `/api/super-admin/establishments/{id}` | superadmin ; nom et type |

`/api/me` renvoie l'utilisateur, son établissement et ses permissions : c'est ce que lit l'interface pour afficher ou masquer.

### D. Frontend

| Écran | Adresse | Contenu |
| --- | --- | --- |
| Inscrire un établissement | `/inscrire-un-etablissement` | Formulaire court, puis explication de la suite |
| Connexion | `/connexion` | E-mail, mot de passe, « C'est mon appareil personnel » ; puis le code si nécessaire |
| Activation, nouveau mot de passe | `/activation`, `/nouveau-mot-de-passe` | Choix du mot de passe |
| Mot de passe oublié | `/mot-de-passe-oublie` | Même message que l'adresse existe ou non |
| Mon compte | `/espace/mon-compte` | Coordonnées, mot de passe, déconnexion |
| Réglages (E7) | `/espace/reglages` | Établissement, utilisateurs, rôles |
| Établissements (S1) | `/superadmin/etablissements` | Demandes à examiner d'abord, puis actifs, suspendus, refusés |

- Gardes de route par connexion, permission et type de compte ; intercepteur pour le jeton ; retour à la page demandée après reconnexion.
- Jeton gardé dans `sessionStorage`, ou dans `localStorage` pour un appareil personnel.
- Le jeton d'un lien reçu par e-mail est placé après `#` dans l'adresse : il n'atteint pas les journaux du serveur.
- Avertissement 2 minutes avant une déconnexion pour inactivité.

## Données personnelles

| Donnée | Qui la voit | Conservation |
| --- | --- | --- |
| Nom, téléphone, e-mail d'un utilisateur | Lui-même et les administrateurs de son établissement | Tant que l'établissement existe : un compte est désactivé, jamais supprimé (DA-03 §2) |
| Coordonnées du demandeur d'une inscription | Superadmin | Effacées en cas de refus ; reprises dans le premier compte en cas d'acceptation |
| Appareils reconnus | Personne ; seule une empreinte est stockée | 30 jours |

Journalisés, sans les valeurs personnelles : connexions réussies et refusées sur un compte existant, déconnexions, changements de mot de passe, création et désactivation de comptes, changements de rôles et de permissions, décisions du superadmin. Aucun jeton, code ou mot de passe n'apparaît dans le journal ni dans les logs.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Mauvais e-mail ou mot de passe | 401 `auth.invalid_credentials`, même réponse et durée comparable dans les deux cas |
| Compte verrouillé | Même réponse 401, pour ne pas révéler que le compte existe ; l'écran rappelle qu'il faut attendre 15 minutes après plusieurs essais |
| Compte désactivé ou établissement suspendu | 403 `auth.account_disabled` ou `auth.establishment_suspended`, seulement si le mot de passe est juste |
| Désactivation pendant une session | Requête suivante refusée en 401 |
| Code faux 5 fois ou expiré | Code annulé, un nouveau peut être demandé |
| Lien expiré ou déjà utilisé | 422 `account.link_invalid`, avec la marche à suivre |
| E-mail déjà pris | 409 `account.email_unavailable`, sans dire par quel établissement |
| E-mail mal saisi à la création | Corrigeable par l'administrateur tant que le compte n'est pas activé |
| Retrait du dernier administrateur actif, par désactivation, changement de rôle ou de permission | 409 `user.last_administrator` |
| Deux administrateurs se retirent mutuellement leurs droits au même moment | Un seul réussit, l'autre reçoit 409 : il reste toujours un administrateur |
| Se désactiver soi-même | 409 `user.cannot_disable_self` |
| Rôle désactivé | Ne donne plus aucune permission ; reste visible chez ses utilisateurs |
| Identifiant d'un utilisateur ou d'un rôle d'un autre établissement | 404 |
| Deux superadmins décident en même temps | La première décision fait foi, l'autre reçoit 409 |
| Envoi d'e-mail en échec | L'opération est conservée et l'écran propose de renvoyer ou de copier le lien |
| SMTP ou clé de signature absents en production | L'API refuse de démarrer, avec un message explicite |

**Limitation des envois**, par adresse IP : inscription 5 par heure, authentification 30 par minute. La seconde reste large, car tout un hôpital peut partager une même adresse. Le formulaire d'inscription contient aussi un champ piège contre les robots.

## Tests attendus

- **Accès par défaut** : un test parcourt toutes les routes de l'API ; chacune exige une connexion, sauf celles d'une liste fermée.
- **Isolation** : un administrateur de A ne peut ni lister, ni lire, ni modifier un utilisateur ou un rôle de B, ni attribuer à son utilisateur un rôle de B.
- **Superadmin** : ne lit aucune donnée d'établissement isolée ; un utilisateur n'accède à aucune route superadmin, et inversement.
- **Permissions** : chaque route `/api/admin` refusée sans `Administer` ; effet immédiat d'un changement de rôle.
- **Connexion** : succès, échec, verrouillage, code, appareil reconnu, inactivité, durée maximale, déconnexion, jeton falsifié ou signé avec une autre clé.
- **Liens** : expiration, usage unique, remplacement par un nouveau, aucune valeur en clair en base.
- **Dernier administrateur** : les trois façons de le retirer, et le cas simultané.
- **Inscription** : acceptation complète (établissement actif, quatre rôles, premier administrateur) ou rien du tout ; refus et effacement des coordonnées.
- **Journal** : chaque action listée y figure, sans valeur personnelle ni secret.
- **Frontend** : gardes, intercepteur, inactivité, formulaires et erreurs ; vérification à 360 et 1280 px.

## Non-objectifs

- Réglage de l'auto-validation (D-04) et validation à deux niveaux : `validation`.
- Logo et en-tête de l'établissement : `dossiers-communiques`, avec le stockage des fichiers.
- Consultation du journal et statistiques : `pilotage`.
- SMS, double authentification par application, connexion par Google ou Facebook.
- Accès d'assistance du superadmin au contenu d'un établissement (RP-D7) : aucun accès n'est prévu à ce stade.
- Gestion des superadmins à l'écran : le premier vient de la configuration, ou d'une commande du serveur (P-22).

## Risques et limites connues

- **E-mail indispensable** : un utilisateur sans adresse e-mail personnelle ne peut pas avoir de compte. À confirmer avec l'établissement pilote.
- **Sans cookie**, un script malveillant exécuté dans la page pourrait lire le jeton. La vérification du tampon de sécurité à chaque requête permet de le couper ; une politique de sécurité du contenu sera ajoutée à `mise-en-ligne`.
- **Un administrateur peut s'attribuer tous les rôles**, ou créer un second compte pour valider ses propres communiqués. Rien ne l'empêche techniquement ; le journal en garde la trace.
- **Verrouillage** : un tiers qui connaît une adresse peut bloquer un compte 15 minutes. Limite acceptée.
