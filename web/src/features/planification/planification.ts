import type { ErreursFormulaire, StatutCeremonie } from './types'

export interface FormulairePlanification {
  referenceDossier: string
  type: string
  agenceId: string
  salleId: string
  equipeId: string
  debutDate: string
  debutHeure: string
  dureeMinutes: number
}

const FORMAT_REFERENCE_DOSSIER = /^DOS-\d{4}-\d{4}$/

export function validerPlanification(formulaire: FormulairePlanification): ErreursFormulaire {
  const erreurs: ErreursFormulaire = {}

  if (!FORMAT_REFERENCE_DOSSIER.test(formulaire.referenceDossier.trim())) {
    erreurs.referenceDossier = 'La référence doit respecter le format DOS-AAAA-NNNN.'
  }
  if (!formulaire.type) erreurs.type = 'Sélectionnez un type de cérémonie.'
  if (!formulaire.agenceId) erreurs.agenceId = 'Sélectionnez une agence.'
  if (!formulaire.salleId) erreurs.salleId = 'Sélectionnez une salle.'
  if (!formulaire.equipeId) erreurs.equipeId = 'Sélectionnez une équipe.'
  if (!formulaire.debutDate) erreurs.debutDate = 'Sélectionnez une date.'
  if (!formulaire.debutHeure) erreurs.debutHeure = 'Sélectionnez une heure de début.'

  const duree = formulaire.dureeMinutes
  if (!Number.isInteger(duree) || duree < 15 || duree > 240 || duree % 5 !== 0) {
    erreurs.dureeMinutes = 'La durée doit être un multiple de 5, entre 15 et 240 minutes.'
  }

  if (formulaire.debutHeure && Number.isInteger(duree) && duree > 0) {
    const [heures, minutes] = formulaire.debutHeure.split(':').map(Number)
    if (heures * 60 + minutes + duree > 24 * 60) {
      erreurs.debutHeure = 'La cérémonie ne peut pas se terminer après minuit dans le fuseau de l’agence.'
    }
  }

  return erreurs
}

export function actionsDisponibles(statut: StatutCeremonie): StatutCeremonie[] {
  switch (statut) {
    case 'a_confirmer':
      return ['confirmee', 'annulee']
    case 'confirmee':
      return ['annulee']
    case 'annulee':
      return []
  }
}

export function dateHeureVersUtc(date: string, heure: string, fuseauIana: string): string {
  const [annee, mois, jour] = date.split('-').map(Number)
  const [heures, minutes] = heure.split(':').map(Number)
  const cible = Date.UTC(annee, mois - 1, jour, heures, minutes)
  let instant = cible

  for (let tentative = 0; tentative < 4; tentative += 1) {
    const parties = obtenirPartiesDate(instant, fuseauIana)
    const commeUtc = Date.UTC(
      parties.annee,
      parties.mois - 1,
      parties.jour,
      parties.heures,
      parties.minutes,
    )
    const correction = cible - commeUtc
    instant += correction
    if (correction === 0) break
  }

  const partiesFinales = obtenirPartiesDate(instant, fuseauIana)
  if (
    partiesFinales.annee !== annee ||
    partiesFinales.mois !== mois ||
    partiesFinales.jour !== jour ||
    partiesFinales.heures !== heures ||
    partiesFinales.minutes !== minutes
  ) {
    throw new RangeError('Cette heure locale n’existe pas dans le fuseau de l’agence.')
  }

  return new Date(instant).toISOString()
}

export function semaineIsoPourDate(date: string): string {
  const [annee, mois, jour] = date.split('-').map(Number)
  const jeudi = new Date(Date.UTC(annee, mois - 1, jour))
  jeudi.setUTCDate(jeudi.getUTCDate() + 4 - (jeudi.getUTCDay() || 7))
  const anneeIso = jeudi.getUTCFullYear()
  const debutAnnee = new Date(Date.UTC(anneeIso, 0, 1))
  const numeroSemaine = Math.ceil(((jeudi.getTime() - debutAnnee.getTime()) / 86400000 + 1) / 7)
  return `${anneeIso}-W${String(numeroSemaine).padStart(2, '0')}`
}

export function dateDansFuseau(fuseauIana: string, instant: Date): string {
  const parties = new Intl.DateTimeFormat('en-CA', {
    timeZone: fuseauIana,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(instant)
  const valeurs = Object.fromEntries(parties.map(({ type, value }) => [type, value]))
  return `${valeurs.year}-${valeurs.month}-${valeurs.day}`
}

function obtenirPartiesDate(instant: number, fuseauIana: string) {
  const parties = new Intl.DateTimeFormat('en-GB', {
    timeZone: fuseauIana,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(new Date(instant))
  const valeurs = Object.fromEntries(parties.map(({ type, value }) => [type, Number(value)]))
  return {
    annee: valeurs.year,
    mois: valeurs.month,
    jour: valeurs.day,
    heures: valeurs.hour,
    minutes: valeurs.minute,
  }
}
