# Décisions

Décisions du propriétaire prises après la version 1.4 des documents d'analyse. Elles l'emportent sur les DA.

## Tranchées

| # | Date | Sujet | Décision | Effet sur les DA |
| --- | --- | --- | --- | --- |
| P-01 | 2026-12-24 | Stack | Backend .NET 10, PostgreSQL, frontend Angular 22 | — |
| P-02 | 2026-12-24 | Moteur de correspondance | Réalisé en dernier | DA-00 §7 et DA-03 §11 reportés à la fin de la feuille de route |
| P-03 | 2026-12-24 | Rendu côté serveur | Aucun | Voir « Conséquences acceptées » |
| P-04 | 2026-12-24 | Consentement du patient | Aucun champ dédié dans la fiche | DA-03 §3.2 inchangé |
| P-05 | 2026-12-24 | Mineurs | Aucun blocage automatique selon l'âge | D-02 de DA-00 inchangé : pas de type de cas dédié au MVP |
| P-06 | 2026-12-24 | Aperçu des liens partagés | Pas de page d'aperçu dédiée | Voir « Conséquences acceptées » |
| P-07 | 2026-12-24 | Correction d'un avis publié | Le statut est porté par la **version** : la version publiée reste en ligne pendant que la suivante est préparée et validée | Précise DA-03 §4 |
| P-08 | 2026-12-24 | Clôture ou suspension | La page publique est masquée aussitôt ; le retrait des autres canaux est proposé à l'utilisateur | Précise DA-01 D-06, DA-02 §4.5 et RP-11 ; complète DA-03 §5 pour la suspension |
| P-09 | 2026-12-24 | Dépôt | Public, documents d'analyse compris | — |
| P-10 | 2026-12-24 | Connexion | Code par e-mail à la première connexion sur un appareil, pour le superadmin et pour qui valide, publie ou administre. Fin après 60 minutes sans activité, ou 7 jours sur un appareil personnel | Tranche O-02 (DA-03 §9) |
| P-11 | 2026-12-26 | Types de cas | Six types du catalogue, à activer et à adapter ; aucun type ni champ libre. Un passage du modèle dont une information manque disparaît. Aucun numéro de téléphone dans un modèle. Pour un décès, la circonstance se limite au lieu de découverte | Précise DA-00 §4.2, DA-02 §6 et DA-03 §3 |
| P-12 | 2026-12-26 | Dossiers et avis | Référence `HL-2026-0142`. Le texte suit la fiche tant qu'il n'est pas ajusté à la main. L'envoi est refusé si le texte ajusté contient la valeur d'un champ interne ou un numéro de téléphone ; le validateur sait que le texte a été ajusté. Un avis envoyé peut être repris tant qu'il n'est pas décidé | Tranche O-04 ; précise DA-02 §4.1 et DA-03 §3.3 |
| P-13 | 2026-12-26 | Validation | Un seul niveau de validation. L'auteur ne valide pas son avis, sauf si l'administrateur l'autorise ; le dossier l'indique alors. Motif obligatoire pour un retour. Un avis approuvé fige la fiche ; le reprendre annule l'approbation. Notifications : « À faire » dans l'application et e-mail, avec une relance après 2 heures, sans donnée de patient | Tranche O-03 ; précise P-12, DA-02 §4.2 et §8 |
| P-14 | 2026-12-26 | Publication | Adresse `/avis/{code}`, au code tiré au hasard et gardé d'une version à l'autre. Un avis en ligne reste visible pendant la correction ; retirer un avis exige un motif. Les avis d'un établissement suspendu ne sont plus visibles. Le portail filtre par situation, vivante ou décédée, et non par type de cas | Précise P-07, DA-02 §4.3, §4.6 et §4.9, RP-11 |
| P-15 | 2026-12-26 | Retours et clôture | Un retour concluant propose la clôture, sans jamais la décider. Un dossier est actif, suspendu ou clôturé ; il reste actif si son avis est retiré. La suspension masque l'avis, la reprise le remet en ligne avec le même texte. La clôture retire l'avis ; après une réouverture, il repasse par la validation. Les coordonnées d'un appelant s'affichent à la demande, et chaque consultation est journalisée | Tranche O-05 et O-06, précise P-08, DA-02 §4.4, §4.5 et §4.11, DA-03 §5 |
| P-16 | 2026-12-26 | Diffusion | Affiche PDF, e-mail aux médias et partage WhatsApp, seulement pour un avis en ligne et avec son texte exact. L'affichage et le partage se confirment d'un clic. Quand un avis change ou quitte le site, le dossier liste où il circule encore ; la consigne aux médias part à la demande. Pas d'image sur WhatsApp | Précise DA-02 §4.3 et §4.5, DA-03 §8 |
| P-17 | 2026-12-26 | Pilotage | Les consultations et partages sont comptés par avis et par jour, sans rien garder du visiteur : les chiffres sont indicatifs. Les délais sont des médianes. Le journal se lit dans les réglages. Un avis en ligne sans retour ni action depuis 7 jours (réglable) est signalé. Le superadmin ne voit que des totaux. La durée de saisie n'est pas mesurée | Précise DA-01 §8, DA-03 §5, RG-10, RG-15 |
| P-18 | 2026-12-26 | Moteur de correspondance | Le score est rapporté à 60 points au moins, et un nom d'un seul mot compte peu : un âge, une ville et une période semblables ne suffisent pas. Chaque analyse relit tous les dossiers ouverts ; un dossier nouveau ou modifié est comparé environ dix minutes après. Une piste n'est jamais une identification : l'établissement la juge plausible, voit alors les coordonnées du demandeur, puis confirme ou écarte. Les données d'une demande sont effacées 90 jours après sa fin. Sans fournisseur de SMS, le formulaire reste fermé | Tranche O-08, O-09 et O-10 ; précise DA-00 §7 et DA-03 §11 |
| P-19 | 2026-12-27 | Mise en ligne | Trois conteneurs sur un serveur, un seul domaine, HTTPS par le Nginx du serveur. Sauvegarde chiffrée chaque jour, gardée 30 jours et copiée ailleurs ; la clé qui la relit n'est jamais sur le serveur. Aucune trace des adresses visitées. SMS par Twilio, inactif sans compte | Précise DA-03 §9 |
| P-20 | 2026-12-29 | Base en production | Pas de conteneur PostgreSQL propre à FamilyAlert : une base et un utilisateur réservés, dans le conteneur existant du serveur | Remplace « trois conteneurs » de P-19 |
| P-21 | 2026-12-29 | Adresses en production | Un sous-domaine pour le site, un autre pour l'API, renseigné dans `environment.prod.ts` | Remplace « un seul domaine » de P-19 |
| P-22 | 2026-12-29 | Superadmins | Gérés par une commande du serveur, sans e-mail. La connexion qui suit, dans les 15 minutes, est dispensée de code | Complète P-10 : qui peut lancer la commande a déjà accès à la base |
| P-23 | 2026-12-29 | Ajout d'un établissement | Le superadmin peut ajouter un établissement sans demande en ligne. Il est actif aussitôt, avec le même contrôle : la demande signée par la direction | Complète D-03 de DA-00 |

## Conséquences acceptées

| Décision | Conséquence | Suite |
| --- | --- | --- |
| P-04 | La plateforme ne garde aucune trace de l'accord d'un patient en état de s'exprimer. Le validateur est le seul contrôle avant publication. | À confirmer avec l'établissement et un juriste avant toute donnée réelle |
| P-05 | Un mineur peut être saisi sous un autre type de cas, puis publié. | À confirmer avec l'établissement et un juriste avant toute donnée réelle |
| P-03, P-06 | Les liens partagés sur WhatsApp et Facebook ont un aperçu identique pour tous les avis. | — |
| P-03 | Une page masquée répond toujours 200 : son retrait des moteurs de recherche (D-09 de DA-00) repose sur une balise `noindex` posée par le navigateur. | Fait : `noindex` sur une page fermée ou inconnue. Un avis fermé sort aussi de `/sitemap.xml` |

DA-03 §9 interdit déjà toute donnée réelle avant autorisation formelle.

## À trancher

Points relevés à la lecture des DA. Chacun sera réglé dans la spec indiquée.

| # | Point | Spec |
| --- | --- | --- |
| O-01 | Nombre de validateurs, délais, matériel, canaux réels : questions Q1 à Q10 de DA-01 | avant toute donnée réelle. Les types et les textes fournis sont une proposition, à relire par l'établissement pilote |
| O-07 | Durée de conservation des dossiers et des coordonnées ; lieu d'hébergement ; conformité à la loi n° 2024/017 | avant toute donnée réelle ; l'effacement sera fait dans `conservation` |
| O-11 | Contrat avec Twilio, déjà branché, ou autre fournisseur de SMS ; sans compte, les demandes de recherche restent fermées | avant d'ouvrir les demandes |
| O-12 | Demandes de recherche au regard de la loi n° 2024/017 : accord du demandeur, données d'une personne qui n'a rien demandé, durée de 90 jours | avant d'ouvrir les demandes |
