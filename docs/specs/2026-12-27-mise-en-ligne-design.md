# Design — Mise en ligne

Date : 2026-12-27
Statut : Implémentée
Branche : `feature/mise-en-ligne`
Plan : `docs/plans/2026-12-27-mise-en-ligne.md`

## Objectif

Donner au propriétaire tout ce qu'il faut pour installer FamilyAlert sur un serveur, en HTTPS, le mettre à jour, le sauvegarder et prouver qu'une sauvegarde se restaure (DA-03 §9). Le serveur, le nom de domaine et les secrets restent entre ses mains : rien n'est déployé par le dépôt.

## État actuel

L'API refuse déjà de démarrer si un réglage manque. Il n'existe ni image, ni configuration de serveur, ni sauvegarde, ni envoi de SMS (`UnavailableSmsSender`).

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| L1 | Forme | Docker Compose, deux conteneurs : `web` (Nginx, site compilé) et `familyalert-api`. Base et utilisateur réservés dans le conteneur PostgreSQL 16 existant (P-20, qui remplace un conteneur propre à FamilyAlert) | validée |
| L2 | Adresses | Deux sous-domaines, site et API (P-21, qui remplace un domaine unique). L'adresse de l'API est dans `environment.prod.ts` ; l'API n'accepte que l'origine `Site:BaseUrl` | validée |
| L3 | HTTPS | Terminé par le Nginx du serveur, avec Let's Encrypt. Les conteneurs n'écoutent que sur `127.0.0.1` | validée |
| L4 | Migrations | Appliquées au démarrage de l'API si `Database:MigrateOnStartup` vaut `true` ; une erreur empêche le démarrage | validée |
| L5 | Compte de base | L'API utilise un compte qui n'est pas superutilisateur | validée |
| L6 | Sauvegardes | Chaque jour, chiffrées avec `age`. Le serveur n'a que la clé publique ; la clé privée est gardée ailleurs. 30 jours conservés, copie hors du serveur avec `rclone` | validée |
| L7 | Restauration | Un script essaie une sauvegarde dans une base jetable ; un autre remplace la base en une seule transaction | validée |
| L8 | Adresse des visiteurs | Le Nginx du serveur remplace `X-Forwarded-For` par une seule adresse. L'API ne croit cet en-tête que parce que son port n'est ouvert que sur `127.0.0.1` | validée |
| L9 | En-têtes de sécurité | Posés par `web` : politique de contenu sans script intégré, HSTS, interdiction d'affichage dans un cadre. Les styles intégrés restent permis : Angular en ajoute | validée |
| L10 | Journaux | Aucune trace des visites : une adresse peut contenir un nom recherché ou un code de suivi | validée |
| L11 | Moteurs de recherche | `/sitemap.xml` liste les avis en ligne ; un avis fermé en sort. `X-Robots-Tag: noindex` sur les espaces privés et le suivi d'une demande | validée |
| L12 | SMS | Envoi par Twilio, inactif sans configuration. Le contrat et le choix final restent au propriétaire (O-11) ; un autre fournisseur ne demande qu'une autre classe `ISmsSender` | validée |

## Périmètre

### A. API

- `Database:MigrateOnStartup`, section `Sms`, `GET /api/public/sitemap.xml`.
- Une configuration SMS incomplète empêche le démarrage ; absente, elle laisse les demandes de recherche fermées.

### B. Site

- Aucun script intégré dans `index.html`, contrôlé par `scripts/verify.sh`.

### C. `deploy/`

- Images, `docker-compose.yml`, création de la base, modèle de `.env`, exemple Nginx, `backup.sh`, `test-restore.sh`, `restore.sh`.

### D. `docs/DEPLOIEMENT.md`

- Installation, mise à jour, retour en arrière, sauvegardes, restauration, pannes, et liste à remplir avant toute donnée réelle.

## Données personnelles

- La base, les sauvegardes et les secrets restent sur le serveur, hors du dépôt.
- Une donnée effacée subsiste au plus 30 jours dans les sauvegardes.
- Avec Twilio, le numéro du demandeur et le texte du SMS sortent du serveur. Le texte ne dit rien de la personne recherchée.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Migration en échec | L'API s'arrête avec l'erreur ; Nginx répond 502 à sa place |
| Secret absent de `.env` | `docker compose` refuse de démarrer et nomme la variable |
| Conteneur `familyalert-api` recréé | `web` le retrouve sans redémarrer |
| Sauvegarde interrompue | Aucun fichier incomplet n'est gardé ; les anciennes restent |
| Sauvegarde illisible à la restauration | La base reste telle qu'avant |
| `X-Forwarded-For` inventé par un visiteur | Remplacé par le Nginx du serveur |

## Tests attendus

- API : migration au démarrage sur une base vide ; plan du site limité aux avis visibles ; envoi Twilio (requête exacte, refus, panne, aucune donnée au journal) ; configuration SMS incomplète.
- Sur de vrais conteneurs : installation neuve, parcours dans un navigateur avec la politique de contenu, limite par adresse, sauvegarde, essai, restauration, sauvegarde abîmée.

## Non-objectifs

- Louer un serveur, acheter un domaine, déployer, fusionner dans `master`.
- Effacement automatique des dossiers clôturés : la durée est à fixer (O-07), puis fonctionnalité `conservation`.
- Plusieurs serveurs, déploiement sans coupure, déploiement automatique.

## Risques et limites connues

- **Hébergement hors du Cameroun** : la loi n° 2024/017 l'encadre, avec une autorisation d'après les sources consultées. À vérifier par un juriste avant de choisir le serveur.
- Le conteneur PostgreSQL est partagé : sa panne ou la fuite de son superutilisateur touche toutes les applications du serveur.
- Une mise à jour coupe le service quelques secondes.
- La perte de la clé privée rend toutes les sauvegardes illisibles.
