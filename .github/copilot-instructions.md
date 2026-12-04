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
