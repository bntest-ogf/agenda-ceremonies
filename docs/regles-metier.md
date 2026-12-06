# Règles métier — Agenda des cérémonies

Numérotation stable (R1…R15) : les tests et la spec (`docs/spec.md`) s'y réfèrent.

## Données
- **R1 — Cérémonie.** Elle porte : référence de dossier, type, agence, salle, équipe, début (instant UTC), durée (minutes) et statut. La fin est calculée : début + durée.
- **R2 — Référence de dossier.** Elle respecte `^DOS-\d{4}-\d{4}$` (ex. `DOS-2026-0412`). Aucun nom ni autre donnée personnelle n'est accepté, stocké, journalisé ou exporté.
- **R3 — Référentiels.** Agences (avec fuseau IANA), salles, équipes et types sont en lecture seule, issus d'un jeu de données fictif. La salle et l'équipe choisies doivent appartenir à l'agence de la cérémonie.

## Planification
- **R4 — Durée.** Entier en minutes, multiple de 5, de 15 à 240.
- **R5 — Pas de passage à minuit.** Dans le fuseau de l'agence, début et fin sont le même jour ; une fin à minuit pile est acceptée.
- **R6 — Pas de passé.** Un début antérieur à l'instant courant (fourni par `TimeProvider`) est refusé.

## Conflits
- **R7 — Chevauchement.** Chaque cérémonie occupe l'intervalle `[début, fin[`. Deux cérémonies adjacentes (l'une finit quand l'autre commence) ne se chevauchent pas.
- **R8 — Salle.** Deux cérémonies non annulées de la même salle ne peuvent pas se chevaucher.
- **R9 — Équipe.** Deux cérémonies non annulées de la même équipe ne peuvent pas se chevaucher, même dans des salles différentes.
- **R11 — Annulée = libérée.** Une cérémonie annulée est ignorée des contrôles R8 et R9.
- **R14 — Concurrence.** Si deux demandes simultanées visent le même créneau, une seule aboutit.

## Statuts
- **R10 — Transitions.** Statut initial : `a_confirmer`. Autorisées : `a_confirmer → confirmee`, `a_confirmer → annulee`, `confirmee → annulee`. `annulee` est final ; toute autre transition est refusée.

## Temps et erreurs
- **R12 — Fuseaux.** Stockage et échanges en UTC. La semaine d'agenda (lundi → dimanche) est calculée dans le fuseau de l'agence, y compris lors d'un changement d'heure.
- **R13 — Erreurs.** Les erreurs métier sortent en `ProblemDetails` (RFC 9457) avec un code stable : `validation` (R2–R6), `conflit_salle` (R8), `conflit_equipe` (R9), `transition_interdite` (R10).
- **R15 — Conservation.** En production, toute cérémonie est supprimée 50 minutes après sa fin prévue (`début + durée`), quel que soit son statut, y compris `annulee`. Le purgeur vérifie les échéances chaque minute. Les environnements de développement et de test n'utilisent que des données fictives. Toute sauvegarde externe doit respecter le même délai ; ce dépôt ne configure ni sauvegarde applicative ni mode WAL.
