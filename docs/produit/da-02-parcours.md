# DA-02 — Parcours utilisateurs et cas d'utilisation

> Converti de [`originaux/DA-02_Parcours_utilisateurs_et_cas_utilisation.docx`](originaux/DA-02_Parcours_utilisateurs_et_cas_utilisation.docx), version 1.4. En cas d'écart avec [`decisions.md`](decisions.md), ce sont les décisions qui s'appliquent.

Family Alert — Plateforme de gestion des cas nécessitant une communication hospitalière

*Ce que voit et fait chaque utilisateur, écran par écran, avec le moins d'actions possible*

| **Élément** | **Valeur** |
|---|---|
| Cible | Tout établissement de santé devant informer le public pour retrouver les proches d'un patient ou d'un défunt |
| Établissement pilote envisagé | Hôpital Laquintinie, Douala |
| Version | 1.4 — document de travail, à valider sur le terrain |
| Date | 07/11/2026 |
| Auteur | NGANJIE NZATSI Thede Reinel |
| Documents liés | Cahier des charges v1.0 ; DA-00 ; DA-01 ; DA-02 ; DA-03 |

## 1. Objet du document

Ce document traduit le processus cible de **DA-01** en parcours concrets : qui utilise la plateforme, sur quel appareil, quels écrans, quelles actions. Il sert de base directe aux maquettes et au développement.

Il applique les huit principes de simplification de DA-01 (P1 à P8), rappelés entre parenthèses lorsqu'ils justifient un choix, et le périmètre fixé par DA-00.

<table>
<tbody>
<tr class="odd">
<td><p><strong>Terminologie</strong></p>
<p>La plateforme ne connaît que des <strong>utilisateurs</strong> et des <strong>rôles</strong> (DA-00, section 5). Par commodité, ce document appelle <strong>validateur</strong> tout utilisateur ayant le rôle Validation et <strong>publicateur</strong> tout utilisateur ayant le rôle Publication ; ce ne sont pas des fonctions dans l'établissement. Un même utilisateur peut cumuler les deux rôles, et chaque rôle peut être tenu par plusieurs utilisateurs.</p></td>
</tr>
</tbody>
</table>

## 2. Utilisateurs et rôles

### 2.1 Principe

Conformément à **DA-00 (section 5)** : un établissement a des **utilisateurs** ; chaque utilisateur a **un ou plusieurs rôles** ; chaque rôle donne des **permissions**. Plusieurs utilisateurs peuvent tenir le même rôle et un utilisateur peut cumuler les rôles Validation et Publication. La plateforme ne décrit ni les fonctions ni les services du personnel.

### 2.2 Rôles par défaut et usage attendu

| **Rôle** | **Usage principal** | **Appareil** | **Ce que l'outil doit permettre** |
|---|---|---|---|
| **Publication** | Ouvrir les cas, préparer les communiqués, publier, suivre les retours | Ordinateur ; téléphone pour les appels | Saisir vite, ne rien recopier, publier en un clic |
| **Validation** | Approuver ou faire corriger les communiqués | Téléphone en priorité | Lire et décider en moins d'une minute, où que l'on soit |
| **Administration** | Régler l'espace de l'établissement | Ordinateur | Gérer utilisateurs, rôles, types de cas, modèles et réseaux une fois pour toutes |
| **Consultation** | Suivre l'activité sans intervenir | Ordinateur ou téléphone | Lire les dossiers et l'historique |

L'établissement peut renommer ces rôles ou en créer d'autres en combinant les permissions ci-dessous.

### 2.3 Matrice des permissions par rôle

| **Permission** | **Publication** | **Validation** | **Administration** | **Consultation** |
|---|---|---|---|---|
| Ouvrir et modifier un dossier | Oui | — | — | — |
| Soumettre un communiqué | Oui | — | — | — |
| Approuver / retourner un communiqué | — | Oui\* | — | — |
| Publier une version approuvée | Oui | — | — | — |
| Retirer ou remplacer une publication | Oui | — | — | — |
| Enregistrer un retour | Oui | — | — | — |
| Examiner les propositions de correspondance | Oui | — | — | — |
| Clôturer / suspendre un dossier | Oui | — | — | — |
| Lire les dossiers et l'historique | Oui | Oui | — | Oui, sans coordonnées des appelants |
| Gérer utilisateurs, rôles, types de cas, modèles, canaux | — | — | Oui | — |

*Les permissions des rôles d'un même utilisateur s'additionnent. \* Par défaut, un utilisateur ne peut pas approuver un communiqué qu'il a lui-même soumis ; l'établissement peut autoriser l'auto-validation, qui est alors signalée dans l'historique (DA-00, RP-D4 et RP-D5).*

Lorsqu'un communiqué est soumis, **tous les validateurs** de l'établissement sont notifiés ; le premier qui décide clôt la demande et les autres voient « déjà traité par … ». Après approbation, **tous les publicateurs** voient le communiqué dans leur liste « À publier » ; la première publication fait foi et le bouton disparaît pour les autres.

### 2.4 Le public (visiteurs)

Le visiteur n'a ni compte ni rôle. Il accède uniquement aux pages publiques. Il arrive le plus souvent depuis un téléphone, par un lien partagé, avec une connexion parfois faible.

| **Visiteur** | **Comment il arrive** | **Ce qu'il attend** |
|---|---|---|
| Proche qui cherche quelqu'un | Partage WhatsApp ou Facebook, bouche-à-oreille, radio | Savoir vite si c'est la personne recherchée et comment joindre l'établissement |
| Personne qui croit reconnaître | Fil d'actualité, affiche avec QR code | Transmettre ce qu'elle sait sans démarche compliquée |
| Relais (voisin, leader communautaire, média) | Portail public, partage | Diffuser l'avis dans son entourage |
| Demandeur | Cherche un proche disparu, avec ou sans avis vu | Décrire la personne une fois et être rappelé si une piste sérieuse apparaît |

### 2.5 Le superadmin

Rôle de niveau plateforme, tenu par l'éditeur (DA-00, section 5.4). Il valide les établissements, règle le moteur de correspondance et modère les demandes de recherche. Il n'a pas accès aux dossiers des établissements.

## 3. Inventaire des écrans

L'espace des établissements tient en **huit écrans**, l'espace public en **cinq écrans** et l'espace superadmin en **deux écrans**. Moins il y a d'écrans, moins il y a de formation.

| **\#** | **Écran** | **Utilisateur** | **Contenu essentiel** |
|---|---|---|---|
| E1 | Accueil « À faire » | Tous | Trois listes : à valider, à publier, appels à traiter. Bouton unique « Nouveau cas ». Recherche par nom, surnom ou référence. |
| E2 | Nouveau cas / fiche | Publication | À gauche : type de cas puis fiche courte. À droite : aperçu du communiqué en direct. Bouton « Envoyer pour validation ». |
| E3 | Dossier | Publication, Validation, Consultation | Une seule chronologie : création, versions, décisions, publications (avec liens), appels, clôture. Boutons d'action selon le statut. |
| E4 | Validation (mobile) | Validation | Le communiqué tel qu'il sera publié, la liste des canaux prévus, deux boutons : « Approuver » et « À corriger ». |
| E5 | Publication | Publication | Canaux connectés pré-cochés, aperçu par canal, bouton « Publier maintenant » avec confirmation. |
| E6 | Nouvel appel (fenêtre) | Publication | Trois champs : canal, résumé, suite à donner. Ouvrable depuis l'accueil ou le dossier. |
| E8 | Correspondances | Publication | Propositions reçues, classées par score : description de la personne recherchée, cas concerné, critères concordants ; boutons « Plausible », « Non concordante », puis « Confirmée ». |
| E7 | Réglages | Administration | Utilisateurs et rôles, types de cas, modèles de communiqués, contacts médias, connexion des réseaux, délais de relance. |

### 3.1 Écrans publics

| **\#** | **Écran** | **Contenu essentiel** |
|---|---|---|
| V1 | Portail des avis en cours | Liste des communiqués publiés et non clos, du plus récent au plus ancien ; filtres région, établissement, type de cas, période ; recherche dans les textes publiés. |
| V2 | Page publique du communiqué | Texte approuvé, établissement, référence, date ; boutons « Appeler l'établissement », « J'ai une information », « Partager ». Lisible sans rien installer. |
| V4 | Déposer une demande de recherche | Description de la personne (champs du dictionnaire commun), coordonnées, lien avec la personne, consentement, code SMS. |
| V5 | Ma demande | Accès par lien et code SMS : statut, prochaine analyse, modifier, marquer résolue, retirer, réactiver. |
| V3 | Formulaire « J'ai une information » | Lien supposé avec la personne, message, nom, téléphone ; case de consentement ; envoi ; message de confirmation indiquant que l'établissement recontactera si nécessaire. |

Quand un avis n'est plus en cours (retiré ou dossier clôturé), V2 affiche seulement : « Cet avis n'est plus en cours. Pour toute question, contactez l'établissement. » suivi du contact officiel.

### 3.2 Écrans superadmin

| **\#** | **Écran** | **Contenu essentiel** |
|---|---|---|
| S1 | Établissements | Inscriptions à valider, établissements actifs ou suspendus. |
| S2 | Demandes et moteur | Demandes signalées ou suspectes, bouton « Désactiver » avec motif ; réglages du seuil, du calendrier et du nombre de tentatives ; statistiques agrégées. |

## 4. Parcours utilisateurs

### 4.1 Parcours A — L'utilisateur prépare un communiqué (cible : moins de 3 minutes)

1.  Sur l'accueil (E1), l'utilisateur clique **« Nouveau cas »**.

2.  Il choisit le type de cas parmi les types **activés par son établissement**, présentés en grands boutons regroupés en deux familles : **personne vivante** et **personne décédée**.

3.  La fiche affiche **uniquement les champs définis pour ce type de cas** (voir section 6). Aucun champ n'est obligatoire pour enregistrer un brouillon (P6).

4.  À chaque champ rempli, l'aperçu du communiqué officiel se met à jour à droite, avec l'en-tête de l'établissement (P2). Les champs internes (service d'origine, notes) n'y apparaissent jamais.

5.  Le brouillon est sauvegardé automatiquement ; la référence du dossier est créée dès le premier champ (P3).

6.  L'utilisateur relit l'aperçu, ajuste le texte libre si besoin, puis clique **« Envoyer pour validation »**.

7.  Le système vérifie les champs minimaux du type de cas (par exemple : au moins une information descriptive pour un patient non identifié), notifie le validateur et affiche « En attente de validation ».

<table>
<tbody>
<tr class="odd">
<td><p><strong>Ce qui a disparu par rapport à la pratique actuelle</strong></p>
<p>Ouvrir un modèle Word, recopier les informations, enregistrer le fichier, l'imprimer ou l'envoyer pour signature : tout est remplacé par la fiche et l'aperçu.</p></td>
</tr>
</tbody>
</table>

### 4.2 Parcours B — Le validateur décide depuis son téléphone (cible : moins d'une minute)

1.  Chaque validateur de l'établissement reçoit une notification (SMS ou WhatsApp selon le choix D-04, e-mail en secours) : « Communiqué à valider — type : patient non identifié, réf. LQ-2026-0142 ».

2.  Il touche le lien. S'il n'est pas déjà connecté sur ce téléphone, il se connecte (code reçu ou mot de passe, selon la politique de sécurité retenue).

3.  L'écran E4 montre le communiqué exactement tel qu'il sera publié, puis la liste des canaux prévus.

4.  Il appuie sur **« Approuver »** ; ou sur **« À corriger »** et choisit un motif rapide (information manquante, formulation, donnée à retirer, autre) avec un commentaire facultatif.

5.  L'utilisateur est prévenu immédiatement. La version approuvée est figée : toute modification ultérieure du texte crée une nouvelle version à revalider (P7).

Si aucune décision n'est prise après le délai configuré (par exemple 2 heures), une relance est envoyée à tous les validateurs. Si un autre validateur a déjà décidé, l'écran affiche « déjà traité par … ».

### 4.3 Parcours C — Publication sur tous les canaux en un clic

1.  Le communiqué approuvé apparaît dans la liste « À publier » de **tous les publicateurs** ; sur le dossier (E3), le bouton **« Publier »** n'apparaît qu'une fois la version approuvée et seulement pour les utilisateurs ayant le rôle Publication.

2.  L'écran E5 affiche les canaux de l'établissement, pré-cochés selon les réglages : page Facebook, e-mail aux médias, partage WhatsApp, PDF imprimable.

3.  Pour chaque canal, un aperçu montre le format qui sera utilisé : texte court et visuel pour Facebook, PDF officiel pour les médias, texte et visuel prêts à partager pour WhatsApp.

4.  L'utilisateur clique **« Publier maintenant »** puis confirme sur un récapitulatif unique (« Publier la version 2 approuvée par … sur 3 canaux ? »).

5.  Le système publie sur les canaux connectés, envoie l'e-mail aux contacts médias, enregistre pour chaque canal l'heure, le résultat et le lien de publication, et passe le dossier à « Diffusé ».

6.  Pour WhatsApp et l'affichage papier, un bouton **« Partager »** ou **« Imprimer »** ouvre directement l'action ; l'utilisateur confirme ensuite « Fait » d'un seul clic, ce qui enregistre la diffusion.

7.  En cas d'échec sur un canal, les autres canaux ne sont pas bloqués ; l'échec est signalé avec un bouton « Réessayer ».

### 4.4 Parcours D — Enregistrer un appel (cible : moins de 30 secondes)

1.  Pendant ou après l'appel, l'utilisateur clique **« Nouvel appel »** (accueil ou dossier).

2.  Si l'appel vient de l'accueil, il tape quelques lettres du nom ou de la référence pour rattacher le dossier.

3.  Il remplit trois champs : **canal** (appel, message, visite, commentaire en ligne), **résumé** de ce que dit la personne, **suite à donner** (rappeler, convoquer, transmettre au service, aucune).

4.  Facultatif : nom et téléphone de la personne, seulement si nécessaire pour la rappeler. Ces coordonnées sont internes et ne sont jamais publiées.

5.  Le dossier passe automatiquement à « En vérification ». Le retour apparaît dans la liste « Appels à traiter » tant que sa suite n'est pas marquée faite.

*Rappel affiché dans la fenêtre : « Un appel ne confirme pas une identité. La vérification relève des services habilités. »*

### 4.5 Parcours E — Clôturer un dossier

1.  Sur le dossier, l'utilisateur clique **« Clôturer »**.

2.  Il choisit un motif dans une liste validée par l'établissement : proches manifestés, identité confirmée, transfert, corps remis à la famille, dispositions prises par l'établissement faute de proches, pas de suite après le délai, autre (commentaire obligatoire).

3.  Si des publications sont en ligne, le système propose de les retirer ou de publier un court avis de fin de recherche (option à valider avec l'établissement).

4.  Le dossier passe à « Clôturé » ; il reste consultable selon les droits et la durée de conservation.

### 4.6 Parcours F — Corriger ou retirer un communiqué publié

- **Corriger** : « Créer une nouvelle version » duplique le texte publié ; après modification, la nouvelle version repasse en validation ; à sa publication, l'ancienne publication est remplacée ou retirée sur chaque canal connecté.

- **Retirer** : « Retirer la publication » avec motif ; le système supprime la publication sur les canaux connectés qui le permettent et affiche la liste des retraits à faire à la main (affiches, partages WhatsApp, médias à prévenir).

### 4.7 Parcours G — Connecter un réseau (une seule fois, rôle Administration)

1.  Dans les réglages (E7), un utilisateur ayant le rôle Administration clique **« Connecter la page Facebook »**.

2.  Il est redirigé vers Facebook et se connecte avec un compte **administrateur de la page officielle** ; il autorise la plateforme à publier sur cette page uniquement.

3.  De retour sur la plateforme, l'utilisateur choisit la page de l'établissement. La connexion est active ; elle peut être révoquée à tout moment, côté plateforme ou côté Facebook.

4.  Il renseigne la liste des contacts médias (nom du média, e-mail) et le texte d'accompagnement de l'e-mail.

La plateforme ne demande et ne conserve jamais le mot de passe Facebook de l'établissement : seule une autorisation de publication, chiffrée et révocable, est enregistrée.

### 4.8 Vue d'ensemble du parcours du public

![Figure 1 — Parcours du public : toutes les entrées mènent à la page publique du communiqué](images/a51b7c5e1d0e4c8530f71e6c3f0ecf033f1c3cd6.png)

*Figure 1 — Parcours du public : toutes les entrées mènent à la page publique du communiqué*

### 4.9 Parcours H — Un visiteur découvre un avis par un partage

1.  Le visiteur reçoit un lien sur WhatsApp ou voit la publication de l'établissement sur Facebook ; il touche le lien.

2.  La page publique (V2) s'ouvre directement, sans connexion ni application : en-tête de l'établissement, texte de l'avis, référence, contact officiel.

3.  S'il reconnaît la personne, il touche **« Appeler l'établissement »** (appel direct) ou **« J'ai une information »** (parcours J, section 4.11).

4.  Il peut aussi toucher **« Partager »** pour transmettre l'avis à ses proches ; le lien partagé pointe toujours vers la même page publique.

### 4.10 Parcours I — Un visiteur cherche sur le portail

1.  Le visiteur ouvre le portail (V1), par exemple parce qu'un proche ne donne plus de nouvelles.

2.  Il filtre par région ou par établissement, ou tape un mot (nom, surnom, ville d'origine) : la recherche porte uniquement sur les textes publiés.

3.  Il ouvre l'avis qui l'intéresse et poursuit comme dans le parcours H.

Le portail ne permet aucune autre recherche : il ne contient que les avis en cours, tels que publiés.

### 4.11 Parcours J — Un visiteur transmet une information (cible : moins d'une minute)

1.  Sur la page de l'avis, il touche **« J'ai une information »**.

2.  Il choisit son lien supposé avec la personne (membre de la famille, ami, voisin, collègue, autre) et écrit un court message.

3.  Il indique son nom et son téléphone pour être recontacté, et coche la case de consentement (« J'accepte que l'établissement utilise ces informations pour me recontacter au sujet de cet avis »).

4.  Il envoie. Un message lui confirme la réception et rappelle le contact officiel ; aucune promesse de réponse ou de résultat n'est faite.

5.  Côté établissement, un retour « Nouveau » est créé dans le dossier avec le canal « Formulaire public », le dossier passe à « En vérification » et les publicateurs sont notifiés.

Le visiteur ne peut pas suivre la suite donnée en ligne : c'est l'établissement qui le recontacte s'il y a lieu.

### 4.12 Parcours K — Un visiteur dépose une demande de recherche

1.  Depuis le portail, le visiteur touche **« Je cherche un proche »**.

2.  Il décrit la personne : ce qu'il sait seulement (nom, surnom, sexe, âge, ville d'origine, date des dernières nouvelles, dernier lieu connu, vêtements ou signes visibles) et indique si la personne est supposée vivante, décédée, ou s'il ne sait pas.

3.  Il indique son nom, son téléphone et son lien avec la personne, et coche le consentement.

4.  Il saisit le code reçu par SMS. La demande devient active ; un SMS lui donne la référence et le lien de suivi.

5.  Le système lance la première analyse, puis planifie les relances. Le visiteur n'est pas informé des résultats : il sera appelé par un établissement si une piste est jugée plausible.

### 4.13 Parcours L — Le demandeur suit sa demande

- Il ouvre le lien de suivi et saisit le code reçu par SMS.

- Il voit le statut (active, résolue, épuisée, retirée, désactivée) et la date de la prochaine analyse, sans aucun détail sur les cas examinés.

- Il peut compléter la description (un nouvel élément relance une analyse), marquer la demande **résolue** (« J'ai retrouvé la personne »), la **retirer**, ou la **réactiver** une fois si elle est épuisée.

### 4.14 Parcours M — Un utilisateur examine une proposition de correspondance

1.  Les utilisateurs ayant la permission sont notifiés : « Nouvelle correspondance proposée — réf. du cas ».

2.  Dans l'écran E8, l'utilisateur voit côte à côte la description de la personne recherchée et les informations du cas, avec le score et les critères qui concordent ou divergent.

3.  S'il juge la piste sérieuse, il clique **« Plausible »** : les coordonnées du demandeur s'affichent ; il l'appelle directement depuis la fiche.

4.  Après échange et vérifications de l'établissement, il clique **« Confirmée »** : la demande passe à « Résolue », les relances s'arrêtent, et un retour est ajouté au dossier du cas, qui peut être clôturé.

5.  Si la piste ne tient pas, il clique **« Non concordante »** (motif facultatif) : ce cas ne sera plus proposé pour cette demande.

*Rappel affiché : « Une correspondance est une piste, pas une identification. Ne communiquez aucune information sur un patient vivant avant vérification et, si possible, son accord. »*

### 4.15 Parcours N — Le superadmin modère une demande

1.  Une demande est signalée (par un établissement, ou par des indices d'abus : nombre de demandes depuis un même numéro, description incohérente).

2.  Le superadmin ouvre la demande dans S2 ; il voit la description et les signalements, pas les dossiers des établissements.

3.  Il clique **« Désactiver »** et choisit un motif (abus, fraude, doublon, demande du demandeur, autre). Les relances s'arrêtent ; le demandeur est informé par SMS que sa demande n'est plus active.

## 5. Fiches de cas d'utilisation

#### UC-01 — Créer un cas et préparer le communiqué

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Utilisateur ayant le rôle Publication</td>
</tr>
<tr class="even">
<td>Déclencheur</td>
<td>L'établissement décide de communiquer sur un cas (ce qui précède est hors périmètre)</td>
</tr>
<tr class="odd">
<td>Préconditions</td>
<td>Utilisateur connecté ; au moins un modèle de communiqué configuré pour le type de cas</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Clique « Nouveau cas ».</p>
<p>2. Choisit le type de cas.</p>
<p>3. Remplit les champs disponibles ; l'aperçu se met à jour.</p>
<p>4. Enregistre (automatique).</p></td>
</tr>
<tr class="odd">
<td>Alternatives</td>
<td><p>3a. Information inconnue : le champ reste vide ; il n'apparaît pas dans le communiqué (aucune donnée inventée).</p>
<p>3b. Type de cas erroné : changement possible tant que le communiqué n'est pas soumis ; les champs communs sont conservés.</p></td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Dossier « Ouvert » avec référence unique ; communiqué en « Brouillon »</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RG-01, RG-03, RG-08 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-02 — Soumettre pour validation

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Utilisateur ayant le rôle Publication</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Communiqué en « Brouillon » ou « À corriger » ; champs minimaux du type de cas présents</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Clique « Envoyer pour validation ».</p>
<p>2. Le système fige le texte en une version numérotée.</p>
<p>3. Le validateur est notifié.</p></td>
</tr>
<tr class="even">
<td>Alternatives</td>
<td>1a. Champs minimaux absents : message clair indiquant quoi compléter ; la soumission est bloquée.</td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Communiqué « À valider »</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RG-04, RG-05</td>
</tr>
</tbody>
</table>

#### UC-03 — Valider ou retourner un communiqué

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Tout utilisateur ayant le rôle Validation</td>
</tr>
<tr class="even">
<td>Déclencheur</td>
<td>Notification de soumission</td>
</tr>
<tr class="odd">
<td>Préconditions</td>
<td>Communiqué « À valider » ; le validateur n'en est pas l'auteur (sauf auto-validation autorisée)</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Ouvre le lien sur son téléphone.</p>
<p>2. Lit le communiqué et les canaux prévus.</p>
<p>3. Appuie sur « Approuver ».</p></td>
</tr>
<tr class="odd">
<td>Alternatives</td>
<td><p>3a. « À corriger » : motif obligatoire ; retour à l'utilisateur.</p>
<p>1a. Lien expiré ou validateur non habilité : accès refusé, message explicite.</p>
<p>Délai dépassé : relance de tous les validateurs.</p>
<p>2a. Un autre validateur a déjà décidé : affichage « déjà traité par … », aucune action possible.</p></td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Version « Approuvée » (figée) ou communiqué « À corriger » ; décision horodatée</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RG-04, RG-06, RG-10</td>
</tr>
</tbody>
</table>

#### UC-04 — Publier sur les canaux

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Tout utilisateur ayant le rôle Publication</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Version approuvée non modifiée depuis l'approbation ; pas encore publiée par un autre publicateur</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Clique « Publier ».</p>
<p>2. Vérifie les canaux pré-cochés.</p>
<p>3. Confirme le récapitulatif.</p>
<p>4. Le système publie, envoie, enregistre chaque diffusion.</p></td>
</tr>
<tr class="even">
<td>Alternatives</td>
<td><p>4a. Échec sur un canal : les autres continuent ; « Réessayer » disponible ; échec journalisé.</p>
<p>4b. Canal non connecté (WhatsApp, affichage) : action assistée puis « Fait ».</p>
<p>1a. Texte modifié après approbation : bouton indisponible, nouvelle validation requise.</p></td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Communiqué « Publié » ; dossier « Diffusé » ; une diffusion enregistrée par canal</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RG-04, RG-05, RP-01 à RP-08 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-05 — Enregistrer un retour du public

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Utilisateur ayant le rôle Publication</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Dossier existant (diffusé ou non)</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Clique « Nouvel appel ».</p>
<p>2. Rattache le dossier si nécessaire.</p>
<p>3. Saisit canal, résumé, suite à donner.</p></td>
</tr>
<tr class="even">
<td>Alternatives</td>
<td>3a. Coordonnées de l'appelant saisies : classées internes, visibles selon les droits uniquement.</td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Retour « Nouveau » rattaché ; dossier « En vérification »</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RG-07</td>
</tr>
</tbody>
</table>

#### UC-06 — Clôturer un dossier

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Utilisateur ayant le rôle Publication</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Dossier non clôturé</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Clique « Clôturer ».</p>
<p>2. Choisit le motif.</p>
<p>3. Décide du sort des publications en ligne.</p>
<p>4. Confirme.</p></td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Dossier « Clôturé » ; motif, date et auteur conservés</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RG-11, RG-12</td>
</tr>
</tbody>
</table>

#### UC-07 — Corriger ou retirer un communiqué publié

| **Rubrique** | **Description** |
|---|---|
| Acteur | Tout utilisateur ayant le rôle Publication |
| Préconditions | Communiqué « Publié » |
| Scénario nominal | Voir parcours F (section 4.6). |
| Résultat | Nouvelle version validée et publiée, ou communiqué « Retiré » ; liste des retraits manuels restants |
| Règles | RG-06, RP-06 |

#### UC-08 — Connecter un canal de publication

| **Rubrique** | **Description** |
|---|---|
| Acteur | Utilisateur ayant le rôle Administration |
| Préconditions | Disposer d'un compte administrateur de la page ou du compte officiel |
| Scénario nominal | Voir parcours G (section 4.7). |
| Alternatives | Autorisation refusée ou expirée : canal marqué « À reconnecter » ; les publications passent en mode assisté pour ce canal. |
| Résultat | Canal actif, autorisation chiffrée enregistrée |
| Règles | RP-07 |

#### UC-09 — Gérer les utilisateurs

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Utilisateur ayant le rôle Administration</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Crée un compte nominatif (nom, téléphone, e-mail) et lui attribue un ou plusieurs rôles.</p>
<p>2. L'utilisateur reçoit un lien d'activation.</p>
<p>3. Désactivation possible à tout moment (départ, changement de poste).</p></td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Compte actif ou désactivé ; action journalisée</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RG-09, RG-10</td>
</tr>
</tbody>
</table>

#### UC-10 — Consulter un avis public

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Visiteur (sans compte)</td>
</tr>
<tr class="even">
<td>Déclencheur</td>
<td>Lien partagé, QR code, portail</td>
</tr>
<tr class="odd">
<td>Préconditions</td>
<td>Communiqué publié et dossier non clôturé</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Ouvre la page publique.</p>
<p>2. Lit l'avis et le contact officiel.</p></td>
</tr>
<tr class="odd">
<td>Alternatives</td>
<td>1a. Avis retiré ou dossier clôturé : message « Cet avis n'est plus en cours » et contact officiel ; aucun autre contenu.</td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Consultation comptée (sans donnée personnelle du visiteur)</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RP-V1, RP-V2 (DA-00) ; RP-09 à RP-11 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-11 — Transmettre une information

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Visiteur (sans compte)</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Avis en cours</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Touche « J'ai une information ».</p>
<p>2. Saisit lien supposé, message, nom, téléphone.</p>
<p>3. Coche le consentement et envoie.</p>
<p>4. Reçoit la confirmation.</p></td>
</tr>
<tr class="even">
<td>Alternatives</td>
<td><p>3a. Champs obligatoires manquants : message clair.</p>
<p>3b. Trop d'envois depuis le même appareil ou contrôle anti-robot échoué : envoi refusé, contact officiel affiché.</p></td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Retour « Nouveau » dans le dossier ; publicateurs notifiés ; dossier « En vérification »</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RG-07, RP-V3 à RP-V5 (DA-00), RP-12 et RP-13 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-12 — Rechercher un avis sur le portail

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Visiteur (sans compte)</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Ouvre le portail.</p>
<p>2. Applique des filtres ou saisit un mot.</p>
<p>3. Ouvre un avis.</p></td>
</tr>
<tr class="odd">
<td>Alternatives</td>
<td>2a. Aucun résultat : message neutre et rappel que seuls les avis en cours sont listés.</td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Liste d'avis en cours correspondant aux critères</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RP-10 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-13 — Déposer une demande de recherche

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Visiteur (sans compte)</td>
</tr>
<tr class="even">
<td>Préconditions</td>
<td>Téléphone joignable par SMS</td>
</tr>
<tr class="odd">
<td>Scénario nominal</td>
<td><p>1. Décrit la personne recherchée.</p>
<p>2. Donne ses coordonnées et son lien avec la personne ; consent.</p>
<p>3. Valide le code SMS.</p>
<p>4. Reçoit la référence et le lien de suivi.</p></td>
</tr>
<tr class="even">
<td>Alternatives</td>
<td><p>3a. Code invalide ou expiré : nouveau code (limité).</p>
<p>3b. Trop de demandes depuis le même numéro : demande bloquée et signalée au superadmin.</p></td>
</tr>
<tr class="odd">
<td>Résultat</td>
<td>Demande « Active » ; première analyse lancée ; relances planifiées</td>
</tr>
<tr class="even">
<td>Règles</td>
<td>RC-01, RC-02 (DA-00) ; RG-22 à RG-26 (DA-03)</td>
</tr>
</tbody>
</table>

#### UC-14 — Analyser les correspondances

<table>
<thead>
<tr class="header">
<th><strong>Rubrique</strong></th>
<th><strong>Description</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td>Acteur</td>
<td>Système</td>
</tr>
<tr class="even">
<td>Déclencheur</td>
<td>Activation de la demande, relance planifiée, complément de description</td>
</tr>
<tr class="odd">
<td>Préconditions</td>
<td>Demande « Active » ; nombre maximal de tentatives non atteint</td>
</tr>
<tr class="even">
<td>Scénario nominal</td>
<td><p>1. Sélectionne les cas non clôturés apparus ou modifiés depuis la dernière analyse (tous les cas à la première).</p>
<p>2. Écarte les cas éliminés par un critère éliminatoire ou déjà jugés non concordants.</p>
<p>3. Calcule le score des autres cas.</p>
<p>4. Crée une proposition pour chaque cas au-dessus du seuil, dans la limite fixée.</p>
<p>5. Notifie les établissements concernés ; incrémente le compteur de tentatives ; planifie la prochaine relance.</p></td>
</tr>
<tr class="odd">
<td>Alternatives</td>
<td><p>4a. Aucun cas au-dessus du seuil : rien n'est présenté ; prochaine relance planifiée.</p>
<p>5a. Nombre maximal atteint : demande « Épuisée » ; SMS au demandeur.</p></td>
</tr>
<tr class="even">
<td>Résultat</td>
<td>Propositions créées ou non ; tentative journalisée</td>
</tr>
<tr class="odd">
<td>Règles</td>
<td>RC-06, RC-07 ; section 11 de DA-03</td>
</tr>
</tbody>
</table>

#### UC-15 — Examiner une proposition de correspondance

| **Rubrique** | **Description** |
|---|---|
| Acteur | Utilisateur ayant la permission d'examiner les correspondances |
| Préconditions | Proposition « Proposée » dans son établissement |
| Scénario nominal | Voir parcours M (section 4.14). |
| Alternatives | Un autre utilisateur a déjà décidé : affichage « déjà traité par … ». |
| Résultat | Proposition « Plausible », « Confirmée » ou « Non concordante » ; décisions journalisées |
| Règles | RC-03 à RC-05 |

#### UC-16 — Suivre et gérer sa demande

| **Rubrique** | **Description** |
|---|---|
| Acteur | Demandeur |
| Préconditions | Lien de suivi et téléphone vérifié |
| Scénario nominal | Voir parcours L (section 4.13). |
| Résultat | Demande modifiée, résolue, retirée ou réactivée |
| Règles | RC-08 |

#### UC-17 — Désactiver une demande

| **Rubrique** | **Description** |
|---|---|
| Acteur | Superadmin |
| Préconditions | Demande non close |
| Scénario nominal | Voir parcours N (section 4.15). |
| Résultat | Demande « Désactivée » ; relances arrêtées ; demandeur informé |
| Règles | RC-06, RG-27 (DA-03) |

## 6. Champs par type de cas

Chaque type de cas est une **sélection de champs du dictionnaire commun** (DA-03), associée à un modèle de communiqué. La fiche affichée à l'utilisateur ne montre que ces champs. Le tableau ci-dessous donne le réglage proposé pour une partie du catalogue par défaut ; le type « Patient rétabli non récupéré » reprend les champs du patient identifié sans proche, avec une date de fin de soins. Les champs **P** peuvent apparaître dans le communiqué ; les champs **I** restent internes.

| **Champ** | **Patient non identifié** | **Patient identifié sans proche** | **Patient partiel. identifié** | **Corps non identifié** | **Corps non réclamé** | **P / I** |
|---|---|---|---|---|---|---|
| Nom et prénoms | — | Oui | Si connu | — | Oui | P |
| Surnom / nom d'usage | — | Si connu | Oui | — | Si connu | P |
| Sexe | Oui | Oui | Oui | Oui | Oui | P |
| Âge ou tranche d'âge | Estimé | Oui | Oui | Estimé | Oui | P |
| Origine géographique | — | Si connue | Si connue | — | Si connue | P |
| Date d'admission | Oui | Oui | Oui | — | — | P |
| Date du décès ou du dépôt à la morgue | — | — | — | Oui | Oui | P |
| Circonstance générale (ex. accident de la voie publique, retrouvé sur la voie publique) | Oui | Facultatif | Facultatif | Oui | Facultatif | P |
| Signes descriptifs non médicaux (vêtements, objets) | Oui | — | Facultatif | Oui | Facultatif | P |
| Délai avant prise de dispositions (si décidé par l'établissement) | — | — | — | Facultatif | Facultatif | P |
| Autorité ayant déposé le corps | — | — | — | Facultatif | Facultatif | I |
| Notes internes | Oui | Oui | Oui | Oui | Oui | I |

Un utilisateur ayant le rôle Administration peut activer ou désactiver un type, renommer ses libellés, choisir ses champs parmi le dictionnaire commun et ajuster son modèle. Il ne peut pas ajouter un champ hors dictionnaire : la liste des données exclues (DA-03, section 3.1) reste donc garantie pour tous les types.

Pour les types de la famille « personne décédée », la cause du décès et toute photographie du corps sont exclues (DA-00, section 4).

## 7. Exigences d'ergonomie

| **ID** | **Exigence** | **Critère de vérification** |
|---|---|---|
| ERG-01 | Une action principale par écran, mise en évidence | Un testeur trouve l'action sans aide |
| ERG-02 | Vocabulaire du terrain, sans terme technique | Aucun mot comme « workflow », « statut », « token » visible par un utilisateur |
| ERG-03 | Sauvegarde automatique de toute saisie | Fermer l'onglet puis rouvrir : rien n'est perdu |
| ERG-04 | Messages d'erreur qui disent quoi faire | Chaque blocage indique le champ ou l'action attendue |
| ERG-05 | Écrans E1, E3, E4 et E6 utilisables sur téléphone | Test sur un téléphone Android d'entrée de gamme |
| ERG-06 | Pages légères, utilisables en connexion lente | Chargement acceptable en 3G ; à mesurer au pilote |
| ERG-07 | Prise en main sans manuel | Un utilisateur traite un cas fictif complet après 15 minutes de démonstration |
| ERG-09 | Pages publiques utilisables sur un téléphone d'entrée de gamme, sans application ni connexion | Test sur un téléphone Android d'entrée de gamme en 3G |
| ERG-10 | Formulaire public envoyé en moins d'une minute | Test avec des personnes extérieures au projet |
| ERG-08 | Confirmation uniquement pour les actions irréversibles | Publier, retirer, clôturer : oui ; enregistrer : non |

## 8. Notifications

| **Événement** | **Destinataire** | **Moyen** | **Contenu** |
|---|---|---|---|
| Communiqué soumis | Tous les validateurs | SMS ou WhatsApp + application | Type de cas, référence, lien vers E4 |
| Nouvelle correspondance proposée | Utilisateurs de l'établissement ayant la permission | Application + SMS ou WhatsApp | Référence du cas, score, lien vers E8 ; aucune donnée du demandeur |
| Demande enregistrée / épuisée / désactivée | Demandeur | SMS | Référence, statut, lien de suivi ; jamais de résultat d'analyse |
| Information reçue du public | Tous les publicateurs | Application + SMS ou WhatsApp | Type de cas, référence, lien vers le retour |
| Communiqué approuvé | Auteur et tous les publicateurs | Application (+ e-mail) | Lien vers la publication |
| Communiqué à corriger | Auteur | Application (+ SMS) | Motif, lien vers la fiche |
| Validation en attente au-delà du délai | Tous les validateurs | SMS ou WhatsApp | Rappel avec lien |
| Échec de publication | Auteur de la publication, utilisateurs ayant le rôle Administration | Application + e-mail | Canal concerné, bouton « Réessayer » |
| Canal à reconnecter | Utilisateurs ayant le rôle Administration | E-mail | Canal, lien vers les réglages |

Les notifications ne contiennent **jamais** le nom du patient ni d'information descriptive : seulement le type de cas, la référence et un lien protégé par connexion.
