import { ErreurApi, type AgendaApi, type Agence, type Ceremonie } from './types'

type Fetcher = typeof fetch

async function erreurDepuisReponse(reponse: Response): Promise<ErreurApi> {
  try {
    const pb = await reponse.json()
    return new ErreurApi(
      typeof pb?.title === 'string' ? pb.title : `Erreur ${reponse.status}`,
      typeof pb?.detail === 'string' ? pb.detail : undefined,
      typeof pb?.code === 'string' ? pb.code : undefined,
      reponse.status,
    )
  } catch {
    return new ErreurApi(`Erreur ${reponse.status}`, undefined, undefined, reponse.status)
  }
}

export function normaliserAgences(brut: unknown): Agence[] {
  const liste = Array.isArray(brut) ? brut : ((brut as { agences?: unknown })?.agences ?? [])
  return (liste as Agence[]).map((a) => ({
    id: a.id,
    nom: a.nom,
    fuseau: a.fuseau,
    salles: (a.salles ?? []).map((s) => ({ id: s.id, nom: s.nom })),
  }))
}

export function creerAgendaHttp(fetcher: Fetcher = (...args) => fetch(...args)): AgendaApi {
  async function lire<T>(url: string): Promise<T> {
    let reponse: Response
    try {
      reponse = await fetcher(url, { headers: { Accept: 'application/json' } })
    } catch {
      throw new ErreurApi('Service indisponible', 'Impossible de joindre le serveur.')
    }
    if (!reponse.ok) throw await erreurDepuisReponse(reponse)
    return (await reponse.json()) as T
  }

  return {
    async listerAgences() {
      return normaliserAgences(await lire<unknown>('/api/agences'))
    },
    lireAgenda(agenceId, semaine) {
      return lire<Ceremonie[]>(
        `/api/agences/${encodeURIComponent(agenceId)}/agenda?semaine=${encodeURIComponent(semaine)}`,
      )
    },
  }
}
