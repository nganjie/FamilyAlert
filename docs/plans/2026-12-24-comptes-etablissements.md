# Comptes et établissements — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Statut :** implémenté.
**Objectif :** un établissement s'inscrit, le superadmin l'accepte, et ses utilisateurs se connectent avec des droits propres à leur établissement.
**Spec :** [`docs/specs/2026-12-24-comptes-etablissements-design.md`](../specs/2026-12-24-comptes-etablissements-design.md)
**Branche :** `feature/comptes-etablissements`, créée depuis `develop` **après la fusion de `feature/fondations`**.

## Précisions apportées à la spec

1. **Sessions en base** : une table `account_sessions` remplace le tampon de sécurité, et le jeton JWT porte l'identifiant de la session. Avec un tampon, se déconnecter de l'ordinateur du bureau fermerait aussi le téléphone. Ici, « Se déconnecter » ferme l'appareil utilisé ; un changement de mot de passe ou une désactivation ferme toutes les sessions.
2. **Mots de passe courants** : les listes usuelles contiennent surtout des mots de passe de moins de 10 caractères, déjà refusés. La liste embarquée est donc tirée des 100 000 plus courants, en gardant ceux de 10 caractères et plus.
3. **Même identifiant** pour un `Account` et son `User` (relation un à un). Le journal désigne ainsi l'auteur de la même façon pour un utilisateur et un superadmin.
4. **Dernier administrateur** : tout changement de droits incrémente `Establishment.RightsRevision`, protégé par le jeton de version. Deux changements simultanés ne peuvent pas réussir tous les deux.
5. **Codes à 6 chiffres** : stockés par HMAC avec une clé du serveur. Une simple empreinte de 6 chiffres se retrouve en un instant.
6. **Mot de passe oublié** : l'e-mail part en tâche de fond, sinon le temps de réponse révélerait qu'une adresse existe. Une demande perdue lors d'un redémarrage se refait ; les autres e-mails partent pendant la requête, pour pouvoir signaler un échec.

## Écarts constatés à l'implémentation

1. **Tests écrits après le code**, et non avant. En contrepartie, six protections ont été retirées volontairement une par une ; chaque retrait a fait échouer au moins un test.
2. **Commits regroupés** : deux pour le backend et un pour le frontend, au lieu d'un par tâche.
3. **Services réunis** : `SessionService` crée aussi le jeton JWT (pas de `TokenService`). Options et attributs d'accès sont regroupés dans `AccountOptions.cs` et `AccessAttributes.cs`.
4. **`Microsoft.Extensions.Identity.Core`** n'est pas ajouté : `PasswordHasher` est déjà fourni par ASP.NET Core.
5. **Heure de l'appareil** : la session renvoie aussi l'heure du serveur (`issued_at`), pour ne pas déconnecter un téléphone mal réglé.
6. **Limitation par adresse IP** : derrière un serveur intermédiaire, toutes les requêtes auraient la même adresse. À régler dans `mise-en-ligne` (`ForwardedHeaders`).

## Contraintes globales

- Conventions de `docs/`. Versions NuGet dans `Directory.Packages.props` seulement.
- Nouveaux packages : `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16, `Microsoft.Extensions.Identity.Core` 10.0.16, `MailKit` 5.2.0, avec leurs dépendances transitives contrôlées (`dotnet list package --vulnerable --include-transitive`).
- Aucun mot de passe, jeton, code ou lien dans les logs, hors environnement de développement.
- Un commit par tâche, qui compile et dont les tests passent. Chaque test est vu échouer avant l'implémentation.

---

## Partie 1 : backend

### Tâche 1 : Ajustements du socle

**Fichiers — modifier :** `AuditTrail.cs`, `AuditLogEntry.cs`, `ActorType.cs`, `FamilyAlertDataContext.cs`, `AuditConfigurationExtensions.cs`, `AuditLogTests.cs`. **Créer :** `Data/IBelongsToEstablishment.cs`, `Repositories/IEstablishmentScope.cs`.

- [x] `ActorType.SuperAdmin` ; actions `SignedIn`, `SignInFailed`, `SignedOut`, `PasswordChanged`.
- [x] `HasNoAudit()` exclut un champ technique ; un changement qui ne touche que de tels champs n'écrit aucune ligne.
- [x] `IBelongsToEstablishment` rattache au bon établissement les lignes du journal d'entités de plateforme (`Establishment`, `Account`).
- [x] `IEstablishmentScope.RunAsync(establishmentId, work)` fixe l'établissement en cours pour un bloc, puis le rétablit même en cas d'erreur.
- [x] Tests : ligne rattachée à l'établissement visé, champ exclu, établissement rétabli après une exception, appelants de `IEstablishmentScope` limités par `ArchitectureTests`.
- [x] Commit `feat(comptes): prépare le journal et le contexte`.

### Tâche 2 : Entités et migration

**Fichiers — créer dans `Entities` :** `Data/{Establishment,Account,AccountSession,AccountToken,TrustedDevice,User,Role,UserRole}.cs`, leurs configurations, `Migrations/…_AddAccountsAndEstablishments.cs`. **Dans `Models` :** `Permission.cs`, `EstablishmentType.cs`, `EstablishmentStatus.cs`, `Region.cs`.

- [x] Index uniques : e-mail normalisé, `(establishment_id, name)` d'un rôle sans tenir compte de la casse, empreinte d'un jeton et d'un appareil.
- [x] `Role.Permissions` en `text[]` ; `Permissions.Normalize` ajoute `ReadCases` à toute permission sur les dossiers.
- [x] Contraintes en base : un `Account` de type `User` a un établissement, un `SuperAdmin` n'en a pas.
- [x] Champs personnels sans valeur dans le journal ; valeurs autorisées pour le statut, les permissions et le nom d'un rôle.
- [x] `ArchitectureTests` : `Account`, `AccountSession`, `AccountToken` et `TrustedDevice` ne sont interrogés que par les services de compte. `UserService` atteint un compte seulement à travers son `User`, qui est filtré.
- [x] Tests d'isolation sur `User`, `Role`, `UserRole`. Commit `feat(comptes): ajoute les entités et la migration`.

### Tâche 3 : Mots de passe, jetons et e-mails

**Fichiers — créer :** `Services/{PasswordPolicy,AccountTokenService,TokenService,SmtpEmailSender,ConsoleEmailSender}.cs`, leurs interfaces, `Extensions/{JwtOptions,EmailOptions,SiteOptions}.cs`, `Resources/common-passwords.txt`, `Tests/Fixtures/FakeEmailSender.cs`.

- [x] `PasswordPolicy` : 10 à 128 caractères, refus des courants, de l'e-mail et du nom de l'utilisateur.
- [x] `AccountTokenService` : liens de 32 octets aléatoires (activation 72 h, mot de passe 1 h), codes à 6 chiffres (10 minutes, 5 essais). Créer un jeton annule le précédent du même usage.
- [x] `TokenService` : JWT HMAC-SHA256 avec `sub`, `sid`, expiration ; rien d'autre.
- [x] `ConsoleEmailSender` enregistré en développement seulement. Hors développement, clé de signature de 32 octets et SMTP obligatoires au démarrage.
- [x] Tests : expiration, usage unique, essais, remplacement, valeur absente en clair de la base, configuration incomplète refusée.
- [x] Commit `feat(comptes): gère les mots de passe, les liens et les e-mails`.

### Tâche 4 : Session et accès par défaut

**Fichiers — créer :** `Services/{SessionService,CurrentUserService}.cs`, `Extensions/{AuthenticationExtensions,RequirePermissionAttribute,RateLimitingExtensions}.cs`, `Tests/Controllers/AccessTests.cs`. **Supprimer :** `Services/CurrentContext.cs`.

- [x] À chaque requête : session non révoquée et non expirée, compte actif, établissement `Active`, puis lecture des permissions des rôles actifs. L'établissement en cours vient de la base, jamais du client.
- [x] Durées de C2 : 60 minutes sans activité et 12 heures au plus, ou 7 et 30 jours. Le renouvellement n'étend jamais au-delà du maximum.
- [x] Politique par défaut : utilisateur connecté exigé. Politiques `[RequirePermission(...)]` et superadmin.
- [x] Limitation : 5 inscriptions par heure et 30 appels d'authentification par minute, par adresse IP ; réponse 429 au format commun.
- [x] `AccessTests` parcourt toutes les routes : liste fermée de routes publiques, 401 ailleurs ; utilisateur refusé côté superadmin, et inversement.
- [x] Commit `feat(comptes): ferme les routes par défaut et ouvre des sessions`.

### Tâche 5 : Connexion et mots de passe

**Fichiers — créer :** `Services/{AuthService,PasswordService}.cs`, `Services/PasswordResetWorker.cs`, `Controllers/{AuthController,MeController}.cs`, tests de contrôleurs.

- [x] Connexion : jeton de session, ou `code_required` avec l'identifiant du défi. Un e-mail inconnu déclenche quand même un calcul de hachage.
- [x] Code exigé selon C3 si l'appareil n'est pas reconnu ; l'appareil reçoit alors un jeton valable 30 jours.
- [x] Verrouillage après 5 échecs, remis à zéro par une connexion réussie. Même réponse 401 pour un compte verrouillé.
- [x] Activation, mot de passe oublié, changement : toutes les autres sessions et tous les appareils reconnus sont révoqués.
- [x] Désactivation et suspension signalées seulement si le mot de passe est juste.
- [x] Tests de la rubrique « Connexion » de la spec, avec `FakeTimeProvider`. Commit `feat(comptes): connecte les utilisateurs`.

### Tâche 6 : Établissements et superadmin

**Fichiers — créer :** `Services/{EstablishmentRegistrationService,EstablishmentReviewService,EstablishmentProfileService,SuperAdminSeeder}.cs`, `Controllers/{PublicEstablishmentRequestsController,SuperAdminEstablishmentsController,AdminEstablishmentController}.cs`, tests.

- [x] Inscription : champ piège rempli, réponse identique à un succès et rien d'enregistré.
- [x] Acceptation en un seul enregistrement : statut, quatre rôles, premier compte administrateur. E-mail déjà pris : 409 et aucun changement.
- [x] Refus : motif obligatoire, coordonnées du demandeur effacées après l'envoi de la réponse. Si l'envoi échoue, elles sont effacées quand même et le superadmin en est averti.
- [x] Suspension : effet dès la requête suivante. Réactivation possible.
- [x] `SuperAdminSeeder` : crée le premier compte, ou renvoie un lien si le précédent a expiré sans être utilisé.
- [x] Commit `feat(comptes): inscrit et valide les établissements`.

### Tâche 7 : Utilisateurs et rôles

**Fichiers — créer :** `Services/{UserService,RoleService}.cs`, `Entities/Extensions/UserExtensions.cs`, `Controllers/{AdminUsersController,AdminRolesController}.cs`, tests.

- [x] Liste paginée, recherche par nom ou e-mail, filtre par rôle et par état (à activer, actif, désactivé).
- [x] Création, coordonnées, rôles, désactivation, nouveau lien. Le lien est renvoyé à l'administrateur une seule fois, pour être copié.
- [x] Rôles : création, nom, permissions, activation.
- [x] Dernier administrateur : un administrateur compte seulement s'il est activé, non désactivé, et tient un rôle actif avec `Administer`.
- [x] Tests : isolation, les trois façons de retirer le dernier administrateur, deux retraits simultanés sur deux connexions réelles.
- [x] `has-pending-model-changes` : aucun changement. Commit `feat(comptes): gère les utilisateurs et les rôles`.

---

## Partie 2 : frontend

### Tâche 8 : Session côté navigateur

**Fichiers — créer dans `core/auth/` :** `auth-service.ts`, `auth-interceptor.ts`, `auth-guards.ts`, `inactivity-service.ts`, `models.ts` et leurs tests.

- [x] Jeton dans `sessionStorage`, ou `localStorage` pour un appareil personnel ; session rétablie au démarrage par `/api/me`.
- [x] Renouvellement seulement s'il y a eu une activité ; avertissement 2 minutes avant la fin ; déconnexion propagée aux autres onglets.
- [x] 401 : retour à la connexion en gardant la page demandée, limitée à une adresse interne.
- [x] Commit `feat(comptes): garde la session dans le navigateur`.

### Tâche 9 : Écrans publics de compte

**Fichiers — créer :** `account/` (module chargé à la demande) : connexion et code, activation, mot de passe oublié, nouveau mot de passe ; `public/pages/establishment-request/`.

- [x] Le jeton placé après `#` est lu, puis retiré de l'adresse affichée.
- [x] Erreurs sous les champs, bouton afficher le mot de passe, saisie du code avec clavier numérique.
- [x] Commit `feat(comptes): ajoute les écrans de connexion et d'inscription`.

### Tâche 10 : Espace établissement et superadmin

**Fichiers — créer :** `workspace/pages/{account,settings}/`, `super-admin/pages/establishments/`, menus des deux espaces.

- [x] Réglages : établissement, utilisateurs, rôles. Permissions décrites en langage courant, jamais par leur nom technique.
- [x] Superadmin : demandes à examiner d'abord ; case « J'ai vérifié la demande signée » obligatoire pour accepter.
- [x] Confirmation pour désactiver, refuser et suspendre.
- [x] Commit `feat(comptes): ajoute les réglages et la validation des établissements`.

### Tâche 11 : Documentation et vérification finale

- [x] `README.md` : secrets locaux (`Jwt:SigningKey`, `SuperAdmin:Email`), première connexion.
- [x] `ARCHITECTURE.md` : accès par défaut, `IEstablishmentScope`, session ; `DATABASE.md` : `HasNoAudit` ; `GLOSSARY.md` : `Account`, `AccountSession`.
- [x] `docs/produit/decisions.md` : O-02 tranché.
- [x] Parcours réel dans un navigateur, à 360 et 1280 px : inscription, acceptation, activation, création d'un collègue, connexion avec code, retrait d'un rôle, suspension.
- [x] Recherche de secrets dans les fichiers ajoutés ; packages sans vulnérabilité connue.
- [x] `scripts/verify.sh` sans erreur. Spec passée à `Implémentée`, écarts notés en tête de ce plan.
- [x] Pull request vers `develop`. La fusion est faite par le propriétaire.
