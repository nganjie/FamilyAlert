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

- Système SCSS « ds » : jetons, thèmes, mixins. Aucune couleur ni police en dur dans un composant.
- Un état n'est jamais porté par la seule couleur : une icône ou un texte l'accompagne.
- Icônes Lucide (`@lucide/angular`) ; un bouton à icône seule a un `aria-label`.
- Pas de carte dans une carte.

Le détail (palette, typographie, composants) sera fixé par la spec `design-system`.

## Textes et dates

- Interface en **français**.
- Dates affichées dans le fuseau `Africa/Douala`, stockées en UTC.
