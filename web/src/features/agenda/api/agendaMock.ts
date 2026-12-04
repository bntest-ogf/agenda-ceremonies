import type { AgendaApi, Agence, Ceremonie } from './types'

const agences: Agence[] = [
  {
    id: 'agence-paris',
    nom: 'Agence Paris',
    fuseau: 'Europe/Paris',
    salles: [
      { id: 'salle-a', nom: 'Salle A' },
      { id: 'salle-b', nom: 'Salle B' },
    ],
  },
  {
    id: 'agence-cayenne',
    nom: 'Agence Cayenne',
    fuseau: 'America/Cayenne',
    salles: [{ id: 'salle-c', nom: 'Salle C' }],
  },
]

function ceremonie(
  id: string,
  ref: string,
  type: string,
  agenceId: string,
  salleId: string,
  debut: string,
  dureeMinutes: number,
  statut: Ceremonie['statut'],
): Ceremonie {
  const fin = new Date(new Date(debut).getTime() + dureeMinutes * 60000).toISOString()
  return { id, referenceDossier: ref, type, agenceId, salleId, debut, dureeMinutes, fin, statut }
}

/** Mock local (donnÃ©es fictives) utilisÃ© tant que l'API L4 n'est pas disponible. */
export function creerAgendaMock(): AgendaApi {
  return {
    async listerAgences() {
      return agences
    },
    async lireAgenda(agenceId) {
      if (agenceId !== 'agence-paris') return []
      return [
        ceremonie('1', 'DOS-2026-0412', 'ObsÃ¨ques', agenceId, 'salle-a', '2026-12-07T09:00:00Z', 60, 'confirmee'),
        ceremonie('2', 'DOS-2026-0413', 'Recueillement', agenceId, 'salle-b', '2026-12-08T13:30:00Z', 45, 'a_confirmer'),
        ceremonie('3', 'DOS-2026-0414', 'ObsÃ¨ques', agenceId, 'salle-a', '2026-12-08T15:00:00Z', 90, 'annulee'),
      ]
    },
  }
}

