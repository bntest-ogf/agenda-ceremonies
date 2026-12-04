export type StatutCeremonie = 'a_confirmer' | 'confirmee' | 'annulee'

export interface Agence {
  id: string
  nom: string
  fuseauIana: string
}

export interface Salle {
  id: string
  nom: string
  agenceId: string
}

export interface Equipe {
  id: string
  code: string
  agenceId: string
}

export interface TypeCeremonie {
  code: string
}

export interface Referentiels {
  agences: Agence[]
  salles: Salle[]
  equipes: Equipe[]
  types: TypeCeremonie[]
}

export interface Ceremonie {
  id: string
  referenceDossier: string
  type: string
  agenceId: string
  salleId: string
  equipeId: string
  debut: string
  dureeMinutes: number
  fin: string
  statut: StatutCeremonie
}

export interface DonneesPlanification {
  referenceDossier: string
  type: string
  agenceId: string
  salleId: string
  equipeId: string
  debut: string
  dureeMinutes: number
}

export type ErreursFormulaire = Partial<
  Record<
    'referenceDossier' | 'type' | 'agenceId' | 'salleId' | 'equipeId' | 'debutDate' | 'debutHeure' | 'dureeMinutes',
    string
  >
>
