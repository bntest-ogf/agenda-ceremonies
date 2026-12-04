import { computed, ref, watch } from 'vue'
import { ErreurApi, type AgendaApi, type Agence, type Ceremonie } from '../api/types'
import { dateLocale, decalerSemaine, semaineCourante } from './semaine'

export type Etat = 'chargement' | 'pret' | 'erreur'

export interface MessageErreur {
  title: string
  detail?: string
}

function versMessage(e: unknown): MessageErreur {
  if (e instanceof ErreurApi) return { title: e.message, detail: e.detail }
  return { title: 'Erreur inattendue', detail: "Le chargement de l'agenda a échoué." }
}

export function useAgenda(api: AgendaApi, maintenant: () => Date = () => new Date()) {
  const agences = ref<Agence[]>([])
  const agenceId = ref<string>('')
  const semaine = ref<string>('')
  const ceremonies = ref<Ceremonie[]>([])
  const etat = ref<Etat>('chargement')
  const erreur = ref<MessageErreur | null>(null)
  const masquerAnnulees = ref(false)
  let sequence = 0

  const agence = computed(() => agences.value.find((a) => a.id === agenceId.value))
  const fuseau = computed(() => agence.value?.fuseau ?? 'UTC')

  const visibles = computed(() =>
    masquerAnnulees.value ? ceremonies.value.filter((c) => c.statut !== 'annulee') : ceremonies.value,
  )

  async function chargerAgenda() {
    if (!agenceId.value || !semaine.value) return
    const courante = ++sequence
    etat.value = 'chargement'
    erreur.value = null
    try {
      const resultat = await api.lireAgenda(agenceId.value, semaine.value)
      if (courante !== sequence) return
      ceremonies.value = [...resultat].sort((a, b) => a.debut.localeCompare(b.debut))
      etat.value = 'pret'
    } catch (e) {
      if (courante !== sequence) return
      ceremonies.value = []
      erreur.value = versMessage(e)
      etat.value = 'erreur'
    }
  }

  async function initialiser() {
    etat.value = 'chargement'
    erreur.value = null
    try {
      agences.value = await api.listerAgences()
    } catch (e) {
      erreur.value = versMessage(e)
      etat.value = 'erreur'
      return
    }
    const premiere = agences.value[0]
    if (!premiere) {
      etat.value = 'pret'
      return
    }
    semaine.value = semaineCourante(maintenant(), premiere.fuseau)
    agenceId.value = premiere.id
  }

  watch([agenceId, semaine], chargerAgenda)

  function choisirAgence(id: string) {
    if (id === agenceId.value) return
    const cible = agences.value.find((a) => a.id === id)
    if (!cible) return
    semaine.value = semaineCourante(maintenant(), cible.fuseau)
    agenceId.value = id
  }

  const semainePrecedente = () => (semaine.value = decalerSemaine(semaine.value, -1))
  const semaineSuivante = () => (semaine.value = decalerSemaine(semaine.value, 1))

  function reessayer() {
    return agences.value.length ? chargerAgenda() : initialiser()
  }

  return {
    agences,
    agenceId,
    semaine,
    etat,
    erreur,
    masquerAnnulees,
    fuseau,
    ceremonies,
    visibles,
    initialiser,
    choisirAgence,
    semainePrecedente,
    semaineSuivante,
    reessayer,
    jourLocal: (c: Ceremonie) => dateLocale(c.debut, fuseau.value),
  }
}
