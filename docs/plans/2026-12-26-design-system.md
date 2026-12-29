# Système de design — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Statut :** implémenté.
**Objectif :** habiller tous les écrans existants dans le style de la maquette, en web et en mobile, avec des éléments réutilisables par les étapes suivantes.
**Spec :** [`docs/specs/2026-12-26-design-system-design.md`](../specs/2026-12-26-design-system-design.md)
**Branche :** `feature/design-system`, créée depuis `develop`

## Précisions apportées à la spec

1. **Éléments natifs stylés, pas enveloppés** : bouton, champ, case, interrupteur, choix segmenté et carte à choisir restent des `<button>`, `<input>` et `<select>` ordinaires, avec une classe. Le clavier, les formulaires réactifs et les lecteurs d'écran fonctionnent donc sans code à nous. Un composant Angular n'est créé que s'il porte un comportement.
2. **Fenêtre de confirmation** : `fa-confirm` garde ses entrées et ses sorties, mais s'ouvre dans un `<dialog>`. Les écrans qui l'utilisent ne changent pas. Échap équivaut à « Annuler », sauf pendant l'envoi.
3. **Icônes par espace** : chaque entrée de menu transporte son icône, importée là où elle sert. Un visiteur du site public ne télécharge pas celles des établissements.
4. **Page `/catalogue`** : sa route est dans un fichier à part, remplacé par une liste vide au build de production (`fileReplacements`).
5. **Barre du bas et action fixée** : aucun écran existant n'a d'action à fixer en bas. L'emplacement est prévu et montré au catalogue ; il servira à partir de `dossiers-communiques`.

## Écarts constatés à l'implémentation

1. **Paquet `lucide` 1.96.0** au lieu de `@lucide/angular` : ce dernier répète un modèle complet par icône. Le lot partagé passait de 65 à 192 ko, contre 87 ko avec les mêmes icônes et une directive de 30 lignes (`fa-icon`). Les tests passent de 30 à 7 secondes. Une seule liste d'icônes pour tous les espaces : la précision 3 ne s'applique plus.
2. **Moins de composants** : tuile d'icône, chiffre clé et en-tête de page sont de simples classes. `Brand`, `SkipLink`, `MainContent` et `ErrorMessage` sont ajoutés.
3. **Styles réunis** : `_surface.scss` et `_choice.scss` regroupent les fichiers prévus un par un.
4. **Commits regroupés** : tâches 1 et 2, puis 3 à 8, puis 9.
5. **Tests d'abord** pour le champ, la confirmation, les états de page, les annonces et le cadre des espaces.
6. **Police** : les trois sous-ensembles sont déclarés ; seul le latin (20 ko) est téléchargé sur les écrans essayés.
7. **Comparaison à la maquette** à l'œil, sur les images déjà exportées : le quota de lecture Figma était atteint.
8. **Texte à 200 %** essayé sur les pages publiques, la connexion et l'espace superadmin ; pas sur les réglages de l'établissement, qui utilisent les mêmes éléments.

## Contraintes globales

- Aucun changement du backend, des routes existantes, des appels à l'API ou des textes d'erreur.
- Nouveaux paquets : `@lucide/angular` 1.96.0 (ISC) et `@fontsource-variable/figtree` 6.0.0 (OFL-1.1). Aucun autre.
- Budgets inchangés. Point de départ mesuré : 309 ko au chargement initial, alerte à 350 ko.
- Un commit par tâche, qui compile et dont les tests passent. Pour les tâches 1 et 3 à 5, chaque test est vu échouer avant l'implémentation.

---

### Tâche 1 : Jetons et garde-fous

**Fichiers — créer :** `src/styles/tokens/{_colors,_type,_scale}.scss`, `src/styles/base/{_root,_reset,_elements,_fonts}.scss`, `src/styles/ds/_index.scss`, `scripts/check-styles.mjs`. **Modifier :** `src/styles.scss`, `angular.json` (`includePaths`), `package.json`, `scripts/verify.sh`.

**Interfaces produites :** variables `--fa-*` (couleurs, textes, espacements, arrondis, ombre), mixins `ds.text('body')`, `ds.up('md')` (640 px), `ds.up('lg')` (1024 px), `ds.focus-ring`.

- [x] `check-styles.mjs` lit les couleurs de `_colors.scss`, calcule le contraste de chaque paire prévue par la spec et échoue sous 4,5:1 (texte) ou 3:1 (bord de champ).
- [x] Il échoue aussi sur une couleur écrite ailleurs que dans `_colors.scss` : fichiers `.scss`, `.html` et styles des composants `.ts`.
- [x] Le vérifier sur deux erreurs volontaires : le vert d'origine `#0A7D70` sur `#DDF3EE`, et une couleur en dur dans un composant.
- [x] Figtree servie par le site, sous-ensembles latin et latin étendu, sans italique, `font-display: swap`. Seul le latin (20 ko) se charge pour un texte français courant ; « œ » compris, à contrôler.
- [x] Appel dans `verify.sh`, avant le build. Commit `feat(design-system): pose les jetons et leur contrôle`.

### Tâche 2 : Éléments natifs

**Fichiers — créer :** `src/styles/controls/{_button,_field,_choice,_segmented,_switch,_pill,_filters,_message,_card,_list}.scss`.

- [x] Bouton principal, secondaire, discret et danger ; survol, appui, focus, désactivé, en cours (`aria-busy`).
- [x] Champs à 48 px, texte saisi à 16 px, erreur signalée par le bord, une icône et le message.
- [x] Case, interrupteur, choix segmenté et carte à choisir, sur de vrais `checkbox` et `radio`.
- [x] Les classes provisoires (`quiet`, `notice`, `panel`, `choice`, `with-button`…) sont remplacées dans les écrans aux tâches 6 et 7, puis supprimées.
- [x] Mouvements réduits et contraste élevé pris en charge. Commit `feat(design-system): habille les éléments natifs`.

### Tâche 3 : Composants partagés

**Fichiers — créer dans `app/shared/components/` :** `icon-tile`, `initials`, `stat-tile`, `page-header`, `page-state` (chargement, vide, erreur), `toast` et `toast-service`. **Modifier :** `field.ts`, `password-input.ts`, `pager.ts`, `activation-link.ts`, `change-password.ts`, `shared-module.ts`. **Créer :** `app/shared/icons.ts`, `src/app/shared/tone.ts` (`teal`, `amber`, `sky`, `coral`, `neutral`).

- [x] `field` : relie l'aide et l'erreur au champ (`aria-describedby`, `aria-invalid`) et accepte `isOptional`, qui affiche « Facultatif ».
- [x] `page-state` : bouton « Réessayer » en cas d'erreur ; la zone garde sa hauteur pendant le chargement.
- [x] `toast` : annoncé une fois (`role="status"`), disparaît après 5 secondes, jamais pour une erreur.
- [x] Icônes masquées aux lecteurs d'écran quand un texte les accompagne.
- [x] Tests : liaison champ et erreur, « Réessayer », annonce et disparition du message bref, initiales d'un nom d'un ou plusieurs mots.
- [x] Commit `feat(design-system): ajoute les composants partagés`.

### Tâche 4 : Fenêtre de confirmation

**Fichiers — modifier :** `confirm.ts`. **Créer :** `confirm.spec.ts`, `src/testing/dialog.ts`.

- [x] `<dialog>` ouvert par `showModal()` : le navigateur retient le focus et masque le reste aux lecteurs d'écran. Le focus revient au bouton d'origine à la fermeture.
- [x] Bouton d'action en `danger` pour désactiver, refuser et suspendre ; en `principal` pour réactiver.
- [x] Fenêtre collée en bas sur mobile, centrée sur le web ; motif saisi à l'intérieur, comme aujourd'hui.
- [x] jsdom ne connaît pas `showModal()` : un substitut sert aux tests, et le vrai comportement est contrôlé dans Chromium à la tâche 9.
- [x] Tests : confirmer, annuler, Échap, Échap ignoré pendant l'envoi, double clic sans double envoi.
- [x] Commit `feat(design-system): ouvre les confirmations dans une fenêtre`.

### Tâche 5 : Structure des espaces

**Fichiers — modifier :** `space-shell.ts` (scindé en `.ts`, `.html`, `.scss`), `workspace-shell.ts`, `super-admin-shell.ts`. **Créer :** `space-shell.spec.ts`, `components/{brand,skip-link}.ts`, `app/public/shell/public-shell.ts`, `app/account/shell/account-shell.ts`. **Modifier :** modules de routage `public` et `account`.

**Interfaces produites :** `NavItem { path, label, icon, exact?, count? }`.

- [x] Web : menu latéral avec marque, établissement, entrées, compte et déconnexion. Superadmin : même menu, avec la mention « Superadmin ».
- [x] Mobile et intermédiaire : barre du bas (trois entrées au plus après Accueil, puis Menu) ; Menu ouvre toutes les entrées, le compte et la déconnexion.
- [x] Avertissement de fin de session visible au-dessus du contenu, dans les deux formats.
- [x] Public : en-tête et pied de page, menu repliable sur mobile. Connexion : carte centrée sur fond vert.
- [x] « Aller au contenu » en premier ; un seul `<main>` par page ; focus replacé en haut du contenu après un changement de page.
- [x] Place laissée à la barre système (`env(safe-area-inset-bottom)`, `viewport-fit=cover`).
- [x] Tests : entrée non autorisée absente des deux menus, `aria-current` sur l'entrée active, une seule entrée affichée sans case vide, déconnexion possible sur mobile.
- [x] Commit `feat(design-system): structure les espaces en web et mobile`.

### Tâche 6 : Écrans publics et de connexion

**Fichiers — modifier :** `home-page.html`, `establishment-request-page.html`, `login-page.html`, `forgot-password-page.ts`, `set-password-page.ts`.

- [x] Inscription d'un établissement en sections (établissement, contact officiel, demandeur), sur deux colonnes à partir de 640 px.
- [x] Code reçu : champ large, clavier numérique, saisie automatique conservée.
- [x] Le piège anti-robot reste invisible et hors du parcours au clavier.
- [x] Commit `feat(design-system): habille les écrans publics et la connexion`.

### Tâche 7 : Écrans connectés

**Fichiers — modifier :** pages de `workspace/` et `super-admin/`.

- [x] Réglages : rubriques à gauche sur le web, rangée défilante sur mobile. Utilisateurs en lignes alignées sur le web, empilées sur mobile ; « Invitation envoyée » en étiquette.
- [x] Superadmin : liste avec filtres et étiquettes ; fiche avec coordonnées, vérifications et décision.
- [x] Accueil de l'établissement : bonjour, accès aux pages existantes, aucun chiffre inventé.
- [x] Réussites annoncées par le message bref ; erreurs laissées à côté du formulaire.
- [x] Classes et styles provisoires supprimés de `styles.scss`. Commit `feat(design-system): habille les espaces connectés`.

### Tâche 8 : Catalogue

**Fichiers — créer :** `app/catalogue/{catalogue-module,catalogue-page}.ts`, `app/catalogue-routes.ts`, `app/catalogue-routes.prod.ts`. **Modifier :** `app-routing-module.ts`, `angular.json`, `scripts/verify.sh`.

- [x] Couleurs, textes, et chaque élément dans tous ses états, sans donnée réelle.
- [x] `verify.sh` échoue si le build de production contient le catalogue ; contrôle vu échouer une fois.
- [x] Commit `feat(design-system): ajoute le catalogue de développement`.

### Tâche 9 : Vérification finale

- [x] `docs/FRONTEND.md` : règles de la section F de la spec, structure de `styles/`, usage des jetons, catalogue. `docs/TESTING.md` et `CLAUDE.md` si une commande change.
- [x] `scripts/verify.sh` sans erreur ; tailles relevées avant et après.
- [x] Parcours dans Chromium à 360, 768 et 1440 px : inscription, acceptation et refus d'un établissement, activation, connexion avec code, création et désactivation d'un utilisateur, rôles, suspension, mot de passe oublié.
- [x] Sur chaque écran : aucun débordement horizontal (320 px compris), zones tactiles de 44 px, parcours complet au clavier, texte agrandi à 200 %, comparaison à la maquette.
- [x] Spec passée à `Implémentée`, feuille de route à jour, PR vers `develop` avec captures en web et en mobile.
