import { flushPromises, mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { createMemoryHistory } from 'vue-router'
import { creerAgendaHttp } from '../api/agendaHttp'
import { creerAgendaMock } from '../api/agendaMock'
import { ErreurApi, type AgendaApi } from '../api/types'
import { creerRouteur } from '../../../router'
import AgendaSemaine from './AgendaSemaine.vue'
import { decalerSemaine, heureLocale, joursDeLaSemaine, semaineDeDate } from '../composables/semaine'

async function monter(api: AgendaApi) {
  const w = mount(AgendaSemaine, { props: { api, maintenant: () => new Date('2026-12-09T10:00:00Z') } })
  await flushPromises()
  return w
}

describe('semaine ISO', () => {
  it('doit passer à la semaine suivante quand on franchit la fin d’année', () => {
    expect(decalerSemaine('2026-W53', 1)).toBe('2027-W01')
    expect(decalerSemaine('2027-W01', -1)).toBe('2026-W53')
  })

  it('doit retourner lundi à dimanche quand on liste les jours', () => {
    const jours = joursDeLaSemaine('2026-W50')
    expect(jours[0]).toBe('2026-12-07')
    expect(jours[6]).toBe('2026-12-13')
    expect(semaineDeDate(new Date('2026-12-09T00:00:00Z'))).toBe('2026-W50')
  })

  it('doit afficher l’heure du fuseau de l’agence quand l’instant est en UTC', () => {
    expect(heureLocale('2026-12-07T09:00:00Z', 'Europe/Paris')).toBe('10:00')
    expect(heureLocale('2026-12-07T09:00:00Z', 'America/Cayenne')).toBe('06:00')
  })
})

describe('AgendaSemaine', () => {
  it('doit afficher chargement quand la réponse est en attente', async () => {
    const api: AgendaApi = { listerAgences: () => new Promise(() => {}), lireAgenda: vi.fn() }
    const w = mount(AgendaSemaine, { props: { api, maintenant: () => new Date('2026-12-09T10:00:00Z') } })
    expect(w.find('[data-test=chargement]').exists()).toBe(true)
  })

  it('doit afficher les cérémonies par jour avec salle, référence, horaires et statut quand l’agenda est chargé', async () => {
    const w = await monter(creerAgendaMock())

    const lignes = w.findAll('[data-test=ceremonie]')
    expect(lignes).toHaveLength(3)
    expect(lignes[0]!.text()).toContain('Salle A')
    expect(lignes[0]!.text()).toContain('DOS-2026-0412')
    expect(lignes[0]!.text()).toContain('Confirmée')
    expect(lignes[1]!.text()).toContain('À confirmer')
  })

  it('doit distinguer les annulées et les masquer quand on coche masquer', async () => {
    const w = await monter(creerAgendaMock())
    expect(w.findAll('.ceremonie--annulee')).toHaveLength(1)

    await w.find('[data-test=masquer-annulees]').setValue(true)

    expect(w.findAll('[data-test=ceremonie]')).toHaveLength(2)
    expect(w.find('.ceremonie--annulee').exists()).toBe(false)
  })

  it('doit afficher l’état vide quand l’agence n’a aucune cérémonie', async () => {
    const w = await monter(creerAgendaMock())

    await w.find('[data-test=agence]').setValue('agence-cayenne')
    await flushPromises()

    expect(w.find('[data-test=vide]').exists()).toBe(true)
  })

  it('doit demander la semaine précédente et suivante quand on navigue', async () => {
    const lireAgenda = vi.fn().mockResolvedValue([])
    const api: AgendaApi = { listerAgences: creerAgendaMock().listerAgences, lireAgenda }
    const w = await monter(api)
    const initiale = w.find('[data-test=semaine]').text()

    await w.find('[data-test=suivante]').trigger('click')
    await flushPromises()
    expect(w.find('[data-test=semaine]').text()).toBe(decalerSemaine(initiale, 1))

    await w.find('[data-test=precedente]').trigger('click')
    await w.find('[data-test=precedente]').trigger('click')
    await flushPromises()
    expect(lireAgenda).toHaveBeenLastCalledWith('agence-paris', decalerSemaine(initiale, -1))
  })

  it('doit afficher title et detail du ProblemDetails quand l’API répond en erreur', async () => {
    const api: AgendaApi = {
      listerAgences: creerAgendaMock().listerAgences,
      lireAgenda: () => Promise.reject(new ErreurApi('Agence introuvable', "L'agence demandée n'existe pas.")),
    }
    const w = await monter(api)

    const alerte = w.find('[data-test=erreur]')
    expect(alerte.text()).toContain('Agence introuvable')
    expect(alerte.text()).toContain("L'agence demandée n'existe pas.")
  })
})

describe('creerAgendaHttp', () => {
  it('doit lire title et detail quand la réponse est un ProblemDetails', async () => {
    const fetcher = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ title: 'Semaine invalide', detail: 'Format attendu AAAA-Www', code: 'validation' }), {
        status: 400,
      }),
    ) as unknown as typeof fetch

    const erreur = await creerAgendaHttp(fetcher).lireAgenda('x', 'n/importe').catch((e) => e)

    expect(erreur).toBeInstanceOf(ErreurApi)
    expect(erreur.message).toBe('Semaine invalide')
    expect(erreur.detail).toBe('Format attendu AAAA-Www')
  })

  it('doit appeler la route du contrat quand on lit un agenda', async () => {
    const fetcher = vi.fn().mockResolvedValue(new Response('[]')) as unknown as typeof fetch

    await creerAgendaHttp(fetcher).lireAgenda('ag 1', '2026-W50')

    expect(fetcher).toHaveBeenCalledWith('/api/agences/ag%201/agenda?semaine=2026-W50', expect.anything())
  })
})

describe('routeur', () => {
  it('doit résoudre la route agenda quand on navigue vers /agenda', async () => {
    const routeur = creerRouteur(createMemoryHistory())
    await routeur.push('/')
    expect(routeur.currentRoute.value.name).toBe('agenda')
  })
})

