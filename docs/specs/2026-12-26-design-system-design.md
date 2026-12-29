# Design — Système de design

Date : 2026-12-26
Statut : Implémentée
Dépend de : `comptes-etablissements`
Branche : `feature/design-system`
Plan : [`docs/plans/2026-12-26-design-system.md`](../plans/2026-12-26-design-system.md), qui précise certains choix

## Objectif

Donner à FamilyAlert une interface **moderne, claire et accueillante**, identique dans ses trois espaces, conçue à la fois pour le **web** et pour le **mobile**. Les écrans existants sont habillés, et chaque fonctionnalité suivante se construit avec les mêmes éléments.

Références : DA-01 (P1 à P8), DA-02 §7 (ERG-01, 02, 04, 05, 06, 08 et 09), exigences d'usage de [`FRONTEND.md`](../FRONTEND.md).

## État actuel

- `src/styles.scss` : une seule feuille provisoire, avec des couleurs en dur.
- `app/shared/components/` : champ, mot de passe, confirmation, pagination, coque d'espace, sans style propre.
- Écrans existants : accueil public provisoire, inscription d'un établissement, connexion, activation, mot de passe, accueil et réglages de l'établissement, établissements et compte du superadmin.
- Ni police ni icônes installées.

La **maquette Figma** « FamilyAlert — Maquette » (page « Maquette ») montre 15 écrans en web et en mobile, et l'affiche A4. Le propriétaire a retenu ce style le 2026-12-26. Elle sert de référence visuelle ; en cas d'écart, cette spec l'emporte.

## Décisions

Validées par le propriétaire le 2026-12-26.

| # | Question | Décision | État |
| --- | --- | --- | --- |
| S1 | Style | Celui de la maquette : cartes blanches arrondies sur fond vert très pâle, icônes colorées, vert comme couleur principale | validée |
| S2 | Web et mobile | Chaque écran est conçu dans les deux formats | validée |
| S3 | Forme du mobile | **Le même site Angular**, adapté au téléphone. Aucune application à installer | validée |
| S4 | Police | **Figtree**, servie par le site (licence libre OFL), graisses 400 à 700. Aucun appel à Google Fonts | validée |
| S5 | Icônes | **Lucide** (paquet `lucide`), importées une par une | validée |
| S6 | Bibliothèque de composants | **Aucune.** Éléments natifs du navigateur (`<dialog>`, `<select>`, `<input type="date">`), habillés par le système : plus légers et accessibles | validée |
| S7 | Thème sombre | Pas maintenant. Toutes les couleurs passent par des jetons, ce qui permettra de l'ajouter | validée |
| S8 | Arrondis | 8 à 24 px selon l'élément, comme dans la maquette | validée |
| S9 | Menus | Ils ne montrent que les pages **qui existent** et que l'utilisateur peut ouvrir. Chaque fonctionnalité ajoute son entrée | validée |
| S10 | Catalogue | Une page `/catalogue` montre tous les composants et leurs états, **en développement seulement** ; elle est absente du site publié | validée |
| S11 | Logo | Logo provisoire de la maquette (cœur et mains sur carré vert), remplaçable en un seul endroit | validée |

## Périmètre

### A. Données

Aucune : ni entité, ni migration, ni changement de l'API.

### B. Jetons

Dans `src/styles/`. Un composant n'utilise jamais une couleur, une taille de texte ou un arrondi en dur.

**Couleurs**

| Jeton | Valeur | Usage |
| --- | --- | --- |
| `background` | `#EAF2F0` | Fond de page |
| `surface` | `#FFFFFF` | Cartes, menus, champs |
| `surface-soft` | `#F4F8F7` | Zone en retrait dans une carte |
| `ink` | `#14231F` | Texte principal |
| `ink-muted` | `#5A6B66` | Texte secondaire |
| `line` | `#DFE8E5` | Séparateurs décoratifs |
| `control-line` | `#74847F` | Bord des champs et des cases |
| `brand` | `#097568` | Action principale, élément actif, lien |
| `brand-strong` | `#086358` | Survol et appui de l'action principale |
| `brand-soft` | `#DDF3EE` | Fond de l'élément actif |
| `danger` / `danger-soft` | `#B3261E` / `#FDECEA` | Erreurs et actions qui coupent un accès |

**Couleurs de repère**, toujours par paire (texte ou icône, sur fond pâle) :

| Jeton | Texte | Fond | Étape |
| --- | --- | --- | --- |
| `teal` | `#097568` | `#DDF3EE` | En ligne, vérifié |
| `amber` | `#855600` | `#FFF1CC` | À valider, invitation envoyée |
| `sky` | `#1F5FAE` | `#E3EFFD` | À publier, nouveau |
| `coral` | `#BA3D17` | `#FFEBE3` | À corriger, en vérification, appels |
| `neutral` | `#5A6B66` | `#F4F8F7` | Clôturé, avis de décès |

- Texte : contraste d'au moins **4,5:1** sur le fond où il est posé. Bord d'un champ : au moins **3:1**. Le vert, le corail et le bord des champs ont été légèrement foncés dans la maquette pour respecter ces seuils.
- Une étape se lit toujours par son **texte**, jamais par sa seule couleur.
- Un avis de décès n'utilise que `neutral`, sans couleur vive.

**Textes** (Figtree)

| Jeton | Taille / interligne | Graisse | Usage |
| --- | --- | --- | --- |
| `hero` | 44 / 52, et 28 / 34 sous 1024 px | 700 | Titre du portail |
| `title` | 28 / 34 | 700 | Titre de page |
| `heading` | 18 / 24 | 600 | Titre de carte |
| `figure` | 32 / 38 | 700 | Chiffre clé |
| `reading` | 17 / 27 | 400 | Texte d'un avis |
| `body` | 15 / 22 | 500 | Texte courant ; 600 pour le mettre en avant |
| `small` | 13 / 18 | 500 | Précision |
| `label` | 12 / 16 | 600 | Étiquette d'étape, barre du bas |

- Tailles en `rem`, pour suivre le réglage de l'utilisateur. Aucune taille liée à la largeur de l'écran, espacement des lettres à 0.
- Le texte saisi dans un champ fait **16 px** au moins : en dessous, un iPhone agrandit la page.

**Mesures**

| Famille | Valeurs |
| --- | --- |
| Espacements | 4, 8, 12, 16, 20, 24, 32, 48 px |
| Arrondis | 8 (case, petit élément), 12 (bouton, champ), 16 (zone), 20 (carte), 24 (grande carte), complet (étiquette, filtre) |
| Hauteurs | 44 px au minimum pour tout ce qui se touche ; 48 px pour un champ ; 50 px pour l'action principale d'un écran mobile |
| Ombre | Une seule, légère, pour les cartes sur le web ; aucune sur mobile |
| Largeurs | Mobile de 360 à 639 px, intermédiaire de 640 à 1023 px, web à partir de 1024 px |

### C. Composants

Dans `app/shared/`, déclarés par `SharedModule`.

| Composant | Rôle |
| --- | --- |
| Bouton | Principal, secondaire, discret, danger. États : normal, survol, appui, focus, désactivé, en cours |
| Icône | Lucide, à 16, 18, 20 ou 24 px ; masquée aux lecteurs d'écran quand un texte l'accompagne |
| Champ | Texte, zone de texte, liste, date, recherche, mot de passe : libellé, aide, erreur, mention « Facultatif » |
| Case, interrupteur, choix segmenté, carte à choisir | Choix simples ; utilisables au clavier |
| Étiquette d'étape | Texte sur couleur de repère |
| Filtres | Rangée de filtres ; défile horizontalement sur mobile |
| Carte et tuile de chiffre | Conteneur ; chiffre clé avec icône et libellé |
| Ligne de liste | Icône, titre, précision, étape, action. Tableau aligné sur le web, ligne empilée sur mobile |
| Message | Information, réussite, attention, erreur |
| Fenêtre de confirmation | Remplace `confirm.ts`, sur `<dialog>` : focus retenu, fermeture par Échap, retour au bouton d'origine |
| Annonce brève | « Enregistré », annoncée aux lecteurs d'écran ; jamais pour une erreur à corriger |
| États d'une page | Chargement, vide, erreur avec « Réessayer » |
| Pagination | Reprend `pager.ts` |
| Initiales | Deux lettres dans un rond, sans photo |

Les composants existants gardent leurs entrées et leurs sorties, pour ne pas réécrire la logique des écrans.

### D. Structure des écrans

| Espace | Web (1024 px et plus) | Mobile et intermédiaire |
| --- | --- | --- |
| Établissement | Menu latéral : marque, établissement, entrées, compte, déconnexion | Barre du bas : Accueil, puis au plus trois entrées, puis Menu. Action principale fixée en bas quand l'écran en a une ; elle remplace alors la barre |
| Superadmin | Même menu latéral, avec la mention « Superadmin » | Même barre du bas |
| Public | En-tête : marque, liens, « Espace établissement » ; pied de page | En-tête : marque et bouton de menu ; pied de page |
| Connexion | Carte centrée sur fond vert | Carte pleine largeur |

- Un lien « Aller au contenu » ouvre chaque page.
- L'élément actif du menu est signalé par son fond, sa graisse et `aria-current`.
- Les éléments fixés en bas laissent la place de la barre système du téléphone et ne couvrent jamais un champ en cours de saisie.
- Le bouton « + » central de la maquette arrive avec `dossiers-communiques`.

### E. Écrans habillés dans cette étape

| Écran | Référence dans la maquette |
| --- | --- |
| Accueil public provisoire | En-tête et pied de page du portail |
| Inscription d'un établissement | Formulaire « J'ai une information » |
| Connexion, code reçu, activation, mot de passe oublié | Connexion |
| Accueil de l'établissement | Structure seule, avec les accès qui existent. **Aucun faux chiffre** |
| Réglages : établissement, utilisateurs, rôles ; mon compte | Réglages |
| Superadmin : liste et fiche d'un établissement ; compte | Établissements |

Les autres écrans de la maquette seront construits avec leur fonctionnalité.

### F. Règles ajoutées à `docs/FRONTEND.md`

Règles fournies par le propriétaire, adaptées au sujet :

- Interface faite pour le travail : pas de page d'accueil publicitaire, l'écran utile s'ouvre en premier.
- Action importante : icône **et** texte. Icône seule réservée aux gestes connus (retour, recherche, menu), avec `aria-label`, et info-bulle sur le web.
- Le bon élément pour chaque choix : choix segmenté pour 2 ou 3 options, liste au-delà, interrupteur pour activer ou désactiver, case pour accepter.
- Pas de mode d'emploi à l'écran. Une phrase courte annonce la conséquence d'une action importante : « Cet avis sera visible par tous. »
- Ni dégradé, ni forme décorative, ni photo d'illustration.
- Pas de carte dans une carte ; une zone en retrait utilise `surface-soft`.
- Un texte ne déborde jamais et n'en couvre pas un autre ; le chargement ne déplace pas la page.
- Informations denses sur le web, une décision à la fois sur mobile.

## Données personnelles

Aucune donnée collectée. La police et les icônes sont servies par le site : aucune adresse de visiteur n'est transmise à un tiers.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Police non chargée | Texte affiché aussitôt avec la police du système, puis remplacé |
| Nom ou adresse très long | Retour à la ligne, jamais de débordement |
| Texte agrandi à 200 % | Tout reste lisible et utilisable |
| Écran de 320 px | Utilisable sans défilement horizontal ; mise en page soignée à partir de 360 px |
| Mouvements réduits demandés par l'appareil | Transitions supprimées |
| Mode à contraste élevé | Bords et focus restent visibles |
| Une seule entrée de menu disponible | La barre du bas montre cette entrée et Menu, sans case vide |

## Tests attendus

- **Contrastes** : un test calcule chaque paire de couleurs prévue à partir des jetons, et échoue sous 4,5:1 (texte) ou 3:1 (bord de champ).
- **Composants** : états du bouton (en cours, il ne s'active pas deux fois), champ lié à son libellé et à son erreur, fenêtre de confirmation au clavier, choix segmenté au clavier.
- **Menus** : une entrée non autorisée n'apparaît ni sur le web ni sur mobile.
- **Valeurs en dur** : `scripts/verify.sh` échoue si une couleur est écrite hors des jetons.
- **Taille** : budgets actuels conservés (350 ko d'alerte, 450 ko d'erreur au chargement initial). La police utile au français pèse au plus 30 ko.
- **Catalogue** : absent du site publié.
- **Essai dans un navigateur** à 360, 768 et 1440 px : tous les écrans existants, au clavier, sans débordement, avec comparaison à la maquette.
- Les tests existants passent toujours : le comportement ne change pas.

## Non-objectifs

- Portail, page d'un avis, dossiers, validation, publication, appels et résultats : dans leurs propres étapes.
- Affiche A4 et visuel Facebook : `canaux-diffusion` et `facebook`.
- Graphiques : `pilotage`.
- Thème sombre, application à installer, autre langue que le français.

## Risques et limites connues

- **Poids** : l'habillage alourdit les pages. Les budgets du build bloquent toute dérive, mais la vitesse en 3G sur un vrai téléphone reste à mesurer au pilote (ERG-06).
- **Navigateurs anciens** : l'aspect vise les versions prises en charge par Angular 22. À vérifier avec le matériel de l'établissement pilote (O-01).
- **Logo provisoire** : un logo définitif peut amener à revoir le vert principal.
- **Maquette** : elle vit dans le compte Figma du propriétaire et n'est pas copiée dans le dépôt.
