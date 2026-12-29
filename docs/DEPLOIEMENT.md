# Mettre FamilyAlert en ligne

Procédure manuelle, sur un serveur Linux. Spec : [`mise-en-ligne`](specs/2026-12-27-mise-en-ligne-design.md). Dans ce document, `avis.example.com` désigne le domaine choisi.

```
Visiteur ──HTTPS──▶ Nginx du serveur ──▶ 127.0.0.1:5300  web (site, relais de /api)
                                                          └─▶ api ─▶ db (PostgreSQL 16)
```

`api` et `db` ne sont joignables que par les autres conteneurs. Ne jamais publier leur port : l'API croit l'adresse de visiteur que `web` lui donne.

## Avant toute donnée réelle

- [ ] **Lieu d'hébergement et loi n° 2024/017** vus avec un juriste : la loi est en vigueur et encadre l'hébergement hors du Cameroun, surtout pour des données de santé.
- [ ] Autorisation écrite de l'établissement pilote (DA-03 §9), textes des avis relus.
- [ ] Durée de conservation des dossiers clôturés fixée (O-07). Aujourd'hui, ils ne sont jamais effacés.
- [ ] Demandes de recherche vues avec un juriste (O-12) **avant** de configurer les SMS : c'est ce qui les ouvre au public.
- [ ] Une sauvegarde essayée avec `deploy/test-restore.sh`, et une copie hors du serveur.

## Première installation

Il faut un serveur Linux (2 Go de mémoire au moins, à confirmer à l'usage), un domaine qui pointe vers lui, Docker avec Compose 2.20 ou plus, Nginx, Certbot, `age`, et un service d'envoi d'e-mails (SMTP) autorisé à écrire au nom du domaine. Seuls les ports 22, 80 et 443 sont ouverts.

### 1. Récupérer le code

```bash
git clone --branch master https://github.com/nganjie/FamilyAlert.git ~/familyalert
```

```bash
cd ~/familyalert
```

### 2. Remplir les réglages

```bash
cp deploy/.env.example deploy/.env
```

```bash
chmod 600 deploy/.env
```

Remplir `deploy/.env`. Chaque secret se crée avec la commande suivante, une fois par ligne :

```bash
openssl rand -hex 32
```

Garder une copie de ce fichier dans un gestionnaire de mots de passe : il n'est pas dans les sauvegardes.

### 3. Démarrer

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

La première construction prend quelques minutes. Les tables sont créées au démarrage. Les trois conteneurs doivent être `healthy` :

```bash
docker compose -f deploy/docker-compose.yml ps
```

### 4. Domaine et HTTPS

```bash
sudo cp deploy/nginx.conf.example /etc/nginx/sites-available/familyalert
```

Y remplacer `avis.example.com`, puis :

```bash
sudo ln -s /etc/nginx/sites-available/familyalert /etc/nginx/sites-enabled/familyalert
```

```bash
sudo nginx -t && sudo systemctl reload nginx
```

```bash
sudo certbot --nginx --redirect -d avis.example.com
```

Certbot renouvelle ensuite le certificat seul. Vérifier que la réponse contient `"database":true` :

```bash
curl https://avis.example.com/api/health
```

Derrière Cloudflare, configurer aussi `set_real_ip_from` et `real_ip_header CF-Connecting-IP` : sinon tous les visiteurs partagent les mêmes limites.

### 5. Premier superadmin

L'adresse `SUPER_ADMIN_EMAIL` reçoit un lien d'activation, valable 72 heures. S'il n'arrive pas, corriger l'envoi d'e-mails, puis utiliser « Mot de passe oublié » avec cette adresse.

### 6. SMS (facultatif)

Sans SMS, tout fonctionne sauf « Je cherche un proche », qui reste fermé. Pour l'ouvrir : créer un compte Twilio, y enregistrer le nom d'expéditeur pour le Cameroun (l'enregistrement est exigé pour MTN et peut prendre plusieurs semaines), remplir les trois lignes `SMS_…` et relancer la commande de démarrage. Chaque SMS est facturé par Twilio, qui reçoit le numéro du demandeur.

### 7. Moteurs de recherche

Déclarer le site dans Google Search Console et y donner l'adresse `https://avis.example.com/sitemap.xml`. Un avis fermé sort de cette liste et sa page demande à ne plus être référencée. Pour un retrait urgent, utiliser l'outil « Suppressions » de la console.

## Sauvegardes

La base est sauvegardée chaque nuit et chiffrée. Le serveur ne peut pas relire ses propres sauvegardes : il n'a que la clé publique.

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

L'API est arrêtée pendant l'opération. Si la sauvegarde est abîmée, la base reste telle qu'avant. Après la perte du serveur : refaire l'installation avec le même `deploy/.env`, puis restaurer.

Une restauration ramène aussi ce qui a été retiré ou effacé depuis : vérifier les avis en ligne et retirer ceux qui ne doivent plus l'être.

## Mettre à jour

Faire d'abord une sauvegarde, puis :

```bash
git pull
```

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

Le service est coupé quelques secondes. Reconstruire chaque mois même sans nouveauté, pour recevoir les correctifs de sécurité :

```bash
docker compose -f deploy/docker-compose.yml build --pull && docker compose -f deploy/docker-compose.yml pull db && docker compose -f deploy/docker-compose.yml up -d
```

### Revenir en arrière

```bash
git checkout <étiquette-précédente>
```

Puis relancer la commande de démarrage. Si la version annulée avait changé la base, restaurer la sauvegarde faite avant la mise à jour.

## Surveiller

- Un service externe qui appelle `https://avis.example.com/api/health` toutes les 5 minutes : 200 si tout va bien, 502 ou 503 sinon.
- Les journaux, sans adresse visitée ni donnée de patient :

  ```bash
  docker compose -f deploy/docker-compose.yml logs --tail 100 api
  ```

| Symptôme | Piste |
| --- | --- |
| `required variable … is missing` | Une ligne de `deploy/.env` est vide |
| `api` redémarre en boucle | Journal de `api` : réglage refusé ou migration en échec |
| `password authentication failed` | `DB_APP_PASSWORD` changé après la première installation : le compte de la base garde l'ancien |
| Erreur 502 | `api` arrêtée, ou port de Nginx différent de `WEB_PORT` |
| `Email not sent (SslHandshakeException)` | Certificat du serveur SMTP refusé, ou port 80 sortant bloqué : la validité du certificat est contrôlée en ligne |
| `Email not sent (AuthenticationException)` | `EMAIL_USER_NAME` ou `EMAIL_PASSWORD` |
| Trop de monde bloqué (« Trop de demandes ») | L'API ne voit pas la vraie adresse des visiteurs : en-tête `X-Forwarded-For` de Nginx, ou Cloudflare |
| `SMS not sent (BadRequest)` | Nom d'expéditeur non enregistré, ou numéro refusé : le détail est dans la console Twilio |
