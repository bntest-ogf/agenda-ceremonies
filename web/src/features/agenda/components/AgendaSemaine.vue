<script setup lang="ts">
import { computed, onMounted } from 'vue'
import type { AgendaApi } from '../api/types'
import { creerAgendaHttp } from '../api/agendaHttp'
import { useAgenda } from '../composables/useAgenda'
import { heureLocale, joursDeLaSemaine, libelleJour } from '../composables/semaine'

const props = defineProps<{ api?: AgendaApi; maintenant?: () => Date }>()

const a = useAgenda(props.api ?? creerAgendaHttp(), props.maintenant)
const {
  agences, agenceId, semaine, etat, erreur, masquerAnnulees, fuseau, visibles,
} = a

const libellesStatut = {
  a_confirmer: 'À confirmer',
  confirmee: 'Confirmée',
  annulee: 'Annulée',
} as const

const jours = computed(() => (semaine.value ? joursDeLaSemaine(semaine.value) : []))
const salles = computed(() => agences.value.find((x) => x.id === agenceId.value)?.salles ?? [])

function nomSalle(id: string) {
  return salles.value.find((s) => s.id === id)?.nom ?? id
}

function ceremoniesDuJour(jour: string) {
  return visibles.value.filter((c) => a.jourLocal(c) === jour)
}

function surChoixAgence(e: Event) {
  a.choisirAgence((e.target as HTMLSelectElement).value)
}

onMounted(a.initialiser)
</script>

<template>
  <section class="agenda" aria-labelledby="agenda-titre">
    <h1 id="agenda-titre">Agenda de la semaine</h1>

    <div class="agenda__barre">
      <label>
        Agence
        <select data-test="agence" :value="agenceId" @change="surChoixAgence">
          <option v-for="ag in agences" :key="ag.id" :value="ag.id">{{ ag.nom }}</option>
        </select>
      </label>

      <button type="button" data-test="precedente" :disabled="!agenceId" @click="a.semainePrecedente">
        ← Semaine précédente
      </button>
      <strong data-test="semaine">{{ semaine }}</strong>
      <button type="button" data-test="suivante" :disabled="!agenceId" @click="a.semaineSuivante">
        Semaine suivante →
      </button>

      <label>
        <input v-model="masquerAnnulees" type="checkbox" data-test="masquer-annulees" />
        Masquer les annulées
      </label>
    </div>

    <p v-if="etat === 'chargement'" role="status" data-test="chargement">Chargement…</p>

    <div v-else-if="etat === 'erreur' && erreur" role="alert" data-test="erreur">
      <p class="agenda__erreur-titre">{{ erreur.title }}</p>
      <p v-if="erreur.detail">{{ erreur.detail }}</p>
      <button type="button" data-test="reessayer" @click="a.reessayer">Réessayer</button>
    </div>

    <p v-else-if="visibles.length === 0" data-test="vide">Aucune cérémonie cette semaine.</p>

    <div v-else class="agenda__jours">
      <template v-for="jour in jours" :key="jour">
        <article v-if="ceremoniesDuJour(jour).length" :data-test="`jour-${jour}`">
          <h2>{{ libelleJour(jour) }}</h2>
          <ul>
            <li
              v-for="c in ceremoniesDuJour(jour)"
              :key="c.id"
              :class="['ceremonie', `ceremonie--${c.statut}`]"
              data-test="ceremonie"
            >
              <span data-test="salle">{{ nomSalle(c.salleId) }}</span> —
              <span data-test="reference">{{ c.referenceDossier }}</span>
              ({{ c.type }}) :
              <time :datetime="c.debut">{{ heureLocale(c.debut, fuseau) }}</time>–<time :datetime="c.fin">{{ heureLocale(c.fin, fuseau) }}</time>
              <span class="statut" data-test="statut">{{ libellesStatut[c.statut] }}</span>
            </li>
          </ul>
        </article>
      </template>
    </div>
  </section>
</template>

<style scoped>
.agenda__barre { display: flex; gap: 1rem; align-items: center; flex-wrap: wrap; }
.ceremonie--annulee { text-decoration: line-through; opacity: 0.6; }
.statut { margin-left: 0.5rem; font-weight: 600; }
</style>

