# Conventions frontend (Angular) et style de l'interface

## Structure

```
FamilyAlert.Web/src/
├── app/
│   ├── app-module.ts, app-routing-module.ts
│   ├── core/          services singletons : session, intercepteur, appels à l'API, erreurs
│   ├── shared/        SharedModule : briques d'interface réutilisables
│   ├── public/        portail, page d'un avis, formulaires, sans connexion
│   ├── account/       connexion, activation, mot de passe
│   ├── workspace/     espace d'un établissement : à faire, dossiers, validation, réglages
│   └── super-admin/
├── styles/            système de design SCSS « ds »
└── environments/
```

Dans une fonctionnalité : `<nom>-module.ts`, `<nom>-routing-module.ts`, `data-access/` (appels HTTP, modèles), `pages/`, `components/`.

- Une fonctionnalité n'importe jamais une autre ; ce qui est partagé remonte dans `shared/`.
- Appels par `ApiClient`, suivis par une `Task` (en cours, résultat, erreur). Tout nouveau code d'erreur de l'API reçoit son texte dans `core/api/error-messages.ts`.
- Une saisie longue s'enregistre seule avec `Autosave` : une pause, un appel à la fois, un nouvel essai après une panne, l'arrêt sur un conflit. Rien n'est gardé dans le navigateur, car un poste d'hôpital est partagé. Une demande sans réponse est renvoyée **à l'identique** avant la suivante.
- **Les trois espaces sont chargés à la demande.** Un visiteur ne télécharge jamais le code des établissements.

## Angular

- **`NgModule`**, pas de composants standalone ; un module et un module de routage par fonctionnalité.
- Sans zone.js ; état par signals ; `ChangeDetectionStrategy.OnPush` partout.
- Injection par `inject()`, syntaxe `@if` / `@for` / `@switch`, formulaires réactifs typés.
- DTO dans `data-access/models.ts`, en **snake_case** comme le JSON de l'API.
- L'entrée d'un composant ne s'appelle ni `id` ni `title` : l'attribut resterait aussi sur sa balise.
- Pas de rendu côté serveur.
- L'interface masque ce que l'utilisateur ne peut pas faire ; l'API reste seule juge.

## Exigences d'usage

Elles viennent de DA-01 (P1 à P8) et DA-02 §7.

- **Mobile d'abord** : 360 px de large au minimum, zones tactiles de 44 × 44 px. Chaque écran est vérifié sur téléphone et sur ordinateur.
- **Connexion faible** : pages légères, budget de taille contrôlé par le build, strict pour l'espace public.
- **Rien ne se perd** : sauvegarde automatique du brouillon et reprise après une coupure.
- **Une action principale par écran.**
- **Vocabulaire du terrain** : pas de « statut », « workflow » ou « token » à l'écran.
- **Confirmation** seulement pour publier, retirer, clôturer, et pour couper un accès (désactiver, refuser, suspendre).
- Une erreur dit quoi faire. Chaque écran gère chargement, vide, erreur avec nouvel essai et focus clavier.
- Ton sobre : l'interface parle de personnes hospitalisées ou décédées. Pas de mascotte, d'effet festif ni d'illustration décorative.

## Style

Le système de design est dans `src/styles/` :

| Dossier | Contenu |
| --- | --- |
| `tokens/` | Couleurs, textes, mesures. **Seul `_colors.scss` contient des couleurs** |
| `base/` | Variables `--fa-*`, éléments natifs |
| `controls/` | Classes communes : boutons, champs, choix, cartes, messages |
| `ds/` | Outils SCSS pour les composants : `@use 'ds';` |

- Dans un composant : `var(--fa-…)` pour une couleur, `ds.text('body')`, `ds.space(16)`, `ds.radius('card')`, `ds.up('lg')`. `scripts/check-styles.mjs`, lancé par `verify.sh`, refuse une valeur en dur et un contraste insuffisant.
- Un élément natif reçoit une classe (`btn`, `choice`, `segmented`, `switch`…). Un composant n'est créé que s'il porte un comportement : `fa-field`, `fa-confirm`, `fa-page-state`, `fa-error`, `fa-toast`…
- **Icônes Lucide** : `<svg faIcon="house"></svg>`. Une nouvelle icône s'ajoute à `shared/icons.ts`, sinon elle n'est pas téléchargée.
- Une couleur de repère se choisit avec `data-tone` (`teal`, `amber`, `sky`, `coral`, `neutral`, `danger`). Un avis de décès n'utilise que `neutral`.
- **Catalogue** : `ng serve`, puis `/catalogue`, montre tous les éléments et leurs états. Tout nouvel élément commun y est ajouté. Il est absent du site publié.
- Une page commence par `<div class="page">` et un seul `<h1>` ; le `<main>` est dans le cadre de l'espace.

### Règles de conception

- Chaque écran est dessiné en **web et en mobile** : informations denses sur le web, une décision à la fois sur mobile.
- Interface faite pour le travail : pas de page d'accueil publicitaire, l'écran utile s'ouvre en premier.
- Action importante : icône **et** texte. Icône seule réservée aux gestes connus (retour, recherche, menu, afficher), avec `aria-label`.
- Le bon élément pour chaque choix : choix segmenté pour 2 ou 3 options, liste au-delà, interrupteur pour activer ou désactiver, case pour accepter.
- Pas de mode d'emploi à l'écran. Une phrase courte annonce la conséquence d'une action importante : « Cet avis sera visible par tous. »
- Un état n'est jamais porté par la seule couleur : un texte l'accompagne.
- Réussite : annonce brève (`ToastService`). Erreur : à côté du formulaire (`fa-error`), jamais en annonce brève.
- Ni dégradé, ni forme décorative, ni photo d'illustration.
- Pas de carte dans une carte ; une zone en retrait utilise `inset`.
- Un texte ne déborde jamais et n'en couvre pas un autre ; le chargement ne déplace pas la page.

## Textes et dates

- Interface en **français**.
- Dates affichées dans le fuseau `Africa/Douala`, stockées en UTC.
