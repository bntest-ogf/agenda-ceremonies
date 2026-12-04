import type { Ceremonie, DonneesPlanification, Referentiels, StatutCeremonie } from '../types'

interface ProblemDetails {
  title?: string
  detail?: string
  code?: string
}

export class ErreurApi extends Error {
  readonly status: number
  readonly problem: ProblemDetails

  constructor(
    status: number,
    problem: ProblemDetails,
  ) {
    super(problem.detail || problem.title || `La requête a échoué (HTTP ${status}).`)
    this.name = 'ErreurApi'
    this.status = status
    this.problem = problem
  }
}

export async function obtenirReferentiels(): Promise<Referentiels> {
  return requeteJson<Referentiels>('/api/v1/agences')
}

export async function obtenirAgenda(agenceId: string, semaine: string): Promise<Ceremonie[]> {
  const url = `/api/v1/agences/${encodeURIComponent(agenceId)}/agenda?semaine=${encodeURIComponent(semaine)}`
  return requeteJson<Ceremonie[]>(url)
}

export async function planifierCeremonie(donnees: DonneesPlanification): Promise<void> {
  await requeteJson<{ id: string; statut: string }>('/api/v1/ceremonies', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      referenceDossier: donnees.referenceDossier,
      type: donnees.type,
      agenceId: donnees.agenceId,
      salleId: donnees.salleId,
      equipeId: donnees.equipeId,
      debutUtc: donnees.debut,
      dureeMinutes: donnees.dureeMinutes,
    }),
  })
}

export async function changerStatut(id: string, statut: StatutCeremonie): Promise<void> {
  const reponse = await fetch(`/api/v1/ceremonies/${encodeURIComponent(id)}/statut`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ statut }),
  })
  if (!reponse.ok) throw await erreurDepuisReponse(reponse)
}

async function requeteJson<T>(url: string, options?: RequestInit): Promise<T> {
  const reponse = await fetch(url, options)
  if (!reponse.ok) throw await erreurDepuisReponse(reponse)
  let corps: unknown
  try {
    corps = await reponse.json()
  } catch {
    throw new Error('La réponse du serveur ne contient pas de JSON valide.')
  }

  return corps as T
}

async function erreurDepuisReponse(reponse: Response): Promise<ErreurApi> {
  let corps: unknown
  try {
    corps = await reponse.json()
  } catch {
    return new ErreurApi(reponse.status, {
      title: `La requête a échoué (HTTP ${reponse.status}).`,
    })
  }

  const problem = estObjet(corps) ? corps : {}
  return new ErreurApi(reponse.status, {
    title: chaineOuVide(problem.title),
    detail: chaineOuVide(problem.detail),
    code: chaineOuVide(problem.code),
  })
}

function estObjet(valeur: unknown): valeur is Record<string, unknown> {
  return typeof valeur === 'object' && valeur !== null
}

function chaineOuVide(valeur: unknown): string | undefined {
  return typeof valeur === 'string' ? valeur : undefined
}
