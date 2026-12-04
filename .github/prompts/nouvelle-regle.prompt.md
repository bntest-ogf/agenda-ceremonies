---
mode: agent
description: Ajouter une règle métier dans l'ordre règle, tests, implémentation
---

Ajouter la règle métier suivante : ${input:regle:énoncé de la règle}

Respecter `.github/copilot-instructions.md`. Procéder strictement dans cet ordre, sans passer à l'étape suivante avant d'avoir terminé la précédente.

1. **Règle** : l'ajouter à `docs/regles-metier.md` et `docs/spec.md` avec le prochain numéro libre (R15, R16…), sans renuméroter l'existant. Si l'énoncé est ambigu ou contredit une règle existante, poser la question et s'arrêter.
2. **Tests** : écrire les tests xUnit (`Methode_Contexte_ResultatAttendu`) qui couvrent la règle et ses cas limites, ainsi que les tests Vitest si le front est concerné. Les lancer et constater qu'ils échouent pour la bonne raison.
3. **Implémentation** : écrire le code minimal qui fait passer ces tests. Ne modifier ni supprimer aucun test existant ; si c'est nécessaire, s'arrêter et expliquer pourquoi.

Terminer par `dotnet test api` et `npm test --prefix web`, puis résumer : règle ajoutée, tests ajoutés, fichiers modifiés.
