# Design — Ajout d'un établissement par le superadmin

Date : 2026-12-29
Statut : Implémentée
Branche : `feature/creation-etablissement`
Plan : `docs/plans/2026-12-29-creation-etablissement.md`

## Objectif

Le superadmin ajoute lui-même un établissement, sans que celui-ci remplisse le formulaire public.

## État actuel

Un établissement naît d'une demande publique (`EstablishmentRegistrationService`), que le superadmin accepte ensuite (`EstablishmentReviewService.ApproveAsync`).

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| D1 | État après l'ajout | Actif aussitôt, avec les rôles, les types de cas et le premier administrateur créés à une acceptation | validée |
| D2 | Contrôle | La même case que pour une acceptation : « J'ai vérifié la demande signée par la direction » | validée |
| D3 | Accès du responsable | Un e-mail d'activation. Le lien est aussi montré une seule fois, comme à une acceptation | validée |
| D4 | Formulaire | Les mêmes champs que l'inscription publique, dans un composant commun (`EstablishmentFields`) | validée |

## Périmètre

| Méthode | Route | Accès | Corps / réponse |
| --- | --- | --- | --- |
| POST | `/api/super-admin/establishments` | superadmin | `EstablishmentRequest` / `CreatedEstablishmentDto` |

Écran `/superadmin/etablissements/nouveau`, ouvert depuis la liste des établissements. Aucune migration.

## Données personnelles

Les coordonnées du responsable passent dans son compte et ne restent pas sur l'établissement. L'ajout est au journal, au nom du superadmin.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| E-mail du responsable déjà utilisé, ou formulaire envoyé deux fois | Refus, rien n'est enregistré, la saisie est gardée |
| E-mail non envoyé | L'établissement est créé ; le lien affiché est à transmettre |

## Non-objectifs

- Ouvrir un établissement sans responsable, ou choisir son mot de passe.

## Risques et limites connues

- Le lien d'activation ne suffit pas sans e-mail : la première connexion d'un administrateur demande un code envoyé par e-mail (P-10).
