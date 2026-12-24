# DA-00 — Délimitation du périmètre

> Converti de [`originaux/DA-00_Delimitation_du_perimetre.docx`](originaux/DA-00_Delimitation_du_perimetre.docx), version 1.4. En cas d'écart avec [`decisions.md`](decisions.md), ce sont les décisions qui s'appliquent.

Family Alert — Plateforme de gestion des cas nécessitant une communication hospitalière

*Ce que la plateforme couvre, pour qui, à partir de quand et jusqu'où — document de référence pour arbitrer toute demande*

| **Élément** | **Valeur** |
|---|---|
| Cible | Tout établissement de santé devant informer le public pour retrouver les proches d'un patient ou d'un défunt |
| Établissement pilote envisagé | Hôpital Laquintinie, Douala |
| Version | 1.4 — document de travail, à valider sur le terrain |
| Date | 07/11/2026 |
| Auteur | NGANJIE NZATSI Thede Reinel |
| Documents liés | Cahier des charges v1.0 ; DA-00 ; DA-01 ; DA-02 ; DA-03 |

## 1. Énoncé du périmètre

<table>
<tbody>
<tr class="odd">
<td><p><strong>En une phrase</strong></p>
<p>La plateforme permet à <strong>tout établissement de santé</strong> de <strong>préparer, faire valider, publier et suivre</strong> ses communiqués destinés au grand public, lorsqu'il a besoin que <strong>les proches</strong> d'un patient ou d'un défunt se manifestent, quel que soit le <strong>type de cas</strong> ; elle permet au <strong>grand public</strong> de consulter ces communiqués, de les partager, de transmettre une information et de <strong>déposer une demande de recherche privée</strong> que le système rapproche des cas des établissements ; elle commence au moment où l'établissement <strong>décide de communiquer</strong> et s'arrête à la <strong>clôture du cas</strong>.</p></td>
</tr>
</tbody>
</table>

Ce document prime sur les autres documents d'analyse en cas de contradiction. Toute fonctionnalité qui sort de ce périmètre est refusée ou reportée, même si elle paraît utile.

## 2. Établissements visés

La plateforme n'est pas conçue pour un seul hôpital. L'Hôpital Laquintinie est l'établissement **pilote** ; la cible est l'ensemble des structures de santé qui communiquent avec le public pour retrouver des proches.

| **Type d'établissement** | **Exemples de situations** | **Statut** |
|---|---|---|
| Hôpitaux publics (généraux, centraux, régionaux, de district) | Patients non identifiés, patients sans proche, corps non réclamés | Dans le périmètre |
| Cliniques et hôpitaux privés ou confessionnels | Mêmes situations, volume plus faible | Dans le périmètre |
| Centres médicaux et centres de santé | Patient admis seul puis transféré ou décédé | Dans le périmètre |
| Morgues rattachées à un établissement de santé | Corps non identifiés ou non réclamés | Dans le périmètre |
| Morgues municipales ou privées non rattachées à un établissement de santé | Corps non réclamés | À décider (D-01) |
| Services de police, gendarmerie, protection civile | Personnes recherchées, avis de disparition | Hors périmètre |

Chaque établissement dispose d'un **espace isolé** : ses utilisateurs, ses dossiers, ses modèles, ses canaux de publication. Aucun établissement ne voit les données d'un autre.

Un établissement ne peut utiliser la plateforme qu'après **vérification de son existence et de sa qualité d'établissement de santé** par l'éditeur de la plateforme. Cette vérification empêche qu'un faux compte publie de faux avis au nom d'un hôpital.

## 3. Limites dans le temps : où commence et où s'arrête la plateforme

![Figure 1 — La plateforme couvre la communication des établissements et le parcours du public, demandes de recherche comprises](images/563217d371966e6074fa1ba1ccff31331c692f88.png)

*Figure 1 — La plateforme couvre la communication des établissements et le parcours du public, demandes de recherche comprises*

### 3.1 Point d'entrée

Le périmètre commence lorsqu'un **utilisateur habilité de l'établissement ouvre un cas** dans la plateforme. Ce qui s'est passé avant ne concerne pas la plateforme :

- la prise en charge aux urgences, l'admission, les soins ;

- le dépôt d'un corps à la morgue et les procédures qui l'accompagnent ;

- la manière dont l'information a circulé entre les services et la personne chargée de communiquer ;

- les recherches d'identité menées par d'autres moyens (documents trouvés sur la personne, autorités).

La plateforme ne demande **pas** quel service a signalé le cas, ni comment. Un champ interne facultatif peut le noter si l'établissement le souhaite pour ses statistiques, sans en faire une étape.

### 3.2 Point de sortie

Le périmètre s'arrête à la **clôture du cas** par un utilisateur habilité, avec un motif. Ce qui suit ne concerne pas la plateforme :

- la vérification de l'identité ou du lien de parenté des personnes qui se présentent ;

- la remise du patient ou du corps à la famille ;

- les formalités administratives, les frais, l'inhumation, y compris une inhumation décidée par l'établissement ou les autorités faute de proches ;

- toute procédure judiciaire ou policière.

Entre les deux, la plateforme **enregistre** les retours du public et leur suite, mais ne prend aucune décision d'identification : elle sert de mémoire, pas de juge.

## 4. Types de cas

La plateforme ne fige pas une liste de situations : elle gère des **types de cas**. Un type de cas décrit une situation dans laquelle un établissement a besoin que **des proches soient informés et se manifestent**. Cette approche permet de refléter la variété des situations rencontrées d'un établissement à l'autre, sans modifier le logiciel.

### 4.1 Ce qu'est un type de cas

| **Élément** | **Rôle** |
|---|---|
| Nom | Libellé affiché aux utilisateurs (ex. « Patient non identifié ») |
| Famille | Personne vivante ou personne décédée ; détermine les champs et les précautions applicables |
| Champs affichés | Sélection parmi le **dictionnaire commun** de champs (DA-03) ; certains marqués minimaux pour pouvoir soumettre |
| Modèle de communiqué | Formulation type, avec l'en-tête de l'établissement |
| Motifs de clôture | Liste proposée à la clôture pour ce type |
| État | Actif ou inactif dans l'établissement |

Un type de cas ne peut utiliser **que des champs du dictionnaire commun**. Il est donc impossible de créer un type qui ferait saisir ou publier une donnée exclue (diagnostic, cause du décès, photographie…).

### 4.2 Catalogue par défaut

La plateforme est livrée avec un catalogue de départ. Chaque établissement active les types dont il a besoin, adapte leurs libellés et leurs modèles, et peut en créer d'autres à partir du dictionnaire commun.

| **Famille** | **Type de cas par défaut** | **Situation** | **Exemple de communiqué** |
|---|---|---|---|
| **Personne vivante** | Patient non identifié | Identité inconnue ; la personne ne peut pas la donner | « Un homme d'environ 40 ans, admis le … suite à un accident de la voie publique… » |
| | Patient identifié sans proche | Identité connue ; aucun proche présent ni joignable | « M. …, originaire de …, hospitalisé depuis le …, est sans nouvelles de sa famille… » |
| | Patient partiellement identifié | Seuls un surnom, un nom d'usage ou une provenance sont connus | « Une dame connue sous le nom de … » |
| | Patient rétabli non récupéré | Soins terminés ; aucun proche ne vient chercher la personne | « Mme …, dont l'état permet la sortie, attend ses proches… » |
| **Personne décédée** | Corps non identifié | Décès dans l'établissement ou corps déposé à la morgue ; identité inconnue | « Le corps d'un homme d'environ 30 ans, déposé le …, n'a pas été identifié… » |
| | Corps non réclamé ou abandonné | Identité connue ou supposée ; aucun proche ne s'est manifesté ou le corps a été laissé | « Le corps de M. …, décédé le …, n'a été réclamé par aucun proche… » |

<table>
<tbody>
<tr class="odd">
<td><p><strong>Règles propres à la famille « personne décédée »</strong></p>
<p>Aucune photographie du corps n'est publiée, ni prévue dans la plateforme au MVP.</p>
<p>Aucune information sur la cause du décès n'est saisie ni publiée ; seule une circonstance générale est autorisée (ex. « retrouvé sur la voie publique »).</p>
<p>La date de décès ou de dépôt et un délai éventuel au-delà duquel l'établissement prendra des dispositions peuvent figurer dans le communiqué, si l'établissement le décide et selon les règles en vigueur.</p>
<p>L'autorité ayant déposé le corps peut être notée en champ <strong>interne</strong>, jamais publiée.</p></td>
</tr>
</tbody>
</table>

### 4.3 Situations exclues ou à encadrer

| **Situation** | **Statut** | **Raison** |
|---|---|---|
| Avis de disparition émanant d'une famille | Hors périmètre | La plateforme ne publie que des cas détenus par l'établissement |
| Recherche d'une personne par la police | Hors périmètre | Relève des autorités |
| Mineur ou nouveau-né abandonné | À décider (D-02) | Implique en général les services sociaux et les autorités ; si un type est créé, il exigera une règle plus stricte |
| Communication générale de l'établissement (campagnes, avis) | Hors périmètre | Autre usage, autres outils |
| Cas impliquant une enquête en cours | À l'appréciation de l'établissement | La publication reste sa décision ; la plateforme ne la rend pas obligatoire |

## 5. Utilisateurs et rôles

### 5.1 Principe

Le modèle est volontairement simple et indépendant de l'organisation interne des établissements : **un établissement a des utilisateurs ; un utilisateur a un ou plusieurs rôles ; un rôle donne des permissions.** La plateforme ne connaît ni les fonctions, ni les services, ni les métiers du personnel.

Plusieurs utilisateurs peuvent avoir le même rôle, et un même utilisateur peut cumuler plusieurs rôles, par exemple Validation et Publication.

### 5.2 Rôles par défaut

Quatre rôles sont fournis. L'établissement peut les renommer, en créer d'autres en combinant les permissions, ou en désactiver.

| **Rôle** | **Permissions** |
|---|---|
| **Publication** | Ouvrir un cas, saisir les informations, préparer et soumettre un communiqué, publier une version approuvée, retirer une publication, enregistrer les retours, **examiner les propositions de correspondance**, clôturer ou suspendre un dossier |
| **Validation** | Approuver un communiqué ou le retourner pour correction ; consulter les dossiers |
| **Administration** | Gérer les utilisateurs et leurs rôles, les types de cas, les modèles, les contacts médias, les connexions aux réseaux |
| **Consultation** | Lire les dossiers et l'historique, sans modifier (coordonnées des appelants masquées) |

### 5.3 Règles associées

| **ID** | **Règle** |
|---|---|
| RP-D1 | Un établissement peut compter autant d'utilisateurs que nécessaire pour chaque rôle. |
| RP-D2 | Tout utilisateur ayant la permission de valider peut valider tout communiqué de son établissement ; la première décision fait foi. |
| RP-D3 | Tout utilisateur ayant la permission de publier peut publier toute version approuvée de son établissement ; la première publication fait foi. |
| RP-D4 | Par défaut, un utilisateur ne peut pas valider un communiqué qu'il a lui-même soumis, même s'il cumule les rôles. |
| RP-D5 | Un établissement n'ayant qu'un seul utilisateur habilité peut autoriser l'**auto-validation** ; elle est alors signalée dans l'historique de chaque communiqué concerné. |
| RP-D6 | Un utilisateur appartient à un seul établissement. |
| RP-D7 | L'éditeur de la plateforme gère les établissements et l'assistance technique ; il n'a pas accès au contenu des dossiers des établissements, sauf intervention d'assistance demandée et journalisée. |

### 5.4 Le superadmin (niveau plateforme)

Au-dessus des établissements, l'éditeur de la plateforme dispose d'un rôle **Superadmin**. Il ne participe à aucun communiqué. Il :

- valide l'inscription des établissements et peut suspendre un établissement ;

- règle les paramètres du moteur de correspondance (seuil, calendrier des relances, nombre maximal de tentatives) ;

- modère les demandes de recherche : il peut **désactiver** une demande abusive, frauduleuse ou en double ; il voit pour cela la description et les signalements, jamais les dossiers des établissements ;

- consulte les statistiques globales agrégées.

Toutes ses actions sont journalisées.

## 6. Le public (visiteurs)

Le public est la raison d'être de la plateforme : c'est parmi les visiteurs que se trouvent les proches, ou les personnes qui les connaissent. Le parcours du public fait donc **partie du périmètre**, au même titre que celui des utilisateurs des établissements.

### 6.1 Qui sont les visiteurs

Toute personne qui découvre un communiqué (partage, radio, affiche, portail) ou qui **cherche un proche** sans avoir vu d'avis. Le visiteur **n'a pas de compte** : la consultation est libre ; seule une demande de recherche exige la vérification de son numéro de téléphone.

### 6.2 Ce que le public peut faire

| **Action** | **Description** | **Statut** |
|---|---|---|
| Consulter un communiqué | Page publique propre à chaque communiqué publié : texte approuvé, établissement, référence, date, contact officiel | Dans le périmètre (MVP) |
| Parcourir et rechercher | Portail public listant les communiqués en cours, avec filtres (région, établissement, type de cas, période) et recherche dans les textes publiés | Dans le périmètre (MVP) |
| Contacter l'établissement | Bouton d'appel vers le numéro officiel ; itinéraire vers l'établissement | Dans le périmètre (MVP) |
| Transmettre une information | Formulaire court « J'ai une information » ; l'information arrive dans le dossier comme un retour | Dans le périmètre (MVP) |
| Partager | Boutons de partage (WhatsApp, Facebook, copie du lien) ; chaque partage renvoie vers la page publique | Dans le périmètre (MVP) |
| Déposer une demande de recherche | Dossier privé décrivant une personne recherchée, avec les coordonnées vérifiées du demandeur ; le système le rapproche des cas des établissements (section 7) | Dans le périmètre |
| Suivre sa demande | Accès par lien et code SMS : modifier la description, la marquer résolue, la retirer, la réactiver | Dans le périmètre |
| Être alerté des nouveaux communiqués | Abonnement par région, par SMS, WhatsApp ou e-mail | Évolution (D-08) |

### 6.3 Ce que le public ne peut pas faire

- Voir autre chose que le contenu **approuvé et publié** : aucune donnée interne, aucun retour, aucun historique.

- Voir un communiqué retiré ou un dossier clôturé : la page indique seulement « Cet avis n'est plus en cours ».

- Commenter publiquement sur la plateforme : les informations sont transmises en privé à l'établissement.

- Publier un avis visible du public ou créer un compte : une demande de recherche reste **privée**, n'est jamais publiée et n'est vue que par les établissements concernés par une correspondance.

- Obtenir une confirmation d'identité ou connaître le résultat d'une analyse : seul l'établissement, après ses propres vérifications, prend contact.

### 6.4 Règles associées

| **ID** | **Règle** |
|---|---|
| RP-V1 | Tout communiqué publié dispose automatiquement d'une page publique ; c'est la référence vers laquelle pointent tous les autres canaux. |
| RP-V2 | La page publique affiche exactement la version publiée ; à la correction, elle est remplacée ; au retrait ou à la clôture, son contenu disparaît. |
| RP-V3 | Une information transmise par le formulaire crée un retour dans le dossier et notifie les publicateurs ; elle n'est jamais visible du public. |
| RP-V4 | Les coordonnées laissées par un visiteur sont internes et servent uniquement à le recontacter pour ce cas. |
| RP-V5 | Le formulaire est protégé contre les abus (limitation des envois, contrôle anti-robot, vérification du téléphone selon D-07). |

## 7. Demandes de recherche et correspondance

### 7.1 Principe

Une famille qui cherche un proche ne sait pas dans quel établissement il se trouve, ni s'il a fait l'objet d'un avis. La demande de recherche inverse le mouvement : le visiteur décrit la personne une fois, et **le système compare cette description aux cas ouverts dans tous les établissements**, aujourd'hui et lors des semaines suivantes.

![Figure 2 — De la demande du visiteur à la vérification par l'établissement](images/be611f5cbbc5f116e19c70148b36000e238e6c55.png)

*Figure 2 — De la demande du visiteur à la vérification par l'établissement*

### 7.2 Contenu d'une demande

| **Partie** | **Contenu** | **Visibilité** |
|---|---|---|
| Demandeur | Nom, téléphone (vérifié par code SMS), e-mail facultatif, lien avec la personne recherchée, consentement | Révélé à un établissement uniquement lorsqu'un utilisateur juge une correspondance plausible |
| Personne recherchée | Champs du dictionnaire commun : nom, surnom, sexe, âge, origine, date des dernières nouvelles, dernier lieu connu (ville), signes descriptifs non médicaux, statut supposé (vivant, décédé, inconnu) | Montrée aux utilisateurs des établissements où une correspondance est proposée |
| Suivi | Référence, statut, nombre de tentatives, date de la prochaine analyse | Demandeur (statut seulement) et superadmin |

Pas de photographie au MVP : la plateforme ne fait aucune comparaison d'images ni reconnaissance faciale.

### 7.3 L'analyse de correspondance

- **Quand** : à la confirmation de la demande, puis lors de **relances espacées** (calendrier réglé par le superadmin, par exemple J+1, J+3, J+7, J+14, J+30, J+60, J+90). Chaque relance porte sur les cas apparus ou modifiés depuis la précédente.

- **Sur quoi** : les dossiers non clôturés des établissements actifs, y compris ceux qui ne sont pas encore publiés (D-10).

- **Comment** : un score calculé à partir de critères explicables (nom et surnom proches, sexe, âge, origine, chronologie, lieu, signes descriptifs) ; certains critères sont éliminatoires (sexe contraire, admission antérieure aux dernières nouvelles). Pas d'apprentissage automatique ni de biométrie au MVP. Le détail figure dans DA-03.

- **Résultat** : si un ou plusieurs cas dépassent le seuil, une **proposition de correspondance** est présentée aux utilisateurs en charge de l'établissement concerné, en commençant par la correspondance la plus forte, avec les critères qui concordent.

### 7.4 L'examen par l'établissement

| **Décision de l'utilisateur** | **Effet** |
|---|---|
| **Plausible** | Les coordonnées du demandeur sont révélées (action journalisée) ; l'utilisateur peut contacter directement le demandeur ; un retour est ajouté au dossier du cas |
| **Confirmée** | Après vérification par l'établissement : la demande passe à « Résolue », les relances s'arrêtent ; le dossier du cas peut être clôturé |
| **Non concordante** | Ce cas ne sera plus proposé pour cette demande ; les relances continuent sur les autres cas |

### 7.5 Arrêt des relances

Les relances s'arrêtent dès que l'une de ces conditions est remplie :

- la demande est **marquée résolue**, par un établissement ou par le demandeur ;

- le **nombre maximal de tentatives** est atteint (la demande passe à « Épuisée » ; le demandeur peut la réactiver une fois) ;

- le **superadmin désactive** la demande ;

- le **demandeur retire** sa demande.

### 7.6 Ce que reçoit le demandeur

Un SMS de confirmation avec la référence et un lien de suivi ; un rappel avant l'arrêt des relances. Il **n'est jamais informé automatiquement** d'une correspondance : c'est l'établissement qui l'appelle après examen. Cela évite les faux espoirs et laisse à l'établissement le temps de vérifier.

### 7.7 Risques et garde-fous

| **Risque** | **Garde-fou** |
|---|---|
| Une personne cherche à retrouver quelqu'un qui la fuit (violences) | L'établissement ne communique aucune information sur un patient vivant avant ses propres vérifications et, si le patient peut s'exprimer, sans son accord |
| Fausse demande (escroquerie, appropriation d'un corps) | Téléphone vérifié ; aucune donnée du cas montrée au demandeur ; vérifications d'identité et de parenté par l'établissement ; désactivation par le superadmin |
| Trop de propositions faibles pour les établissements | Seuil réglable, nombre maximal de propositions par analyse, exclusion des cas déjà jugés non concordants |
| Données d'une personne recherchée collectées sans son accord | Champs limités, finalité unique, durée de conservation courte, suppression à la clôture de la demande ; à faire valider juridiquement (D-13) |
| Faux espoirs | Aucune notification automatique de correspondance au demandeur |

### 7.8 Règles associées

| **ID** | **Règle** |
|---|---|
| RC-01 | Une demande n'est analysée qu'après vérification du téléphone du demandeur. |
| RC-02 | Une demande n'est jamais publiée ni visible d'autres visiteurs. |
| RC-03 | Seuls les utilisateurs d'un établissement où une correspondance est proposée voient la description de la personne recherchée, et seulement pour cette proposition. |
| RC-04 | Les coordonnées du demandeur ne sont révélées qu'à la décision « Plausible », et cette révélation est journalisée. |
| RC-05 | Une correspondance n'est qu'une piste : elle ne prouve ni une identité ni un lien de parenté. |
| RC-06 | Les relances s'arrêtent dans les conditions de la section 7.5. |
| RC-07 | Un cas jugé non concordant n'est plus proposé pour la même demande. |
| RC-08 | Le demandeur peut à tout moment modifier, retirer ou marquer résolue sa demande. |
| RC-09 | Les données d'une demande sont supprimées ou anonymisées après une durée fixée suivant sa clôture. |

## 8. Fonctions dans le périmètre

| **Domaine** | **Inclus** | **Exclu** |
|---|---|---|
| Établissements | Inscription vérifiée, espace isolé, identité visuelle (logo, en-tête, contact officiel), types de cas et modèles propres | Annuaire public des établissements |
| Utilisateurs | Comptes nominatifs, rôles cumulables et configurables, désactivation | Comptes pour le public ; organigramme ou fonctions du personnel |
| Dossiers | Ouverture selon un type de cas, informations disponibles, statuts, clôture | Dossier médical, parcours de soins, gestion de la morgue |
| Communiqués | Modèles, aperçu, versions, validation, PDF | Rédaction automatique par IA sans relecture |
| Publication | Publication directe sur les comptes officiels connectés, e-mail aux médias, partage assisté, impression | Publication automatique sans décision humaine ; comptes personnels |
| Retours | Enregistrement manuel (appels) et automatique (formulaire public), suite à donner, statut | Vérification d'identité |
| Demandes de recherche | Dépôt par un visiteur, analyse de correspondance par score explicable, relances espacées, examen par l'établissement, modération par le superadmin | Publication des demandes, reconnaissance faciale, notification automatique du demandeur |
| Espace public | Page publique par communiqué, portail des avis en cours, recherche, appel, formulaire d'information, partage | Comptes visiteurs, commentaires publics, consultation des avis clos |
| Pilotage | Tableau de bord, indicateurs agrégés, journal | Statistiques nationales publiques (évolution possible) |

## 9. Hors périmètre récapitulé

- Tout ce qui précède la décision de communiquer : urgences, admission, soins, dépôt à la morgue, circuits internes de signalement.

- Tout ce qui suit la clôture : vérification de parenté, remise, formalités, frais, inhumation.

- Tout registre **public** de personnes disparues : les demandes de recherche restent privées.

- Les échanges avec les systèmes de police, de gendarmerie ou d'état civil.

- Le dossier médical, les diagnostics, les traitements, la cause du décès.

- La reconnaissance faciale, la comparaison de photographies et toute conclusion automatique sur une identité : le moteur ne fait que proposer des pistes.

- Toute recherche publique portant sur des données non publiées (dossiers, informations internes, avis clos).

- Les comptes visiteurs, les commentaires publics et la publication d'avis par le public.

## 10. Décisions ouvertes

| **ID** | **Question** | **Recommandation** |
|---|---|---|
| D-01 | Les morgues non rattachées à un établissement de santé peuvent-elles s'inscrire ? | Non au MVP ; à réexaminer après le pilote |
| D-02 | Un type de cas pour les mineurs et nouveau-nés abandonnés est-il ouvert ? | Non au MVP ; si oui plus tard, double validation obligatoire et liste de champs réduite |
| D-03 | Qui vérifie les établissements qui s'inscrivent, et sur quelles pièces ? | L'éditeur, sur demande signée de la direction et contact officiel vérifié |
| D-04 | L'auto-validation est-elle permise par défaut ? | Désactivée par défaut, activable par un utilisateur ayant le rôle Administration |
| D-05 | Un communiqué peut-il mentionner un délai avant prise de dispositions pour un corps ? | Oui si l'établissement le décide ; formulation validée par lui |
| D-06 | Les établissements peuvent-ils créer librement leurs types de cas, ou seulement activer ceux du catalogue ? | Activer et adapter au MVP ; création libre (à partir du dictionnaire commun) après le pilote |
| D-07 | Le téléphone du visiteur est-il vérifié par code SMS avant l'envoi d'une information ? | Non au MVP (limitation des envois et anti-robot) ; à activer si des abus apparaissent |
| D-08 | Le public peut-il s'abonner aux nouveaux communiqués de sa région ? | Après le pilote, par WhatsApp ou SMS selon le coût |
| D-09 | Les pages publiques sont-elles visibles des moteurs de recherche ? | Oui pendant que l'avis est en cours ; retrait demandé aux moteurs à la clôture |
| D-10 | L'analyse porte-t-elle aussi sur les cas non encore publiés ? | Oui : la famille peut être retrouvée avant toute publication ; l'établissement peut refuser ce réglage |
| D-11 | Calendrier des relances et nombre maximal de tentatives | J0, J+1, J+3, J+7, J+14, J+30, J+60, J+90 ; 8 tentatives ; une réactivation possible |
| D-12 | Un nouveau cas déclenche-t-il immédiatement une analyse contre les demandes actives ? | Oui après le pilote ; au MVP, relances planifiées seulement |
| D-13 | Base légale de la collecte de données sur la personne recherchée | À faire valider au regard de la loi n° 2024/017 avant le pilote |
| D-14 | Durée de conservation d'une demande après sa clôture | 3 mois puis suppression ou anonymisation (proposition) |
