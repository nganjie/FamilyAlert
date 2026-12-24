# DA-01 — Analyse et simplification du processus

> Converti de [`originaux/DA-01_Analyse_et_simplification_du_processus.docx`](originaux/DA-01_Analyse_et_simplification_du_processus.docx), version 1.4. En cas d'écart avec [`decisions.md`](decisions.md), ce sont les décisions qui s'appliquent.

Family Alert — Plateforme de gestion des cas nécessitant une communication hospitalière

*Du processus actuel au processus cible le plus simple possible pour les utilisateurs de terrain*

| **Élément** | **Valeur** |
|---|---|
| Cible | Tout établissement de santé devant informer le public pour retrouver les proches d'un patient ou d'un défunt |
| Établissement pilote envisagé | Hôpital Laquintinie, Douala |
| Version | 1.4 — document de travail, à valider sur le terrain |
| Date | 07/11/2026 |
| Auteur | NGANJIE NZATSI Thede Reinel |
| Documents liés | Cahier des charges v1.0 ; DA-00 ; DA-01 ; DA-02 ; DA-03 |

## 1. Objet du document

Ce document analyse la manière dont l'établissement traite aujourd'hui les cas nécessitant une communication publique — quel que soit le type de cas (patient non identifié, patient sans proche, corps non réclamé, etc.) —, puis définit un processus cible **réduit au strict nécessaire** pour les utilisateurs et les responsables.

Il est le premier des trois documents d'analyse du projet :

| **Document** | **Question à laquelle il répond** |
|---|---|
| **DA-01** — Analyse et simplification du processus | Que fait-on aujourd'hui, qu'est-ce qui pèse sur les utilisateurs, et quel est le chemin le plus court ? |
| **DA-02** — Parcours utilisateurs et cas d'utilisation | Que voit et que fait chaque utilisateur, écran par écran ? |
| **DA-03** — Données, cycles de vie et règles de publication | Quelles données, quels statuts, quelles règles, et comment publier sur chaque canal ? |

<table>
<tbody>
<tr class="odd">
<td><p><strong>Objectif directeur</strong></p>
<p>L'outil ne sera adopté que s'il fait <strong>gagner du temps dès le premier cas</strong> et ne demande <strong>aucun effort supplémentaire</strong> par rapport à la pratique actuelle. Toute fonction qui ajoute une saisie sans retirer une tâche existante doit être remise en question.</p></td>
</tr>
</tbody>
</table>

<table>
<tbody>
<tr class="odd">
<td><p><strong>Terminologie</strong></p>
<p>La plateforme ne connaît que des <strong>utilisateurs</strong> et des <strong>rôles</strong> (DA-00, section 5). Par commodité, ce document appelle <strong>validateur</strong> tout utilisateur ayant le rôle Validation et <strong>publicateur</strong> tout utilisateur ayant le rôle Publication ; ce ne sont pas des fonctions dans l'établissement. Un même utilisateur peut cumuler les deux rôles, et chaque rôle peut être tenu par plusieurs utilisateurs.</p></td>
</tr>
</tbody>
</table>

### 1.1 Sources et niveau de certitude

Chaque élément de ce document est classé selon son origine, pour ne rien présenter comme acquis sans l'avoir vérifié :

| **Marqueur** | **Signification** | **Origine** |
|---|---|---|
| **Constaté** | Visible dans les documents disponibles | Les quatre communiqués transmis ; la page Facebook de l'établissement, sur laquelle des communiqués sont déjà publiés |
| **Rapporté** | Expliqué oralement, à confirmer par écrit | Entretien avec le chef de la Cellule de communication |
| **Hypothèse** | Supposé, à vérifier en priorité | Pratiques habituelles des cellules de communication |
| **Proposé** | Choix de conception à faire valider | Analyse du présent document |

## 2. Le processus actuel (reconstitué)

Le schéma ci-dessous reconstitue le traitement d'un cas tel qu'il peut être déduit des communiqués. Les étapes en orange sont celles où l'information est la plus susceptible de se perdre ou de ralentir. **Il doit être corrigé avec la Cellule de communication avant toute conception d'écran.**

Conformément à **DA-00**, l'étape 1 (signalement par un service ou dépôt à la morgue) et l'étape 7 (vérification d'identité) sont **hors périmètre** : elles sont décrites ici pour comprendre le contexte, mais la plateforme ne les outille pas. Elle commence à l'étape 2, lorsque l'établissement décide de communiquer.

![Figure 1 — Processus actuel reconstitué (hypothèses en orange)](images/9e6c119c194e0d1509e104fbb101bf171b6c0114.png)

*Figure 1 — Processus actuel reconstitué (hypothèses en orange)*

| **Étape** | **Acteur** | **Support probable** | **Statut** | **Ce qu'il faut confirmer** |
|---|---|---|---|---|
| 1\. Signalement du cas | Service de soins, urgences, morgue | Oral, téléphone, fiche papier | Hors périmètre | Qui alerte la Cellule ? Par quel moyen ? Quelles informations sont transmises ? |
| 2\. Recueil des informations | Cellule de communication | Cahier, notes | Hypothèse | Existe-t-il un registre ? Qui vérifie les informations ? |
| 3\. Rédaction du communiqué | Personne chargée de la rédaction | Traitement de texte | Constaté (format) | Existe-t-il un modèle officiel ? Combien de temps prend la rédaction ? |
| 4\. Validation | Responsable / Direction | Papier, oral, message | Rapporté | Qui signe ? Combien de niveaux ? Délai habituel ? |
| 5\. Diffusion | Cellule de communication | Facebook, radio, presse | Constaté (Facebook) | Quels canaux exactement ? Qui publie ? Envoi aux radios par quel moyen ? |
| 6\. Réception des appels | Cellule de communication | Téléphone officiel | Constaté (numéro dans les communiqués) | Les appels sont-ils notés ? Par qui, en dehors des heures ouvrables ? |
| 7\. Vérification | Services habilités | Rencontre avec les proches | Hors périmètre | Qui confirme l'identité ou le lien de parenté ? |
| 8\. Clôture | Cellule de communication | — | Hypothèse | Comment sait-on qu'un cas est résolu ? Le communiqué est-il retiré ? |

## 3. Irritants et risques identifiés

Les irritants ci-dessous sont des hypothèses fortes : ils se retrouvent dans la plupart des circuits manuels de ce type. Chacun est relié à la réponse que la plateforme doit apporter.

| **\#** | **Irritant probable** | **Conséquence** | **Réponse de la plateforme** |
|---|---|---|---|
| I-1 | La même information est recopiée plusieurs fois (note → document → Facebook → e-mail aux radios) | Perte de temps, fautes, versions différentes selon les canaux | Une seule saisie, réutilisée automatiquement partout (P1) |
| I-2 | Le validateur n'est pas toujours au bureau | Le communiqué attend ; le temps joue contre la famille | Validation depuis le téléphone, sur notification (P4) |
| I-3 | La diffusion se fait canal par canal, à la main | Oublis, publication tardive sur certains canaux | Publication en un clic sur tous les canaux connectés (P5) |
| I-4 | Les appels reçus ne sont pas toujours tracés | Information perdue si l'utilisateur change ou est absent | Bouton « Nouvel appel » en trois champs (P6) |
| I-5 | Aucune vue d'ensemble des cas en cours | Cas oubliés, relances non faites | Écran d'accueil « À faire » ; statuts calculés (P3) |
| I-6 | Risque de publier une information de trop | Atteinte à la vie privée du patient, risque juridique | Seuls les champs classés « publiables » peuvent apparaître ; approbation obligatoire (P7) |
| I-8 | Le public ne trouve l'avis que s'il passe par le bon canal au bon moment | Avis vite noyé dans le fil des réseaux ; proches non atteints | Page publique permanente pendant la recherche, portail consultable, partage facilité |
| I-9 | La seule façon de répondre est d'appeler aux heures ouvrables | Informations perdues le soir et le week-end | Formulaire disponible à toute heure ; retour enregistré automatiquement |
| I-10 | Les familles font le tour des hôpitaux et des morgues pour chercher un proche | Temps, coût et détresse ; recherches qui échouent si l'avis n'a pas été vu | Demande de recherche unique, rapprochée de tous les établissements, relancée dans le temps |
| I-7 | Un communiqué corrigé ou retiré reste en ligne ailleurs | Information erronée qui continue de circuler | Retrait propagé aux canaux connectés ; liste des retraits manuels restants |

## 4. Principes de simplification

Ces huit principes servent de **règles d'arbitrage** pendant toute la conception. Lorsqu'une demande de fonctionnalité les contredit, elle est soit reformulée, soit reportée.

| **Principe** | **Règle concrète** | **Exemple** |
|---|---|---|
| **P1 — Une seule saisie** | Une information n'est jamais tapée deux fois. | Le nom saisi dans la fiche alimente le communiqué, le visuel Facebook, le PDF et l'e-mail aux radios. |
| **P2 — Le formulaire est le communiqué** | Pas d'étape « rédaction » séparée : l'aperçu se met à jour pendant la saisie. | L'utilisateur remplit la fiche à gauche et voit le communiqué officiel se construire à droite. |
| **P3 — Le système fait l'administratif** | Référence, dates, statuts, historique et journal sont produits automatiquement. | Le dossier passe seul à « Diffusé » au moment de la publication. |
| **P4 — Valider où que l'on soit** | L'approbation tient sur un écran de téléphone, en deux boutons. | Le validateur reçoit un lien, lit le communiqué, appuie sur « Approuver ». |
| **P5 — Publier une fois, diffuser partout** | Une action unique déclenche tous les canaux choisis. | Facebook publié, e-mail envoyé aux radios, PDF prêt à imprimer, en un clic. |
| **P6 — Moins de choix, moins d'erreurs** | Listes, valeurs par défaut, trois champs obligatoires au maximum par action. | Un appel s'enregistre avec : canal, résumé, suite à donner. |
| **P7 — Sécurité invisible mais non contournable** | Les garde-fous ne demandent pas d'effort, mais ne peuvent pas être ignorés. | Le bouton « Publier » n'existe pas tant que la version n'est pas approuvée. |
| **P8 — Conçu pour le terrain** | Fonctionne avec une connexion faible et sur des postes modestes. | Sauvegarde automatique du brouillon ; pages légères ; reprise après coupure. |

## 5. Processus cible simplifié

Le processus cible ramène le travail des utilisateurs à **quatre étapes visibles**, auxquelles s'ajoute le parcours du **public**, qui se déroule sans compte entre la publication et le suivi. Tout le reste est fait par le système.

![Figure 2 — Processus cible : quatre étapes pour les utilisateurs, le parcours du public, le reste automatique](images/567efc052ff6f98d7d2bb429b53f7483bd2b147d.png)

*Figure 2 — Processus cible : quatre étapes pour les utilisateurs, le parcours du public, le reste automatique*

| **Étape** | **Qui** | **Ce que fait l'utilisateur** | **Ce que fait le système** | **Objectif de conception\*** |
|---|---|---|---|---|
| **1. Saisir** | Un publicateur | Choisit le type de cas, remplit une fiche courte, relit l'aperçu, clique « Envoyer pour validation ». | Crée la référence, sauvegarde en continu, construit le communiqué depuis le modèle, notifie le validateur. | ≤ 3 min de saisie |
| **2. Valider** | Un validateur (le premier disponible) | Ouvre la notification, lit, appuie sur « Approuver » ou « À corriger » (+ motif). | Fige la version approuvée, horodate la décision, prévient l'utilisateur. | ≤ 1 min de lecture |
| **3. Publier** | Un publicateur | Coche les canaux (pré-cochés selon les réglages), confirme une fois. | Met en ligne la page publique, publie sur les canaux connectés (avec le lien de cette page), envoie l'e-mail aux médias, génère PDF et visuel, enregistre liens et heures, passe le dossier à « Diffusé ». | 1 clic + 1 confirmation |
| **Public** | Visiteurs (sans compte) | Découvre l'avis (réseaux, radio, affiche, portail), lit la page publique, appelle, partage ou envoie « J'ai une information ». | Crée le retour dans le dossier, notifie les publicateurs, compte les consultations et les partages. | ≤ 1 min pour transmettre une information |
| **4. Suivre** | Un publicateur | Traite les retours arrivés par le formulaire ; enregistre les appels en trois champs ; clôture avec un motif choisi dans une liste. | Rattache le retour, passe le dossier à « En vérification », calcule les délais, propose le retrait des publications à la clôture. | ≤ 30 s par appel |

*\* Ces durées sont des **objectifs de conception** servant à juger les maquettes. Elles ne constituent pas un engagement et ne doivent pas être annoncées à l'établissement avant d'avoir été mesurées pendant le pilote.*

### 5.1 Le parcours inverse : la demande de recherche

En parallèle du parcours principal, un visiteur qui cherche un proche peut déposer une **demande de recherche privée**. Le système la rapproche automatiquement des cas ouverts dans tous les établissements, puis relance l'analyse à intervalles espacés tant que la demande n'est pas résolue, épuisée, retirée ou désactivée. Il ne présente que des pistes : l'établissement vérifie et contacte lui-même le demandeur.

![Figure 3 — Demande de recherche et analyse de correspondance](images/be611f5cbbc5f116e19c70148b36000e238e6c55.png)

*Figure 3 — Demande de recherche et analyse de correspondance*

| **Qui** | **Ce qu'il fait** | **Ce que fait le système** |
|---|---|---|
| Visiteur | Décrit la personne recherchée, donne ses coordonnées, valide le code SMS | Enregistre la demande, lance l'analyse, planifie les relances |
| Système | — | Calcule un score avec chaque cas ouvert ; présente les propositions dépassant le seuil à l'établissement le plus concordant |
| Utilisateur de l'établissement | Examine la proposition ; la juge plausible, confirmée ou non concordante ; appelle le demandeur | Révèle les coordonnées à la décision « Plausible », ajoute un retour au dossier, arrête les relances si la demande est résolue |
| Superadmin | Désactive une demande abusive ; règle seuil et calendrier | Journalise ; arrête les relances |

### 5.2 Cas particuliers pris en compte

- **Famille présentée avant la diffusion** : le dossier peut être clôturé directement depuis « Ouvert », sans publication.

- **Communiqué à corriger après publication** : une nouvelle version est créée ; elle repasse en validation ; à la publication, l'ancienne est retirée ou remplacée sur les canaux connectés.

- **Validateur absent** : tous les validateurs de l'établissement sont notifiés et le premier disponible décide ; une relance est envoyée après un délai configurable.

- **Canal en échec** (jeton expiré, coupure) : la publication réussit sur les autres canaux ; l'échec est affiché avec un bouton « Réessayer ».

- **Coupure de connexion pendant la saisie** : le brouillon est conservé et repris à la reconnexion.

## 6. Simplifications apportées au cahier des charges v1.0

Le cahier des charges v1.0 était volontairement complet. Pour l'adoption sur le terrain, les points suivants sont simplifiés ou réorientés. Ils devront être reportés dans une version 1.1 après validation.

| **Sujet** | **Cahier des charges v1.0** | **Proposition simplifiée** | **Gain pour l'utilisateur** |
|---|---|---|---|
| Rédaction | Étape « préparation du communiqué » distincte de la saisie | Fiche et communiqué sur le même écran, aperçu en direct | Une étape en moins |
| Validation | Vérification puis approbation (2 niveaux) | 1 niveau par défaut ; 2 niveaux activables par l'établissement | Un aller-retour en moins |
| Statuts du communiqué | 7 statuts | 6 statuts, dont 4 dans le parcours normal | Moins de notions à apprendre |
| Statuts du dossier | 10 statuts, changés à la main | 5 statuts, calculés automatiquement sauf « Clôturé » et « Suspendu » | Plus aucune mise à jour manuelle |
| Diffusion | Enregistrement manuel ; publication automatique reportée | **Publication directe** sur les canaux connectés ; enregistrement automatique ; saisie manuelle seulement pour les canaux non connectés | Fin de la diffusion canal par canal |
| Médias (radio, presse) | Envoi automatique reporté | Envoi d'un e-mail avec PDF et texte prêt à lire aux contacts médias enregistrés | Fin des envois un par un |
| Retours | 7 informations par retour | 3 champs obligatoires, le reste facultatif | Saisie possible pendant l'appel |
| Public | Portail public exclu ; le public n'apparaît qu'à travers les appels | Page publique par communiqué, portail des avis en cours, formulaire « J'ai une information », partage | Les informations du public arrivent seules dans le dossier ; moins de saisie d'appels |
| Demandes des familles | Hors périmètre (déclarations de disparition exclues) | Demande de recherche privée + analyse de correspondance + relances espacées | Les familles n'ont plus à deviner où chercher ; les établissements reçoivent des pistes déjà filtrées |
| Validation à distance | Non précisée | Écran mobile dédié, lien envoyé par notification | Plus d'attente du retour au bureau |

## 7. Publication directe sur les réseaux : principe et limites

La publication directe est le principal levier d'adoption : elle supprime la tâche la plus répétitive. Elle doit cependant rester compatible avec la règle fondamentale du projet : **aucune donnée de patient n'est rendue publique sans décision humaine**.

<table>
<thead>
<tr class="header">
<th><strong>Ce que fait la plateforme</strong></th>
<th><strong>Ce qu'elle ne fait jamais</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td><p>Publier sur la page officielle de l'établissement, <strong>au nom de l'établissement</strong></p>
<p>Publier uniquement la version approuvée, à la demande d'une personne habilitée</p>
<p>Adapter le format à chaque canal (texte, visuel, PDF, e-mail)</p>
<p>Retirer ou remplacer une publication sur demande</p></td>
<td><p>Publier automatiquement à la création d'un dossier ou à l'approbation sans clic</p>
<p>Publier sur un compte personnel</p>
<p>Publier des photos de patients (non activé, procédure spécifique requise)</p>
<p>Publier une donnée classée « interne »</p></td>
</tr>
</tbody>
</table>

Les possibilités réelles diffèrent selon les réseaux. Facebook permet la publication directe sur une Page ; WhatsApp ne propose pas d'interface officielle pour publier dans une chaîne, la plateforme y prépare donc un **partage assisté** en un geste. L'analyse détaillée canal par canal figure dans **DA-03, section 8**.

## 8. Mesurer la simplicité pendant le pilote

Les indicateurs suivants seront calculés automatiquement à partir du journal, sans saisie supplémentaire :

| **Indicateur** | **Calcul** | **Usage** |
|---|---|---|
| Délai création → publication | Heure de 1re publication − heure de création | Mesurer le gain réel ; repérer les blocages |
| Délai d'approbation | Heure de décision − heure de soumission | Juger l'utilité de la validation mobile |
| Taux de retour pour correction | Communiqués « À corriger » / communiqués soumis | Améliorer les modèles et l'aide à la saisie |
| Taux d'échec de publication par canal | Échecs / tentatives | Fiabilité des connexions |
| Consultations et partages par communiqué | Compteurs de la page publique | Mesurer la portée réelle des avis |
| Part des retours venant du formulaire | Retours formulaire / total des retours | Juger l'usage du parcours public |
| Demandes actives et taux de résolution | Demandes résolues / demandes déposées | Mesurer l'utilité réelle du moteur |
| Précision des propositions | Propositions jugées plausibles / propositions présentées | Régler le seuil et les poids des critères |
| Appels enregistrés par dossier diffusé | Retours / dossiers diffusés | Vérifier que le suivi est réellement utilisé |
| Durée de saisie d'un cas | Fin de saisie − ouverture de la fiche | Vérifier l'objectif de 3 minutes |

En complément : un court questionnaire après deux semaines d'usage (facilité perçue, tâches encore faites hors de l'outil, irritants restants).

## 9. Validation sur le terrain : démarche proposée

L'analyse doit être confrontée à la réalité avant tout développement. Démarche recommandée, en trois rencontres courtes :

1.  **Entretien de cadrage (45 min) avec le chef de la Cellule de communication** : corriger le schéma de la figure 1, répondre aux questions de la section 9.1, identifier le validateur et les canaux réellement utilisés.

2.  **Observation d'un cas réel, sans copie de données** : suivre le chemin d'un communiqué, noter les durées et les supports utilisés.

3.  **Test de maquettes cliquables (30 min)** avec un utilisateur et un validateur : leur faire traiter un cas fictif de bout en bout, chronométrer, noter les hésitations.

### 9.1 Questions prioritaires

| **\#** | **Question** | **Ce qu'elle décide** |
|---|---|---|
| Q1 | Qui rédige, qui valide et qui publie les communiqués aujourd'hui ? Combien de personnes pour chaque tâche ? | Rôles à attribuer et nombre d'utilisateurs par rôle |
| Q2 | Qui autorise la diffusion ? Est-il souvent hors du bureau ? | Nombre de niveaux de validation ; importance de la validation mobile |
| Q3 | Sur quels canaux publiez-vous ? Qui gère la page Facebook ? | Canaux à connecter en priorité ; qui fera la connexion |
| Q4 | Comment les radios et journaux reçoivent-ils les communiqués ? | Format et destinataires de l'envoi automatique |
| Q5 | Qui répond au numéro officiel, y compris la nuit et le week-end ? | Utilisateurs à prévoir ; besoin d'un accès mobile |
| Q6 | Comment savez-vous qu'un cas est résolu ? Retirez-vous le communiqué ? | Motifs de clôture ; règle de retrait |
| Q7 | Combien de cas traitez-vous par mois, environ ? | Dimensionnement ; coût éventuel des canaux payants |
| Q8 | De quel matériel et de quelle connexion disposent les utilisateurs ? | Contraintes techniques (P8) |
| Q9 | Comment la morgue communique-t-elle aujourd'hui sur les corps non identifiés ou non réclamés ? Existe-t-il un délai avant prise de dispositions ? | Modèles des types de cas « personne décédée » ; mention d'un délai |
| Q10 | Quelles situations, au-delà des exemples connus, vous amènent à rechercher des proches ? | Types de cas à activer ou à créer |

## 10. Décisions ouvertes

| **ID** | **Décision** | **Options** | **Recommandation** |
|---|---|---|---|
| D-01 | Nombre de niveaux de validation | 1 niveau / 2 niveaux | 1 niveau par défaut, 2 activables |
| D-02 | Qui peut publier après approbation | — | **Tranché** : tout utilisateur ayant le rôle Publication (DA-00, 5.3) |
| D-03 | Canaux connectés au pilote | Facebook, WhatsApp, e-mail médias, X… | Facebook + e-mail médias + partage WhatsApp + PDF |
| D-04 | Moyen de notification du validateur | E-mail / SMS / WhatsApp | SMS ou WhatsApp selon le coût, e-mail en secours |
| D-05 | Les services de soins ont-ils un compte ? | — | **Tranché** : non, le signalement interne est hors périmètre (DA-00, 3.1) |
| D-07 | Vérification du téléphone des visiteurs | Aucune / code SMS | Aucune au MVP, activable en cas d'abus |
| D-08 | Analyse sur les cas non publiés | Oui / non | Oui, refusable par l'établissement (DA-00, D-10) |
| D-06 | Retrait des publications à la clôture | Automatique proposé / manuel | Proposé à la clôture, confirmé par l'utilisateur |
