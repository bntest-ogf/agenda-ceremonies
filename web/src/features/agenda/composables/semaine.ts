const PATRON = /^(\d{4})-W(\d{2})$/

function lundiDeLaSemaine(semaine: string): Date {
  const m = PATRON.exec(semaine)
  if (!m) throw new Error(`Semaine invalide : ${semaine}`)
  const annee = Number(m[1])
  const num = Number(m[2])
  const jour = new Date(Date.UTC(annee, 0, 4)).getUTCDay() || 7
  return new Date(Date.UTC(annee, 0, 4 - (jour - 1) + (num - 1) * 7))
}

export function semaineDeDate(date: Date): string {
  const d = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), date.getUTCDate()))
  const jour = d.getUTCDay() || 7
  d.setUTCDate(d.getUTCDate() + 4 - jour)
  const debutAnnee = Date.UTC(d.getUTCFullYear(), 0, 1)
  const num = Math.ceil(((d.getTime() - debutAnnee) / 86400000 + 1) / 7)
  return `${d.getUTCFullYear()}-W${String(num).padStart(2, '0')}`
}

export function decalerSemaine(semaine: string, delta: number): string {
  const lundi = lundiDeLaSemaine(semaine)
  lundi.setUTCDate(lundi.getUTCDate() + delta * 7)
  return semaineDeDate(lundi)
}

/** Date locale (AAAA-MM-JJ) d'un instant dans le fuseau donné. */
export function dateLocale(instant: string, fuseau: string): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: fuseau,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date(instant))
}

export function heureLocale(instant: string, fuseau: string): string {
  return new Intl.DateTimeFormat('fr-FR', {
    timeZone: fuseau,
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(new Date(instant))
}

/** Les sept dates (AAAA-MM-JJ) du lundi au dimanche. */
export function joursDeLaSemaine(semaine: string): string[] {
  const lundi = lundiDeLaSemaine(semaine)
  return Array.from({ length: 7 }, (_, i) => {
    const d = new Date(lundi)
    d.setUTCDate(lundi.getUTCDate() + i)
    return d.toISOString().slice(0, 10)
  })
}

export function libelleJour(date: string): string {
  return new Intl.DateTimeFormat('fr-FR', {
    timeZone: 'UTC',
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  }).format(new Date(`${date}T00:00:00Z`))
}

export function semaineCourante(maintenant: Date, fuseau: string): string {
  return semaineDeDate(new Date(`${dateLocale(maintenant.toISOString(), fuseau)}T00:00:00Z`))
}
