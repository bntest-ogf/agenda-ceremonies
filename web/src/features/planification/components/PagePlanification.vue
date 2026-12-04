<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { changerStatut, ErreurApi, obtenirAgenda, obtenirReferentiels, planifierCeremonie } from '../api/planificationApi'
import { actionsDisponibles, dateDansFuseau, dateHeureVersUtc, semaineIsoPourDate, validerPlanification } from '../planification'
import type { Ceremonie, ErreursFormulaire, Referentiels, StatutCeremonie } from '../types'

const referentiels = ref<Referentiels>({ agences: [], salles: [], equipes: [], types: [] })
const ceremonies = ref<Ceremonie[]>([])
const formulaire = reactive({
  referenceDossier: '',
  type: '',
  agenceId: '',
  salleId: '',
  equipeId: '',
  debutDate: '',
  debutHeure: '',
  dureeMinutes: 60,
})
const dateAgenda = ref('')
const erreursFormulaire = ref<ErreursFormulaire>({})
const erreur = ref('')
const succes = ref('')
const chargementReferentiels = ref(true)
const chargementAgenda = ref(false)
const envoiEnCours = ref(false)
const actionEnCoursId = ref('')

const agenceSelectionnee = computed(() =>
  referentiels.value.agences.find(({ id }) => id === formulaire.agenceId),
)
const sallesDisponibles = computed(() =>
  referentiels.value.salles.filter(({ agenceId }) => agenceId === formulaire.agenceId),
)
const equipesDisponibles = computed(() =>
  referentiels.value.equipes.filter(({ agenceId }) => agenceId === formulaire.agenceId),
)
const semaineAgenda = computed(() => (dateAgenda.value ? semaineIsoPourDate(dateAgenda.value) : ''))

onMounted(async () => {
  try {
    referentiels.value = await obtenirReferentiels()
    const premiereAgence = referentiels.value.agences[0]
    if (premiereAgence) {
      formulaire.agenceId = premiereAgence.id
      dateAgenda.value = dateDansFuseau(premiereAgence.fuseauIana, new Date())
      await chargerAgenda()
    }
  } catch (cause) {
    erreur.value = messageErreur(cause)
  } finally {
    chargementReferentiels.value = false
  }
})

async function chargerAgenda(): Promise<void> {
  if (!formulaire.agenceId || !semaineAgenda.value) {
    ceremonies.value = []
    return
  }
  chargementAgenda.value = true
  try {
    ceremonies.value = await obtenirAgenda(formulaire.agenceId, semaineAgenda.value)
  } finally {
    chargementAgenda.value = false
  }
}

async function changerAgence(): Promise<void> {
  formulaire.salleId = ''
  formulaire.equipeId = ''
  const agence = agenceSelectionnee.value
  if (agence) dateAgenda.value = dateDansFuseau(agence.fuseauIana, new Date())
  erreur.value = ''
  try {
    await chargerAgenda()
  } catch (cause) {
    erreur.value = messageErreur(cause)
  }
}

async function changerSemaine(): Promise<void> {
  erreur.value = ''
  try {
    await chargerAgenda()
  } catch (cause) {
    erreur.value = messageErreur(cause)
  }
}

async function soumettrePlanification(): Promise<void> {
  succes.value = ''
  erreur.value = ''
  erreursFormulaire.value = validerPlanification(formulaire)
  if (Object.keys(erreursFormulaire.value).length > 0) return

  const agence = agenceSelectionnee.value
  if (!agence) {
    erreur.value = 'Sélectionnez une agence valide.'
    return
  }

  let debut: string
  try {
    debut = dateHeureVersUtc(formulaire.debutDate, formulaire.debutHeure, agence.fuseauIana)
  } catch (cause) {
    erreursFormulaire.value = {
      ...erreursFormulaire.value,
      debutHeure: messageErreur(cause),
    }
    return
  }

  envoiEnCours.value = true
  try {
    await planifierCeremonie({
      referenceDossier: formulaire.referenceDossier.trim(),
      type: formulaire.type,
      agenceId: formulaire.agenceId,
      salleId: formulaire.salleId,
      equipeId: formulaire.equipeId,
      debut,
      dureeMinutes: formulaire.dureeMinutes,
    })
    formulaire.referenceDossier = ''
    formulaire.type = ''
    formulaire.salleId = ''
    formulaire.equipeId = ''
    formulaire.debutDate = ''
    formulaire.debutHeure = ''
    formulaire.dureeMinutes = 60
    succes.value = 'La cérémonie a été planifiée.'
    try {
      await chargerAgenda()
    } catch (cause) {
      erreur.value = `Cérémonie créée, mais l’agenda n’a pas pu être actualisé : ${messageErreur(cause)}`
    }
  } catch (cause) {
    erreur.value = messageErreur(cause)
  } finally {
    envoiEnCours.value = false
  }
}

async function appliquerStatut(ceremonie: Ceremonie, statut: StatutCeremonie): Promise<void> {
  erreur.value = ''
  succes.value = ''
  actionEnCoursId.value = ceremonie.id
  try {
    await changerStatut(ceremonie.id, statut)
    succes.value = `Le statut est passé à « ${libelleStatut(statut)} ».`
    try {
      await chargerAgenda()
    } catch (cause) {
      erreur.value = `Statut modifié, mais l’agenda n’a pas pu être actualisé : ${messageErreur(cause)}`
    }
  } catch (cause) {
    erreur.value = messageErreur(cause)
  } finally {
    actionEnCoursId.value = ''
  }
}

function messageErreur(cause: unknown): string {
  if (cause instanceof ErreurApi) {
    const libelles: Record<string, string> = {
      conflit_salle: 'La salle est déjà réservée sur ce créneau.',
      conflit_equipe: 'L’équipe est déjà mobilisée sur ce créneau.',
      validation: 'Les données saisies ne sont pas valides.',
    }
    const detail = cause.problem.detail || cause.problem.title || `Erreur HTTP ${cause.status}.`
    const libelle = cause.problem.code ? libelles[cause.problem.code] : undefined
    return libelle ? `${libelle} ${detail}` : detail
  }
  if (cause instanceof Error) return cause.message
  return 'Une erreur inattendue est survenue.'
}

function libelleStatut(statut: StatutCeremonie): string {
  return {
    a_confirmer: 'À confirmer',
    confirmee: 'Confirmée',
    annulee: 'Annulée',
  }[statut]
}

function libelleAction(statut: StatutCeremonie): string {
  return statut === 'confirmee' ? 'Confirmer' : 'Annuler'
}

function afficherDebut(debut: string): string {
  const fuseauIana = agenceSelectionnee.value?.fuseauIana
  return new Intl.DateTimeFormat('fr-FR', {
    dateStyle: 'short',
    timeStyle: 'short',
    ...(fuseauIana ? { timeZone: fuseauIana } : {}),
  }).format(new Date(debut))
}
</script>

<template>
  <main class="planification">
    <header>
      <h1>Planifier une cérémonie</h1>
      <p>Les salles et les équipes disponibles dépendent de l’agence sélectionnée.</p>
    </header>

    <p v-if="erreur" class="message message--erreur" role="alert">{{ erreur }}</p>
    <p v-if="succes" class="message message--succes" role="status">{{ succes }}</p>
    <p v-if="chargementReferentiels" role="status">Chargement des référentiels…</p>

    <form v-else @submit.prevent="soumettrePlanification">
      <div class="champs">
        <label for="referenceDossier">Référence du dossier</label>
        <input id="referenceDossier" v-model="formulaire.referenceDossier" autocomplete="off" />
        <span v-if="erreursFormulaire.referenceDossier" class="erreur-champ">
          {{ erreursFormulaire.referenceDossier }}
        </span>

        <label for="type">Type de cérémonie</label>
        <select id="type" v-model="formulaire.type">
          <option value="">Sélectionner un type</option>
          <option v-for="type in referentiels.types" :key="type.code" :value="type.code">
            {{ type.code }}
          </option>
        </select>
        <span v-if="erreursFormulaire.type" class="erreur-champ">{{ erreursFormulaire.type }}</span>

        <label for="agence">Agence</label>
        <select id="agence" v-model="formulaire.agenceId" @change="changerAgence">
          <option value="">Sélectionner une agence</option>
          <option v-for="agence in referentiels.agences" :key="agence.id" :value="agence.id">
            {{ agence.nom }}
          </option>
        </select>
        <span v-if="erreursFormulaire.agenceId" class="erreur-champ">
          {{ erreursFormulaire.agenceId }}
        </span>

        <label for="salle">Salle</label>
        <select id="salle" v-model="formulaire.salleId" :disabled="!formulaire.agenceId">
          <option value="">Sélectionner une salle</option>
          <option v-for="salle in sallesDisponibles" :key="salle.id" :value="salle.id">
            {{ salle.nom }}
          </option>
        </select>
        <span v-if="erreursFormulaire.salleId" class="erreur-champ">
          {{ erreursFormulaire.salleId }}
        </span>

        <label for="equipe">Équipe</label>
        <select id="equipe" v-model="formulaire.equipeId" :disabled="!formulaire.agenceId">
          <option value="">Sélectionner une équipe</option>
          <option v-for="equipe in equipesDisponibles" :key="equipe.id" :value="equipe.id">
            {{ equipe.code }}
          </option>
        </select>
        <span v-if="erreursFormulaire.equipeId" class="erreur-champ">
          {{ erreursFormulaire.equipeId }}
        </span>

        <label for="debutDate">Date</label>
        <input id="debutDate" v-model="formulaire.debutDate" type="date" />
        <span v-if="erreursFormulaire.debutDate" class="erreur-champ">
          {{ erreursFormulaire.debutDate }}
        </span>

        <label for="debutHeure">Heure de début (heure de l’agence)</label>
        <input id="debutHeure" v-model="formulaire.debutHeure" type="time" />
        <span v-if="erreursFormulaire.debutHeure" class="erreur-champ">
          {{ erreursFormulaire.debutHeure }}
        </span>

        <label for="dureeMinutes">Durée (minutes)</label>
        <input
          id="dureeMinutes"
          v-model.number="formulaire.dureeMinutes"
          type="number"
          min="15"
          max="240"
          step="5"
        />
        <span v-if="erreursFormulaire.dureeMinutes" class="erreur-champ">
          {{ erreursFormulaire.dureeMinutes }}
        </span>
      </div>
      <button type="submit" :disabled="envoiEnCours">Planifier</button>
    </form>

    <section class="agenda" aria-labelledby="titre-agenda">
      <h2 id="titre-agenda">Cérémonies de la semaine</h2>
      <div class="semaine">
        <label for="dateAgenda">Semaine contenant le</label>
        <input
          id="dateAgenda"
          v-model="dateAgenda"
          type="date"
          :disabled="!formulaire.agenceId"
          @change="changerSemaine"
        />
        <span v-if="semaineAgenda">({{ semaineAgenda }})</span>
      </div>
      <p v-if="chargementAgenda" role="status">Actualisation de l’agenda…</p>
      <p v-else-if="ceremonies.length === 0">Aucune cérémonie pour cette semaine.</p>
      <ul v-else class="liste-ceremonies">
        <li v-for="ceremonie in ceremonies" :key="ceremonie.id">
          <div>
            <strong>{{ ceremonie.referenceDossier }}</strong>
            <span>{{ ceremonie.type }} · {{ afficherDebut(ceremonie.debut) }}</span>
            <span>Statut : {{ libelleStatut(ceremonie.statut) }}</span>
          </div>
          <div v-if="actionsDisponibles(ceremonie.statut).length" class="actions">
            <button
              v-for="statut in actionsDisponibles(ceremonie.statut)"
              :key="statut"
              type="button"
              :disabled="actionEnCoursId === ceremonie.id"
              @click="appliquerStatut(ceremonie, statut)"
            >
              {{ libelleAction(statut) }}
            </button>
          </div>
        </li>
      </ul>
    </section>
  </main>
</template>

<style scoped>
.planification {
  max-width: 760px;
  margin: 0 auto;
  padding: 2rem;
  text-align: left;
}

header {
  margin-bottom: 1.5rem;
}

h1 {
  margin: 0 0 0.5rem;
  font-size: 2rem;
}

.champs {
  display: grid;
  grid-template-columns: minmax(10rem, 1fr) minmax(14rem, 2fr);
  gap: 0.75rem 1rem;
  align-items: center;
  margin-bottom: 1rem;
}

input,
select,
button {
  font: inherit;
}

input,
select {
  box-sizing: border-box;
  width: 100%;
  min-height: 2.5rem;
  padding: 0.35rem 0.5rem;
}

button {
  min-height: 2.5rem;
  padding: 0.4rem 0.8rem;
  cursor: pointer;
}

button:disabled {
  cursor: wait;
}

.erreur-champ {
  grid-column: 2;
  color: #b42318;
  font-size: 0.9rem;
}

.message {
  margin: 1rem 0;
  padding: 0.75rem;
  border: 1px solid currentColor;
}

.message--erreur,
.erreur-champ {
  color: #b42318;
}

.message--succes {
  color: #176b3a;
}

.agenda {
  margin-top: 2.5rem;
  border-top: 1px solid #d0d7de;
  padding-top: 1.5rem;
}

.semaine {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin: 1rem 0;
}

.semaine input {
  max-width: 12rem;
}

.liste-ceremonies {
  display: grid;
  gap: 0.75rem;
  list-style: none;
  padding: 0;
}

.liste-ceremonies li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  border: 1px solid #d0d7de;
  border-radius: 0.35rem;
  padding: 0.9rem;
}

.liste-ceremonies li > div:first-child {
  display: grid;
  gap: 0.25rem;
}

.actions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

@media (max-width: 640px) {
  .planification {
    padding: 1rem;
  }

  .champs {
    grid-template-columns: 1fr;
  }

  .erreur-champ {
    grid-column: 1;
  }

  .liste-ceremonies li {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
