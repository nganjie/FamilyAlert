# Mettre FamilyAlert en ligne

Procédure manuelle, sur un serveur Linux. Spec : [`mise-en-ligne`](specs/2026-12-27-mise-en-ligne-design.md). Dans ce document, `avis.example.com` désigne l'adresse du site et `api.example.com` celle de l'API.

```
                               avis.example.com ─▶ 127.0.0.1:5300  web (site)
Visiteur ──HTTPS──▶ Nginx du serveur
                               api.example.com  ─▶ 127.0.0.1:5301  familyalert-api ─▶ conteneur PostgreSQL 16 existant
```

PostgreSQL et Nginx sont déjà sur le serveur ; FamilyAlert ajoute deux conteneurs. Leurs ports ne sont ouverts que sur `127.0.0.1`. Ne jamais ouvrir celui de l'API au dehors : elle croit l'adresse de visiteur que Nginx lui donne.

## Avant toute donnée réelle

- [ ] **Lieu d'hébergement et loi n° 2024/017** vus avec un juriste : la loi est en vigueur et encadre l'hébergement hors du Cameroun, surtout pour des données de santé.
- [ ] Autorisation écrite de l'établissement pilote (DA-03 §9), textes des avis relus.
- [ ] Durée de conservation des dossiers clôturés fixée (O-07). Aujourd'hui, ils ne sont jamais effacés.
- [ ] Demandes de recherche vues avec un juriste (O-12) **avant** de configurer les SMS : c'est ce qui les ouvre au public.
- [ ] Une sauvegarde essayée avec `deploy/test-restore.sh`, et une copie hors du serveur.

## Première installation

Il faut un serveur Linux (2 Go de mémoire au moins, à confirmer à l'usage), deux sous-domaines qui pointent vers lui (site et API), Docker avec Compose 2.20 ou plus, un conteneur PostgreSQL 16, Nginx, Certbot, `age`, et un service d'envoi d'e-mails (SMTP) autorisé à écrire au nom du domaine. Seuls les ports 22, 80 et 443 sont ouverts.

### 1. Récupérer le code

```bash
git clone --branch master https://github.com/nganjie/FamilyAlert.git ~/familyalert
```

```bash
cd ~/familyalert
```

### 2. Créer la base

Il faut le nom du conteneur PostgreSQL, son superutilisateur (`POSTGRES_USER`), une base où il peut se connecter (`POSTGRES_DB`) et son réseau. Les deux commandes suivantes les donnent :

```bash
docker inspect <conteneur-postgres> --format '{{range .Config.Env}}{{println .}}{{end}}' | grep -E '^POSTGRES_(USER|DB)='
```

```bash
docker inspect <conteneur-postgres> --format '{{range $nom, $r := .NetworkSettings.Networks}}{{println $nom}}{{end}}'
```

Si la première n'affiche rien, les deux valeurs sont `postgres`. Choisir le mot de passe de l'utilisateur `familyalert` et le noter pour l'étape suivante :

```bash
FA_DB_PASSWORD=$(openssl rand -hex 32); echo "$FA_DB_PASSWORD"
```

Puis, dans le même terminal :

```bash
docker exec -i <conteneur-postgres> psql -U <superutilisateur> -d <base-existante> -v ON_ERROR_STOP=1 -v password="'$FA_DB_PASSWORD'" < deploy/create-database.sql
```

La réponse attendue est `CREATE ROLE`, `CREATE DATABASE`, `REVOKE`. L'utilisateur créé ne peut faire ni base ni compte, et les autres applications ne peuvent pas se connecter à cette base. Le superutilisateur, lui, y a accès : aucune autre application ne doit l'utiliser.

### 3. Remplir les réglages

```bash
cp deploy/.env.example deploy/.env
```

```bash
chmod 600 deploy/.env
```

Remplir `deploy/.env` : `DB_CONTAINER` et `DB_NETWORK` viennent de l'étape 2, `DB_PASSWORD` est le mot de passe choisi. `JWT_SIGNING_KEY` se crée ainsi :

```bash
openssl rand -hex 32
```

Garder une copie de ce fichier dans un gestionnaire de mots de passe : il n'est pas dans les sauvegardes.

### 4. Donner les adresses

| Adresse | Fichier | Exemple |
| --- | --- | --- |
| Site | `FamilyAlertBackend/src/FamilyAlert.Api/appsettings.Production.json`, `Site:BaseUrl` | `https://avis.example.com` |
| API | `FamilyAlert.Web/src/environments/environment.prod.ts`, `apiBaseUrl` | `https://api.example.com/api` |

L'adresse de l'API est fixée à la construction du site, qui échoue tant que l'exemple n'est pas remplacé. L'API n'accepte les navigateurs que depuis l'adresse du site (CORS), qui sert aussi aux liens des e-mails et des affiches. Après un changement, reconstruire `web` pour l'adresse de l'API, `familyalert-api` pour celle du site.

### 5. Démarrer

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

La première construction prend quelques minutes. Les tables sont créées au démarrage. Les deux conteneurs doivent être `healthy` :

```bash
docker compose -f deploy/docker-compose.yml ps
```

### 6. Domaines et HTTPS

```bash
sudo cp deploy/nginx.conf.example /etc/nginx/sites-available/familyalert
```

Y remplacer `avis.example.com` et `api.example.com`, puis :

```bash
sudo ln -s /etc/nginx/sites-available/familyalert /etc/nginx/sites-enabled/familyalert
```

```bash
sudo nginx -t && sudo systemctl reload nginx
```

```bash
sudo certbot --nginx --redirect -d avis.example.com -d api.example.com
```

Certbot renouvelle ensuite les certificats seul. Vérifier que la réponse contient `"database":true` :

```bash
curl https://api.example.com/api/health
```

Derrière Cloudflare, un certificat d'origine Cloudflare peut remplacer Certbot. Configurer aussi, une seule fois par serveur, `set_real_ip_from` et `real_ip_header CF-Connecting-IP` : sinon tous les visiteurs partagent les mêmes limites.

### 7. Premier superadmin

Depuis le serveur, sans e-mail :

```bash
deploy/superadmin.sh creer <e-mail>
```

La commande demande un mot de passe, sans l'afficher. Se connecter dans les 15 minutes sur `/connexion` : cette connexion ne demande pas de code, et l'appareil est reconnu 30 jours. Sur un autre appareil, ou après 30 jours, un code est envoyé par e-mail ; sans e-mail, relancer la commande.

| Commande | Effet |
| --- | --- |
| `deploy/superadmin.sh creer <e-mail>` | Crée le compte, ou lui donne un nouveau mot de passe et ferme ses sessions |
| `deploy/superadmin.sh liste` | Affiche les comptes |
| `deploy/superadmin.sh desactiver <e-mail>` | Ferme le compte, sauf si c'est le seul actif |

Autre moyen, si les e-mails partent : `SUPER_ADMIN_EMAIL` reçoit au premier démarrage un lien d'activation, valable 72 heures.

Les établissements, eux, ont toujours besoin des e-mails pour activer leurs comptes et recevoir leurs codes.

### 8. SMS (facultatif)

Sans SMS, tout fonctionne sauf « Je cherche un proche », qui reste fermé. Pour l'ouvrir : créer un compte Twilio, y enregistrer le nom d'expéditeur pour le Cameroun (l'enregistrement est exigé pour MTN et peut prendre plusieurs semaines), remplir les trois lignes `SMS_…` et relancer la commande de démarrage. Chaque SMS est facturé par Twilio, qui reçoit le numéro du demandeur.

### 9. Moteurs de recherche

Déclarer le site dans Google Search Console et y donner l'adresse `https://avis.example.com/sitemap.xml`. Un avis fermé sort de cette liste et sa page demande à ne plus être référencée. Pour un retrait urgent, utiliser l'outil « Suppressions » de la console.

## Sauvegardes

La base `familyalert` seule est sauvegardée, chaque nuit, et chiffrée. Le serveur ne peut pas relire ses propres sauvegardes : il n'a que la clé publique.

1. **Sur votre ordinateur**, pas sur le serveur, créer la clé :

   ```bash
   age-keygen -o familyalert-sauvegardes.key
   ```

   Garder ce fichier à deux endroits sûrs. **S'il est perdu, aucune sauvegarde n'est récupérable.** La commande affiche la clé publique (`age1…`).

2. **Copie hors du serveur** : configurer une destination avec `sudo rclone config`, chez un autre hébergeur. Elle suit les mêmes règles de lieu que le serveur.

3. Essayer, avec la clé publique et la destination choisies :

   ```bash
   sudo BACKUP_PUBLIC_KEY=age1… BACKUP_REMOTE=coffre:familyalert deploy/backup.sh
   ```

4. Planifier avec `sudo crontab -e` :

   ```
   17 2 * * * BACKUP_PUBLIC_KEY=age1… BACKUP_REMOTE=coffre:familyalert BACKUP_PING_URL=https://… /home/<utilisateur>/familyalert/deploy/backup.sh >> /var/log/familyalert-backup.log 2>&1
   ```

`BACKUP_PING_URL` est appelée après chaque réussite. Un service de surveillance peut ainsi prévenir quand une sauvegarde manque. Les fichiers sont gardés 30 jours dans `/var/backups/familyalert` : une donnée effacée de l'application disparaît donc des sauvegardes au bout de 30 jours.

### Essayer une sauvegarde

Avant l'ouverture, puis chaque mois, sur l'ordinateur qui garde la clé (Docker et `age` installés, depuis le dépôt) :

```bash
deploy/test-restore.sh <sauvegarde.dump.age> familyalert-sauvegardes.key
```

La sauvegarde est lue dans une base jetable, sans réseau. Le script affiche le nombre d'établissements, de comptes et de dossiers, et la date de la dernière action : vérifier qu'ils sont vraisemblables.

### Restaurer

**Tout ce qui a été saisi depuis la sauvegarde est perdu.** Depuis l'ordinateur qui garde la clé :

```bash
age --decrypt --identity familyalert-sauvegardes.key <sauvegarde.dump.age> | ssh <serveur> 'cd familyalert && deploy/restore.sh --remplacer'
```

L'API est arrêtée pendant l'opération. Si la sauvegarde est abîmée, la base reste telle qu'avant. Après la perte du serveur : refaire l'installation avec les mêmes réglages, puis restaurer.

Une restauration ramène aussi ce qui a été retiré ou effacé depuis : vérifier les avis en ligne et retirer ceux qui ne doivent plus l'être.

## Mettre à jour

Faire d'abord une sauvegarde, puis :

```bash
git pull
```

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

Le service est coupé quelques secondes. Ajouter `web` ou `familyalert-api` à la fin de la commande pour ne reconstruire que l'un des deux ; si les deux ont changé, l'API d'abord. Reconstruire chaque mois même sans nouveauté, pour recevoir les correctifs de sécurité :

```bash
docker compose -f deploy/docker-compose.yml build --pull && docker compose -f deploy/docker-compose.yml up -d
```

### Revenir en arrière

```bash
git checkout <étiquette-précédente>
```

Puis relancer la commande de démarrage. Si la version annulée avait changé la base, restaurer la sauvegarde faite avant la mise à jour.

## Surveiller

- Un service externe qui appelle `https://api.example.com/api/health` toutes les 5 minutes : 200 si tout va bien, 502 ou 503 sinon.
- Les journaux, sans adresse visitée ni donnée de patient :

  ```bash
  docker compose -f deploy/docker-compose.yml logs --tail 100 familyalert-api
  ```

| Symptôme | Piste |
| --- | --- |
| `required variable … is missing` | Une ligne de `deploy/.env` est vide |
| `familyalert-api` redémarre en boucle | Son journal : réglage refusé, base injoignable ou migration en échec |
| `network … declared as external, but could not be found` | `DB_NETWORK` : reprendre la commande de l'étape 2 |
| `password authentication failed` | `DB_PASSWORD` différent du mot de passe donné à l'étape 2 |
| Erreur 502 | `familyalert-api` arrêtée, ou port de Nginx différent de `WEB_PORT` ou `API_PORT` |
| Le site s'affiche mais ne charge rien | Console du navigateur. « CORS » : `Site:BaseUrl` différent de l'adresse affichée, ou API arrêtée (une erreur 502 apparaît aussi comme une erreur CORS). « Content Security Policy » : `web` à reconstruire après un changement d'`environment.prod.ts` |
| La construction de `web` s'arrête sur « Écrire l'adresse de l'API » | Étape 4 |
| `Email not sent (SslHandshakeException)` | Certificat du serveur SMTP refusé, ou port 80 sortant bloqué : la validité du certificat est contrôlée en ligne |
| `Email not sent (ParseException)` | `EMAIL_FROM` ou `SUPER_ADMIN_EMAIL` n'est pas une adresse complète |
| `Email not sent (AuthenticationException)` | `EMAIL_USER_NAME` ou `EMAIL_PASSWORD` |
| Trop de monde bloqué (« Trop de demandes ») | L'API ne voit pas la vraie adresse des visiteurs : en-tête `X-Forwarded-For` de Nginx, ou Cloudflare |
| `SMS not sent (BadRequest)` | Nom d'expéditeur non enregistré, ou numéro refusé : le détail est dans la console Twilio |
