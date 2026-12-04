# Spécification — Agenda des cérémonies

## 1. Objectif
Permettre aux agences de planifier leurs cérémonies dans leurs salles, de consulter l'agenda hebdomadaire par agence, de suivre le statut de chaque cérémonie, d'empêcher les conflits de salle et d'équipe, et d'exporter l'agenda d'une salle au format iCalendar.

Contraintes transverses : données fictives uniquement ; aucune donnée nominative (un dossier = sa référence, ex. `DOS-2026-0412`) ; stack API .NET 10 + EF Core/SQLite, front Vue 3 ; tout changement passe par pull request avec CI.

## 2. Règles métier
- **R1** Une cérémonie a : référence de dossier, type, agence, salle, équipe, début (instant UTC), durée (minutes), statut.
- **R2** La référence de dossier respecte `^DOS-\d{4}-\d{4}$`. Aucun nom ni autre donnée personnelle n'est accepté ni stocké.
- **R3** Agences (avec fuseau IANA), salles (rattachées à une agence), équipes (rattachées à une agence) et types sont des référentiels en lecture seule, alimentés par un jeu de données fictif. La salle et l'équipe doivent appartenir à l'agence de la cérémonie.
- **R4** Durée : entier en minutes, multiple de 5, entre 15 et 240.
- **R5** Une cérémonie ne traverse pas minuit dans le fuseau de l'agence.
- **R6** Planifier dans le passé est refusé (comparaison via `TimeProvider`).
- **R7** Intervalle `[début, fin[` : fin = début + durée. Deux cérémonies dont l'une finit à l'instant où l'autre commence ne se chevauchent pas.
- **R8** Conflit de salle : deux cérémonies non annulées de la même salle ne peuvent pas se chevaucher.
- **R9** Conflit d'équipe : deux cérémonies non annulées de la même équipe ne peuvent pas se chevaucher, même dans des salles différentes.
- **R10** Statuts : `a_confirmer` (initial), `confirmee`, `annulee`. Transitions autorisées : a_confirmer→confirmee, a_confirmer→annulee, confirmee→annulee. `annulee` est final.
- **R11** Une cérémonie annulée libère salle et équipe et est ignorée des contrôles R8/R9.
- **R12** Les instants sont stockés et échangés en UTC. La semaine d'agenda (lundi→dimanche) est calculée dans le fuseau de l'agence.
- **R13** Les erreurs métier sont retournées en `ProblemDetails` (RFC 9457) avec un code stable (`conflit_salle`, `conflit_equipe`, `transition_interdite`, `validation`).
- **R14** Les contrôles de chevauchement sont atomiques vis-à-vis de requêtes concurrentes (pas de double réservation).
- **R15** En production, une cérémonie est supprimée 50 minutes après sa fin prévue (`début + durée`), quel que soit son statut. Le purgeur s'exécute chaque minute ; en développement et en test, seules des données fictives sont utilisées. Toute sauvegarde externe doit respecter le même délai ; ce dépôt ne configure ni sauvegarde applicative ni mode WAL.

## 3. Critères d'acceptation
1. Planifier une cérémonie valide retourne 201 avec statut `a_confirmer`.
2. Une référence hors format `DOS-AAAA-NNNN` retourne 400 (R2).
3. Une durée hors 15–240 ou non multiple de 5 retourne 400 (R4).
4. Une cérémonie qui dépasse minuit (fuseau de l'agence) retourne 400 (R5).
5. Un début dans le passé retourne 400 (R6).
6. Une salle ou équipe n'appartenant pas à l'agence retourne 400 (R3).
7. Un chevauchement dans la même salle retourne 409 `conflit_salle` (R8).
8. Un chevauchement pour la même équipe dans une autre salle retourne 409 `conflit_equipe` (R9).
9. Deux cérémonies adjacentes (fin = début) dans la même salle sont acceptées (R7).
10. Après annulation, une nouvelle cérémonie peut occuper le même créneau (R11).
11. Les transitions autorisées retournent 200 ; toute autre retourne 409 `transition_interdite` (R10).
12. `GET` agenda d'une agence renvoie uniquement les cérémonies de la semaine demandée dans le fuseau de l'agence, triées par début (R12).
13. L'export `.ics` d'une salle est un iCalendar valide, exclut les annulées, a un `UID` stable, des heures UTC, `STATUS` = `TENTATIVE`/`CONFIRMED`, `SUMMARY` = type + référence.
14. Deux créations concurrentes sur le même créneau : une seule réussit (R14).
15. Aucune réponse, log ni fichier d'export ne contient de donnée nominative.
16. La CI (build, tests API et front) est verte sur chaque PR.
17. En production, les cérémonies échues depuis au moins 50 minutes sont supprimées lors du passage suivant du purgeur, y compris les annulées (R15).

## 4. Cas limites
- Semaine contenant un changement d'heure (été/hiver) : bornes calculées en heure locale, pas +7×24 h.
- Cérémonie à 23:30 locale de 60 min → refusée (R5) ; à 22:30 de 90 min (fin à minuit pile) → acceptée.
- Cérémonies adjacentes ; cérémonies identiques ; cérémonie englobant une autre.
- Annulation d'une cérémonie déjà annulée → `transition_interdite`.
- Changement de statut d'une cérémonie passée : autorisé (annulation/confirmation tardive).
- Agence sans cérémonie → liste vide (200).
- Semaine sans cérémonie → calendrier valide sans `VEVENT`.
- Identifiants inconnus → 404.

## 5. Contrat d'API (JSON, UTC ISO 8601 ; `/api/v1` pour les nouveaux endpoints REST)
| Méthode | Route | Rôle | Réponses |
|---|---|---|---|
| GET | `/api/v1/agences` | Liste agences, salles, équipes, types | 200 |
| POST | `/api/v1/ceremonies` | Planifier `{referenceDossier, type, agenceId, salleId, equipeId, debutUtc, dureeMinutes}` | 201, 400, 404, 409 |
| GET | `/api/v1/agences/{id}/agenda?semaine=AAAA-Www` | Agenda hebdomadaire | 200, 400, 404 |
| PATCH | `/api/v1/ceremonies/{id}/statut` `{statut}` | Changer le statut | 200, 400, 404, 409 |
| GET | `/api/salles/{id}/agenda.ics?semaine=AAAA-Www` | Export iCalendar de la semaine (`text/calendar`), route existante conservée | 200, 400, 404 |

Cérémonie : `{id, referenceDossier, type, agenceId, salleId, equipeId, debut, dureeMinutes, fin, statut}`. Erreurs : `ProblemDetails` avec `code`.

## 6. Hors périmètre
Authentification/autorisation, gestion des référentiels (CRUD), modification ou déplacement d'une cérémonie, réactivation d'une annulée, notifications, import iCalendar, données nominatives, multi-tenant, déploiement.

L'API agenda et l'export iCalendar ne sont pas authentifiés ; ne pas les exposer publiquement en production avant l'ajout d'une authentification et d'une autorisation adaptées.

## 7. Découpage en lots

| Lot | Contenu | Dépend de | Fichiers principaux |
|---|---|---|---|
| L0 | Squelette repo : solution `api/`, `web/`, CI (build+tests), modèles de PR | — | `.github/workflows`, `api/*.sln`, `web/package.json` |
| L1 | Domaine : cérémonie, durée, statuts, chevauchement, règles R2–R11 (tests unitaires) | L0 | `api/Domain/**` |
| L2 | Persistance EF Core/SQLite, migrations, seed fictif, contrainte d'atomicité (R14) | L1 | `api/Infrastructure/**` |
| L3 | Endpoints planifier + changer statut + erreurs ProblemDetails | L1, L2 | `api/Api/Ceremonies/**`, `api/Application/**` |
| L4 | Endpoint agenda hebdomadaire (fuseau) | L2 | `api/Api/Agenda/**` |
| L5 | Export iCalendar | L2 | `api/Api/Ical/**` |
| L6 | Front : agenda de la semaine par agence | L4 (contrat) | `web/src/features/agenda/**` |
| L7 | Front : formulaire de planification + changement de statut | L3 (contrat) | `web/src/features/planification/**` |

**Parallélisme (fichiers disjoints)**
- Après L0 : L1 seul (base de tout).
- Après L2 : **L3, L4, L5 en parallèle** (dossiers d'endpoints distincts ; seul point partagé : l'enregistrement des routes dans `Program.cs`, à isoler via une méthode d'extension par lot pour éviter les conflits).
- **L6 et L7 en parallèle** entre eux et avec L3–L5, dès que le contrat d'API (§5) est figé, en s'appuyant sur un mock ; ils ne touchent que `web/src/features/<lot>/` (le routeur `web/src/router` est le seul point partagé).
- L1 et la partie front de L0 peuvent aussi avancer en parallèle si L0 est scindé en L0a (API+CI) et L0b (web).
