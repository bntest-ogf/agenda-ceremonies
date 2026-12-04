# Conventions d'équipe

Monorepo : API .NET 10 (`api/`) + front Vue 3 (`web/`).

## Langue
- Code métier (domaine, use cases, propriétés) en **français** ; code technique (infrastructure, helpers, middleware) en **anglais**.
- Exemple : `Commande.Valider()`, mais `RetryPolicy`, `ExceptionMiddleware`.

## Erreurs
- Erreurs métier attendues : retourner un `Result`, pas d'exception.
- Exceptions réservées à l'inattendu ; un middleware global les convertit.
- Toute réponse HTTP en erreur est un `ProblemDetails` (RFC 9457) ; le front affiche son `title`/`detail`.

## Horloge
- Toujours `TimeProvider` injecté. Jamais `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.UtcNow`.
- UTC en base et dans l'API ; conversion en heure locale uniquement dans le front.
- Tests : `FakeTimeProvider`.

## Journalisation et données personnelles
- `ILogger` avec templates structurés (`"Commande {CommandeId} validée"`), jamais d'interpolation.
- Ne jamais logger email, nom, téléphone ou autre donnée personnelle : logger uniquement l'identifiant.

## Tests
- API (xUnit) : `Methode_Contexte_ResultatAttendu` (ex. `Valider_CommandeVide_RetourneErreur`).
- Front (Vitest) : `describe`/`it` en français, forme « doit … quand … ».

## Structure
- `api/` : `Domain`, `Application`, `Infrastructure`, `Api`, `tests/`. `Domain` ne dépend de rien.
- `web/src/features/<métier>/` : `components/`, `composables/`, `api/`.
- Transitoire : tant que ces projets n'existent pas, le code est dans `api/Api/` (persistance dans `Persistance/`) et migre avec le lot L1.

## Workflow
- Jamais de push sur `main` : une branche et une PR par lot, « Closes #n » ou « Part of #n » si le lot est partiel.
- Ne jamais modifier ni supprimer un test existant ; si c'est nécessaire, s'arrêter et expliquer.

## Données
- Données fictives uniquement ; un dossier est désigné par sa référence `DOS-AAAA-NNNN`, jamais par un nom.
- Instants en UTC ; règles dans `docs/regles-metier.md`. Faire relire par l'agent `relecteur-rgpd` avant toute PR.
