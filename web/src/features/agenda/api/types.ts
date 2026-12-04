export type Statut = 'a_confirmer' | 'confirmee' | 'annulee'

export interface Salle {
  id: string
  nom: string
}

export interface Agence {
  id: string
  nom: string
  fuseau: string
  salles: Salle[]
}

export interface Ceremonie {
  id: string
  referenceDossier: string
  type: string
  agenceId: string
  salleId: string
  debut: string
  dureeMinutes: number
  fin: string
  statut: Statut
}

export interface AgendaApi {
  listerAgences(): Promise<Agence[]>
  lireAgenda(agenceId: string, semaine: string): Promise<Ceremonie[]>
}

/** Erreur issue d'un ProblemDetails (RFC 9457) : seuls title/detail/code sont conservÃ©s. */
export class ErreurApi extends Error {
  readonly detail?: string
  readonly code?: string
  readonly status?: number

  constructor(title: string, detail?: string, code?: string, status?: number) {
    super(title)
    this.name = 'ErreurApi'
    this.detail = detail
    this.code = code
    this.status = status
  }
}

