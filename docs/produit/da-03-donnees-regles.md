# DA-03 — Données, cycles de vie et règles de publication

> Converti de [`originaux/DA-03_Donnees_cycles_de_vie_et_regles_de_publication.docx`](originaux/DA-03_Donnees_cycles_de_vie_et_regles_de_publication.docx), version 1.4. En cas d'écart avec [`decisions.md`](decisions.md), ce sont les décisions qui s'appliquent.

Family Alert — Plateforme de gestion des cas nécessitant une communication hospitalière

*Ce que la plateforme enregistre, comment les statuts évoluent, et comment publier sur chaque canal en toute sécurité*

| **Élément** | **Valeur** |
|---|---|
| Cible | Tout établissement de santé devant informer le public pour retrouver les proches d'un patient ou d'un défunt |
| Établissement pilote envisagé | Hôpital Laquintinie, Douala |
| Version | 1.4 — document de travail, à valider sur le terrain |
| Date | 07/11/2026 |
| Auteur | NGANJIE NZATSI Thede Reinel |
| Documents liés | Cahier des charges v1.0 ; DA-00 ; DA-01 ; DA-02 ; DA-03 |

## 1. Objet du document

Ce document fixe les **règles du système** : les données manipulées et leur caractère public ou interne, les cycles de vie du communiqué et du dossier, les règles de gestion, et les conditions de publication directe sur chaque canal. Il complète **DA-01** (processus) et **DA-02** (parcours).

<table>
<tbody>
<tr class="odd">
<td><p><strong>Règle fondamentale</strong></p>
<p>Une donnée ne peut apparaître dans un communiqué que si elle est <strong>classée « publiable »</strong>, <strong>renseignée</strong> par un utilisateur et <strong>approuvée</strong> par une personne habilitée. Aucune de ces trois conditions n'est remplie automatiquement par le système.</p></td>
</tr>
</tbody>
</table>

## 2. Modèle des données

Le modèle est générique : un même logiciel sert tous les établissements de santé inscrits (DA-00), chacun ne voyant que ses propres données. Il repose sur trois notions configurables par chaque établissement : les **utilisateurs**, leurs **rôles** et les **types de cas** ; les **demandes de recherche** du public sont communes à la plateforme et rapprochées des dossiers de tous les établissements.

![Figure 1 — Entités principales et relations](images/5cc5a36deb4006c0e8c06ba7ce38795fb3970c8a.png)

*Figure 1 — Entités principales et relations*

| **Entité** | **Rôle** | **Remarques** |
|---|---|---|
| Établissement | Établissement de santé utilisateur (hôpital, clinique, centre de santé, morgue rattachée) | Type ; statut de vérification par l'éditeur ; en-tête, logo, contact officiel publié, réglages. Espace isolé (RG-16) |
| Utilisateur | Personne disposant d'un compte nominatif dans un seul établissement | Un ou plusieurs rôles ; désactivable, jamais supprimé (traçabilité) |
| Rôle | Ensemble nommé de permissions | Quatre rôles par défaut (Publication, Validation, Administration, Consultation) ; renommables ; d'autres peuvent être créés |
| TypeDeCas | Situation pour laquelle l'établissement recherche des proches | Sélection de champs du dictionnaire commun + modèle + motifs de clôture ; catalogue par défaut fourni (DA-00, section 4) |
| CanalConnecté | Compte de publication de l'établissement (page Facebook, liste médias…) | Autorisation d'accès chiffrée ; état actif / à reconnecter |
| Dossier | Un cas suivi | Référence unique ; rattaché à un type de cas ; statut calculé (section 5) |
| InfosPersonne | Informations sur la personne concernée | Une ligne par dossier ; chaque champ classé publiable ou interne |
| Communiqué | Texte destiné au public pour un dossier | Un dossier peut avoir plusieurs communiqués successifs (ex. relance) |
| Version | État figé d'un communiqué à un instant donné | Créée à chaque soumission ; non modifiable ; porte une empreinte du contenu |
| Décision | Approbation ou retour pour correction | Toujours rattachée à une version précise |
| Diffusion | Publication d'une version sur un canal | Heure, résultat, lien ; retrait éventuel |
| Retour | Appel, message ou visite après diffusion | Coordonnées de l'appelant internes |
| DemandeDeRecherche | Dossier privé déposé par un visiteur pour retrouver une personne | Coordonnées vérifiées du demandeur ; description selon le dictionnaire commun ; statut ; tentatives (section 11) |
| PropositionCorrespondance | Rapprochement entre une demande et un dossier | Score, critères concordants, décision de l'établissement |
| Journal | Trace de toute action sensible | Écrit par le système, non modifiable par les utilisateurs |

## 3. Dictionnaire des données

### 3.1 Classification

| **Classe** | **Définition** | **Exemples** |
|---|---|---|
| **Publiable (P)** | Peut figurer dans un communiqué si elle est renseignée et approuvée | Nom, surnom, sexe, âge, origine, date d'admission, circonstance générale, signes descriptifs non médicaux |
| **Interne (I)** | Ne peut jamais figurer dans un communiqué, quel que soit le modèle | Service d'origine, notes, coordonnées des appelants, motifs de décision, résumé des retours |
| **Exclue (X)** | Ne doit pas être saisie dans la plateforme au MVP | Diagnostic, traitement, résultats d'examens, cause du décès, numéro de pièce d'identité, photographie du patient ou du corps |

### 3.2 InfosPersonne

| **Champ** | **Type** | **Classe** | **Contrôle / remarque** |
|---|---|---|---|
| nom_prenoms | Texte (100) | P | Vide si inconnu ; jamais de valeur de remplissage (« inconnu », « X ») |
| surnom_nom_usage | Texte (60) | P | Saisi tel que rapporté ; le modèle l'introduit par « dit… » ou « connu sous le nom de… » |
| sexe | Liste : masculin, féminin, non déterminé | P | — |
| age_type | Liste : exact, estimé | P | Le communiqué indique « environ » si estimé |
| age_valeur / tranche | Entier ou liste de tranches | P | Plausibilité 0–120 |
| date_naissance | Date | P | Facultatif ; à n'utiliser que si nécessaire à l'identification |
| origine_geographique | Texte (100) | P | Ville, département ou région, tel que rapporté |
| date_admission | Date et heure | P | Famille « personne vivante » ; ne peut pas être dans le futur |
| date_deces_ou_depot | Date et heure + type (décès / dépôt) | P | Famille « personne décédée » ; ne peut pas être dans le futur |
| delai_dispositions | Date ou durée | P | Famille « personne décédée », facultatif ; uniquement si l'établissement a décidé de le mentionner ; formulation fixée dans le modèle |
| autorite_depot | Liste paramétrable + texte | I | Famille « personne décédée » ; autorité ayant déposé le corps ; jamais publié |
| circonstance_generale | Liste + texte court | P | Ex. accident de la voie publique, malaise sur la voie publique, retrouvé seul, retrouvé sur la voie publique ; aucune précision médicale ni cause de décès |
| signes_descriptifs | Texte (300) | P | Vêtements, objets, signes non médicaux ; aide à la saisie rappelant l'interdiction des détails médicaux |
| accompagnant_present | Oui / non | I | Sert à proposer le type de cas |
| service_origine | Liste paramétrable | I | Utile aux statistiques internes |
| notes_internes | Texte | I | Visible des seuls utilisateurs autorisés et validateurs |
| date_fin_soins | Date | P | Type « Patient rétabli non récupéré » ; facultatif |
| source_information | Liste : personne elle-même, document trouvé, témoin, service | I | Précise l'origine de chaque information lorsque c'est possible |

### 3.3 Dossier, communiqué et version

| **Entité.champ** | **Type** | **Remarque** |
|---|---|---|
| Dossier.reference | Texte généré | Format proposé : \[code établissement\]-\[année\]-\[n° séquentiel\], ex. LQ-2026-0142 ; unique ; jamais réutilisée |
| Dossier.type_de_cas | TypeDeCas | Choisi parmi les types actifs de l'établissement ; modifiable tant qu'aucune version n'est soumise |
| Dossier.statut | Calculé | Voir section 5 ; seuls « Clôturé » et « Suspendu » sont posés manuellement |
| Dossier.utilisateur_responsable | Utilisateur | Par défaut le créateur ; réattribuable à tout utilisateur ayant le rôle Publication |
| Dossier.motif_cloture | Liste + commentaire | Obligatoire à la clôture |
| Communiqué.modele | Modèle | Proposé par le type de cas ; modifiable |
| Communiqué.texte_libre | Texte | Ajustement de formulation par l'utilisateur ; ne peut pas insérer de champ interne |
| Version.numero | Entier | 1, 2, 3… par communiqué |
| Version.contenu_fige | Texte + données insérées | Copie exacte de ce qui sera publié |
| Version.empreinte | Empreinte cryptographique | Permet de prouver que la version publiée est celle qui a été approuvée |

### 3.4 Diffusion et retour

| **Entité.champ** | **Type** | **Remarque** |
|---|---|---|
| Diffusion.canal | CanalConnecté, page publique ou canal manuel | Page publique (toujours), Facebook, e-mail médias, WhatsApp (assisté), affichage, autre |
| Diffusion.mode | Liste : direct, assisté, déclaré | Direct = via interface du réseau ; assisté = action préparée puis confirmée ; déclaré = saisi après coup |
| Diffusion.resultat | Liste : réussi, échec, retiré | Le message d'erreur technique est conservé au journal |
| Diffusion.lien_externe | URL | Récupéré automatiquement pour les canaux directs |
| Retour.canal | Liste | Appel, message, visite, commentaire en ligne, formulaire public |
| Retour.origine | Liste : saisi par un utilisateur, formulaire public | Un retour du formulaire est créé par le système |
| Retour.lien_suppose | Liste | Formulaire public : famille, ami, voisin, collègue, autre |
| Retour.consentement | Date et heure | Formulaire public : obligatoire ; preuve du consentement au recontact |
| Retour.resume | Texte (500) | Obligatoire |
| Retour.suite | Liste | Rappeler, convoquer, transmettre au service, aucune |
| Retour.coordonnees | Texte | Facultatif, interne, masqué au rôle Lecteur |
| Retour.statut | Liste | Nouveau → À vérifier → Concluant / Non concluant |

### 3.5 Type de cas et rôle

| **Entité.champ** | **Type** | **Remarque** |
|---|---|---|
| TypeDeCas.nom | Texte (80) | Libellé affiché ; unique dans l'établissement |
| TypeDeCas.famille | Liste : personne vivante, personne décédée | Détermine les champs autorisés et les précautions de publication |
| TypeDeCas.champs | Liste de champs du dictionnaire + indicateur « minimal » | Les champs minimaux doivent être renseignés pour soumettre |
| TypeDeCas.modele | Modèle de communiqué | Formulation type avec emplacements de champs |
| TypeDeCas.motifs_cloture | Liste | Proposés à la clôture |
| TypeDeCas.origine | Liste : catalogue, établissement | Type fourni par la plateforme ou créé par l'établissement |
| TypeDeCas.actif | Oui / non | Seuls les types actifs sont proposés à l'ouverture d'un cas |
| Role.nom | Texte (60) | Renommable |
| Role.permissions | Liste | Ouvrir/modifier, soumettre, valider, publier, retirer, enregistrer retour, clôturer, consulter, administrer |
| Utilisateur.roles | Liste de rôles | Au moins un rôle ; cumul possible |

## 4. Cycle de vie du communiqué

![Figure 2 — États du communiqué](images/b533a4bded1ae525111a3ab66f8c97938b18acd2.png)

*Figure 2 — États du communiqué*

| **De** | **Vers** | **Action** | **Rôle requis** | **Condition** | **Effet automatique** |
|---|---|---|---|---|---|
| — | Brouillon | Création du dossier | Publication | — | Référence créée |
| Brouillon | À valider | Soumettre | Publication | Champs minimaux présents | Version figée ; validateur notifié |
| À valider | Approuvé | Approuver | Validation | N'est pas l'auteur (sauf auto-validation) ; pas déjà décidé par un autre validateur | Décision horodatée ; auteur notifié |
| À valider | À corriger | Retourner | Validation | Motif obligatoire | Auteur notifié |
| À corriger | À valider | Resoumettre | Publication | Champs minimaux présents | Nouvelle version |
| Approuvé | Publié | Publier | Publication | Empreinte inchangée ; pas déjà publiée par un autre publicateur | Diffusions enregistrées ; dossier « Diffusé » |
| Approuvé | Brouillon | Modifier le texte | Publication | Modification substantielle | Approbation annulée |
| Publié | Retiré | Retirer | Publication | Motif obligatoire | Retrait sur canaux directs ; liste des retraits manuels |
| Publié | Brouillon (nouvelle version) | Corriger | Publication | — | L'ancienne reste en ligne jusqu'à publication de la nouvelle |

Est considérée comme **substantielle** toute modification du contenu publié (texte, donnée insérée, contact). Seule une correction de mise en page sans effet sur le texte publié n'annule pas l'approbation ; en pratique, le système compare l'empreinte du contenu.

## 5. Cycle de vie du dossier

![Figure 3 — États du dossier (calculés sauf Clôturé et Suspendu)](images/48b082444635b0bca0805d678bd12367997a31e4.png)

*Figure 3 — États du dossier (calculés sauf Clôturé et Suspendu)*

| **Statut** | **Règle de calcul ou de passage** | **Visible sur l'accueil dans** |
|---|---|---|
| **Ouvert** | Dossier créé, aucune diffusion réussie | « À valider » ou « À publier » selon l'état du communiqué |
| **Diffusé** | Au moins une diffusion réussie et aucun retour « Nouveau » ou « À vérifier » | Liste des dossiers en cours |
| **En vérification** | Au moins un retour « Nouveau » ou « À vérifier » | « Appels à traiter » |
| **Clôturé** | Action manuelle avec motif | Archives (recherche) |
| **Suspendu** | Action manuelle avec motif (ex. attente d'une décision externe) | Liste des dossiers suspendus |

Une alerte « sans activité » est affichée sur l'accueil lorsqu'un dossier diffusé n'a reçu aucun retour ni action depuis un délai configurable (par exemple 7 jours), pour proposer une relance ou une clôture.

## 6. Règles de gestion

| **ID** | **Règle** |
|---|---|
| RG-01 | Chaque dossier possède une référence unique, jamais réutilisée. |
| RG-02 | La création d'un dossier n'entraîne aucune publication. |
| RG-03 | Une information inconnue reste vide ; aucune valeur de remplissage n'est acceptée ni générée. |
| RG-04 | Aucune publication sans version approuvée par une personne habilitée. |
| RG-05 | Toute version soumise est conservée, notamment chaque version diffusée. |
| RG-06 | Toute modification substantielle après approbation annule l'approbation. |
| RG-07 | Un retour du public ne confirme jamais une identité ; la vérification relève des services habilités. |
| RG-08 | Une donnée interne ne peut pas être insérée dans un communiqué, ni par modèle ni par texte libre. |
| RG-09 | L'accès aux fonctions et aux données dépend du rôle. |
| RG-10 | Les connexions, décisions, publications, retraits, clôtures, consultations de coordonnées et changements de droits sont journalisés. |
| RG-11 | La clôture n'entraîne aucune suppression immédiate. |
| RG-12 | Conservation et suppression suivent une politique approuvée par l'établissement ; les données sont anonymisées ou supprimées à l'échéance. |
| RG-13 | Un utilisateur ne peut pas approuver sa propre soumission, même s'il cumule les rôles Publication et Validation, sauf auto-validation autorisée par l'établissement ; l'auto-validation est alors signalée dans l'historique. |
| RG-14 | Les notifications ne contiennent aucune donnée relative au patient. |
| RG-15 | Les statistiques sont agrégées et ne montrent aucune donnée nominative. |
| RG-16 | Chaque donnée appartient à un seul établissement ; aucun utilisateur ne peut voir les données d'un autre établissement ; l'éditeur n'accède au contenu que pour une assistance demandée et journalisée. |
| RG-17 | Plusieurs utilisateurs peuvent tenir chaque rôle, et un utilisateur peut cumuler plusieurs rôles : pour une même version, la première décision de validation et la première publication font foi ; les autres utilisateurs en sont informés. |
| RG-19 | Un type de cas ne peut contenir que des champs du dictionnaire commun ; aucun champ libre supplémentaire ne peut être ajouté par un établissement. |
| RG-20 | La plateforme ne gère aucune fonction ni aucun service du personnel : seuls les rôles déterminent les permissions. |
| RG-21 | Le public n'a accès qu'au contenu des versions publiées de communiqués en cours ; aucune donnée interne, aucun retour ni historique n'est exposé. |
| RG-22 | Une demande de recherche n'est analysée qu'après vérification du téléphone du demandeur et n'est jamais publiée. |
| RG-23 | La description d'une demande n'est visible que par les utilisateurs d'un établissement destinataire d'une proposition, pour cette proposition. |
| RG-24 | Les coordonnées du demandeur ne sont révélées qu'à la décision « Plausible » ; la révélation est journalisée. |
| RG-25 | Les relances s'arrêtent si la demande est résolue, épuisée, retirée ou désactivée. |
| RG-26 | Un cas jugé non concordant n'est plus proposé pour la même demande. |
| RG-27 | Seul le superadmin peut désactiver une demande ; il ne voit pas les dossiers des établissements. |
| RG-18 | Un établissement ne peut publier qu'après vérification de sa qualité d'établissement de santé par l'éditeur. |

## 7. Données exclues et garde-fous de saisie

- Aucun champ n'est prévu pour les diagnostics, traitements, résultats d'examens ou numéros de pièce d'identité.

- Le champ « signes descriptifs » affiche un rappel : décrire des vêtements, objets ou signes visibles non médicaux uniquement.

- Le téléversement de photographies de patients est désactivé au MVP ; s'il est activé plus tard, il passera par une procédure et une autorisation spécifiques définies par l'établissement. Aucune photographie de corps n'est envisagée.

- Pour les corps (C4, C5), aucun champ ne permet de saisir la cause du décès.

- Le contact publié dans les communiqués est toujours le contact officiel configuré dans les réglages de l'établissement, jamais un numéro saisi lors de la préparation.

## 8. Publication directe : règles par canal

### 8.1 Faisabilité canal par canal (état vérifié en novembre 2026)

Les conditions d'accès aux interfaces des réseaux changent régulièrement ; ce tableau devra être revérifié avant le développement.

| **Canal** | **Possibilité technique** | **Conditions** | **Coût** | **Décision MVP** |
|---|---|---|---|---|
| **Page publique de la plateforme** | Page web propre à chaque communiqué, sur le portail | Aucune dépendance externe ; maîtrisée de bout en bout | Hébergement | **Direct, toujours actif** : canal pivot vers lequel pointent tous les autres |
| **Page Facebook** | Publication directe sur une Page via l'API Graph (texte, lien, image). Pas de publication sur un profil personnel. | Autorisation pages_manage_posts accordée par un administrateur de la Page. Pour des Pages tierces : examen de l'application par Meta et vérification de l'entreprise (quelques jours à plusieurs semaines). Pour un pilote, l'accès standard suffit si l'administrateur de la Page a un rôle sur l'application. | Gratuit | **Direct** |
| **E-mail aux médias** (radio, presse) | Envoi automatique du PDF et du texte prêt à lire | Liste de contacts validée par l'établissement ; adresse d'envoi au nom de l'établissement | Faible (service d'envoi) | **Direct** |
| **WhatsApp (chaîne ou groupes)** | Aucune interface officielle de Meta pour publier dans une chaîne. Des passerelles non officielles existent (connexion par QR code). | Passerelles non officielles : risque de blocage du numéro et dépendance à un tiers, déconseillé pour une institution. | — | **Assisté** : texte et visuel préparés, ouverture de WhatsApp en un geste |
| **Affichage** | PDF A4 officiel | — | Impression | **Assisté** |
| **X (Twitter)** | Publication directe possible | API payante à l'usage depuis février 2026 : environ 0,015 \$ par publication, environ 0,20 \$ si elle contient un lien | Faible au volume attendu | Option, si l'établissement utilise X |
| **Instagram** | Publication via le même écosystème Meta | Compte professionnel lié à la Page ; image obligatoire ; même examen Meta | Gratuit | Phase 2 |
| **Page LinkedIn** | Publication possible au nom d'une organisation | Accès à l'API de gestion de communauté soumis à approbation de LinkedIn | Gratuit | Hors MVP (pertinence faible) |

<table>
<tbody>
<tr class="odd">
<td><p><strong>Recommandation pour le pilote</strong></p>
<p>Démarrer avec <strong>page publique + Facebook en direct + e-mail aux médias + WhatsApp assisté + PDF avec QR code</strong>. C'est la combinaison qui couvre les canaux déjà utilisés par l'établissement, sans coût ni dépendance à une passerelle non officielle. Lancer la demande d'examen Meta dès le début du projet, car c'est le délai le plus long et le plus incertain.</p>
<p>Alternative à étudier : un service intermédiaire de publication déjà approuvé par Meta évite l'examen, mais fait transiter les communiqués par un tiers ; à n'envisager qu'après accord de l'établissement.</p></td>
</tr>
</tbody>
</table>

### 8.2 Format adapté à chaque canal

| **Canal** | **Format produit automatiquement** | **Source** |
|---|---|---|
| Page publique | Texte complet de la version publiée, en-tête, référence, contact, boutons appel / information / partage | Version approuvée |
| Facebook | Texte court (accroche + informations + contact officiel + lien vers la page publique) et visuel carré généré avec l'en-tête de l'établissement ; aucune photo de patient | Version approuvée |
| E-mail médias | Objet normalisé, texte prêt à lire à l'antenne, PDF officiel en pièce jointe | Version approuvée |
| WhatsApp | Texte formaté pour messagerie, visuel et lien vers la page publique | Version approuvée |
| Affichage | PDF A4 avec en-tête, référence, date et QR code vers la page publique | Version approuvée |

Tous les formats sont produits **à partir de la même version approuvée**, et l'aperçu de chacun est montré au validateur avant sa décision. Le validateur approuve donc ce qui sera réellement publié sur chaque canal.

### 8.3 Règles de publication

| **ID** | **Règle** |
|---|---|
| RP-01 | Le bouton « Publier » n'est disponible que pour une version approuvée dont l'empreinte n'a pas changé. |
| RP-02 | Une publication est toujours déclenchée par une personne habilitée ; il n'existe ni publication programmée ni publication automatique à l'approbation au MVP. |
| RP-03 | La publication se fait uniquement sur des comptes officiels de l'établissement, connectés par un de leurs administrateurs. |
| RP-04 | Chaque canal est traité indépendamment : l'échec de l'un ne bloque pas les autres ; chaque tentative est journalisée. |
| RP-05 | Le lien et l'heure de chaque publication directe sont enregistrés automatiquement ; les diffusions assistées sont enregistrées à la confirmation de l'utilisateur. |
| RP-06 | Un retrait ou une correction est appliqué automatiquement aux canaux directs ; les canaux assistés et les médias font l'objet d'une liste de retraits manuels à cocher. |
| RP-07 | Les autorisations d'accès aux réseaux sont chiffrées, jamais affichées, révocables ; la plateforme ne stocke aucun mot de passe de réseau social. |
| RP-08 | Les publications invitent à utiliser le numéro officiel ou le formulaire de la page publique plutôt qu'à commenter ; la lecture et la modération des commentaires sont prévues en phase 2. |
| RP-09 | Toute publication crée ou met à jour la page publique du communiqué ; ce canal ne peut pas être décoché. |
| RP-10 | Le portail et la recherche publique ne portent que sur le contenu des versions publiées de communiqués en cours. |
| RP-11 | Au retrait ou à la clôture, la page publique ne conserve que la mention « Cet avis n'est plus en cours » et le contact officiel ; son retrait des moteurs de recherche est demandé (selon D-09 de DA-00). |
| RP-12 | Une information du formulaire public crée un retour d'origine « formulaire public », statut « Nouveau » ; elle n'est jamais affichée publiquement. |
| RP-13 | Le formulaire exige le consentement au recontact ; les coordonnées collectées ne servent qu'à ce cas et suivent la durée de conservation des retours. |
| RP-14 | Les statistiques publiques éventuelles (nombre d'avis, de proches retrouvés) sont agrégées et ne permettent d'identifier personne. |

## 9. Sécurité et confidentialité

| **Domaine** | **Mesure minimale au pilote** |
|---|---|
| Accès | Comptes nominatifs ; mot de passe robuste haché ; vérification par code pour les validateurs sur téléphone ; déconnexion après inactivité |
| Transport et stockage | HTTPS obligatoire ; autorisations des réseaux et sauvegardes chiffrées ; fichiers dans un espace privé sans lien public permanent |
| Traçabilité | Journal non modifiable des actions listées en RG-10 |
| Séparation des établissements | Chaque donnée rattachée à un établissement ; contrôle systématique côté serveur |
| Espace public | Limitation des envois du formulaire par appareil et par période ; contrôle anti-robot ; aucune donnée personnelle des visiteurs collectée hors formulaire ; mesure d'audience sans traceur publicitaire |
| Demandes de recherche | Vérification du téléphone, limitation du nombre de demandes par numéro, signalement au superadmin, journal des révélations de coordonnées, suppression ou anonymisation après la durée de conservation |
| Continuité | Sauvegardes quotidiennes et test de restauration avant le pilote |
| Cadre juridique | Vérification au regard de la loi camerounaise n° 2024/017 sur la protection des données à caractère personnel et des règles de l'établissement ; aucune donnée réelle avant autorisation formelle |

## 10. Points à valider avec l'établissement

- Types de cas à activer, champs publiables et formulations types pour chacun, y compris les cas de la morgue.

- Liste des circonstances générales autorisées et des motifs de clôture.

- Canaux à connecter au pilote et personne administratrice de la page Facebook.

- Liste des contacts médias et texte d'accompagnement des e-mails.

- Délais : relance du validateur, alerte « sans activité ».

- Texte de consentement du formulaire public et message de confirmation au visiteur.

- Politique de retrait des publications à la clôture.

- Durée de conservation des dossiers et des coordonnées des appelants.

## 11. Demandes de recherche et moteur de correspondance

### 11.1 Dictionnaire : demande de recherche

| **Champ** | **Type** | **Remarque** |
|---|---|---|
| reference | Texte généré | Format proposé : DR-\[année\]-\[n°\] |
| demandeur_nom | Texte (100) | Interne |
| demandeur_telephone | Téléphone vérifié | Interne ; révélé seulement à la décision « Plausible » |
| demandeur_email | E-mail | Facultatif ; interne |
| lien_avec_personne | Liste | Famille, ami, voisin, collègue, autre |
| consentement | Date et heure | Obligatoire |
| statut_suppose | Liste : vivant, décédé, inconnu | Restreint les familles de types de cas comparées ; « inconnu » compare tout |
| nom_prenoms, surnom, sexe, age, origine_geographique, signes_descriptifs | Champs du dictionnaire commun | Mêmes types et contrôles que pour un dossier |
| date_dernieres_nouvelles | Date | Sert au critère chronologique |
| dernier_lieu_connu | Ville / région | Sert au critère de lieu |
| statut | Liste | À confirmer, Active, Résolue, Épuisée, Retirée, Désactivée |
| tentatives / tentatives_max | Entiers | Maximum réglé par le superadmin (D-11 de DA-00) |
| derniere_analyse / prochaine_analyse | Dates | Calculées selon le calendrier |
| reactivation_utilisee | Oui / non | Une seule réactivation après épuisement |
| motif_fin | Liste + texte | Résolution, retrait, désactivation (motif du superadmin) |

### 11.2 Dictionnaire : proposition de correspondance

| **Champ** | **Type** | **Remarque** |
|---|---|---|
| demande / dossier | Références | Un couple demande-dossier n'apparaît qu'une fois |
| score | Entier 0–100 | Calculé à l'analyse |
| criteres | Liste (critère, concordance, points) | Affichée à l'utilisateur pour expliquer le score |
| statut | Liste | Proposée, Plausible, Confirmée, Non concordante, Expirée |
| decideur / date / motif | Utilisateur, date, texte | Pour chaque décision |
| coordonnees_revelees_le / par | Date, utilisateur | Trace de la révélation des coordonnées |

### 11.3 Cycle de vie de la demande

![Figure 4 — États d'une demande de recherche](images/499ab572e76df3c890d48fc4d15d5ba62bdc5b9c.png)

*Figure 4 — États d'une demande de recherche*

Une proposition passe de **Proposée** à **Plausible**, puis **Confirmée** ; ou de Proposée ou Plausible à **Non concordante**. Elle devient **Expirée** si la demande est close avant toute décision ou si le dossier est clôturé.

### 11.4 Calcul du score (proposition à calibrer pendant le pilote)

| **Critère** | **Comparaison** | **Points / effet** |
|---|---|---|
| Sexe | Identique, ou « non déterminé » d'un côté | **Éliminatoire** si contraire |
| Famille | Statut supposé de la demande et famille du type de cas | **Éliminatoire** si incompatible (sauf « inconnu ») |
| Chronologie | Date d'admission, de décès ou de dépôt par rapport aux dernières nouvelles | **Éliminatoire** si nettement antérieure ; jusqu'à 10 points si proche |
| Nom et prénoms | Similarité orthographique et phonétique, ordre des noms indifférent | Jusqu'à 35 points |
| Surnom / nom d'usage | Similarité avec le surnom ou l'un des noms | Jusqu'à 15 points |
| Âge | Écart entre âges ou tranches | 15 points si ≤ 5 ans ; 7 si ≤ 10 ans ; éliminatoire au-delà de 15 ans |
| Origine géographique | Même localité ou même région | 10 / 5 points |
| Lieu | Dernier lieu connu et ville de l'établissement | Jusqu'à 10 points selon la proximité |
| Signes descriptifs | Mots-clés communs (vêtements, objets, signes visibles) | Jusqu'à 5 points |

- **Seuil de proposition** : 60 points par défaut, réglable par le superadmin.

- **Limite** : au plus 3 propositions par analyse et par demande, dans l'ordre décroissant des scores ; un établissement reçoit au plus une proposition par demande et par analyse.

- **Absence d'information** : un champ vide d'un côté ne rapporte ni ne retire de points ; le score est rapporté au total des critères comparables, pour ne pas pénaliser les cas non identifiés.

- **Explicabilité** : chaque proposition affiche les critères qui concordent et ceux qui divergent ; aucun score n'est présenté sans explication.

### 11.5 Calendrier des relances

Par défaut : analyse à l'activation (J0), puis J+1, J+3, J+7, J+14, J+30, J+60 et J+90, soit 8 tentatives. Chaque relance compare la demande aux dossiers créés ou modifiés depuis la précédente. Un complément de description par le demandeur déclenche une analyse sur l'ensemble des dossiers ouverts sans consommer de tentative. Les analyses sont exécutées en tâche de fond, en dehors des heures de forte activité.

### 11.6 Conditions d'arrêt

| **Condition** | **Déclencheur** | **Statut de la demande** |
|---|---|---|
| Résolution | Proposition confirmée par un établissement, ou demandeur « J'ai retrouvé la personne » | Résolue |
| Tentatives épuisées | Compteur égal au maximum | Épuisée (réactivable une fois) |
| Retrait | Demandeur | Retirée |
| Désactivation | Superadmin, avec motif | Désactivée |

## Annexe — Sources consultées pour la section 8

- Postproxy, « Facebook Graph API Posting: Developer Guide » — postproxy.dev/blog/facebook-graph-api-posting-guide

- TimeToPost, « How to Post to a Facebook Page With the API (2026) » — timetopost.co/blog/how-to-post-to-facebook-page-api

- Ayrshare, « Facebook API » — ayrshare.com/facebook-api

- Whapi.Cloud, « WhatsApp Channels API automation » — whapi.cloud/blog/whatsapp-channel-api-automation

- Documentation X, tarification de l'API — docs.x.com/x-api/getting-started/pricing ; synthèse : posteverywhere.ai/blog/x-twitter-api-pricing ; opentweet.io/cheapest-way-to-post-to-twitter-programmatically

- Microsoft Learn, LinkedIn Community Management API — learn.microsoft.com/en-us/linkedin/marketing/community-management/community-management-overview

- Upload-Post, « How to post to a LinkedIn company page through the API » — upload-post.com/how-to/post-to-linkedin-company-page-api
