# <Nom de la fonctionnalité> — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre, en cochant les étapes.

**Objectif :** une phrase.
**Spec :** `docs/specs/AAAA-MM-JJ-<slug>-design.md`
**Branche :** `feature/<slug>` (depuis `develop`)

## Écarts par rapport à la spec

1. *Aucun*, ou : l'écart et sa raison.

---

### Tâche 1 : <titre>

**Fichiers :**
- Créer : `chemin`
- Modifier : `chemin`

**Interfaces produites :** types, méthodes, endpoints utilisés par les tâches suivantes.

- [ ] **Étape 1 : test qui échoue** — …
- [ ] **Étape 2 : lancer — ÉCHEC attendu**
- [ ] **Étape 3 : implémenter** — …
- [ ] **Étape 4 : lancer — SUCCÈS**
- [ ] **Étape 5 : commit** `type(portée): message`

---

### Tâche N : vérification finale

- [ ] Tests backend et frontend : 0 échec. Builds : 0 avertissement.
- [ ] `has-pending-model-changes` : aucun changement.
- [ ] Tests d'isolation et de permission présents, si des données sont ajoutées.
- [ ] Parcours manuel sur téléphone et ordinateur : …
- [ ] Spec passée à `Implémentée`, conventions à jour, PR vers `develop`.
