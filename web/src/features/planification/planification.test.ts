import { flushPromises, mount } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import PagePlanification from './components/PagePlanification.vue'
import { actionsDisponibles, dateHeureVersUtc, semaineIsoPourDate, validerPlanification } from './planification'

const referentiels = {
  agences: [
    { id: 'agence-1', nom: 'Agence fictive 1', fuseauIana: 'Europe/Paris' },
    { id: 'agence-2', nom: 'Agence fictive 2', fuseauIana: 'America/Montreal' },
  ],
  salles: [
    { id: 'salle-1', nom: 'Salle A', agenceId: 'agence-1' },
    { id: 'salle-2', nom: 'Salle B', agenceId: 'agence-2' },
  ],
  equipes: [
    { id: 'equipe-1', code: 'EQUIPE-A', agenceId: 'agence-1' },
    { id: 'equipe-2', code: 'EQUIPE-B', agenceId: 'agence-2' },
  ],
  types: [{ code: 'Type fictif' }],
}

const ceremonie = {
  id: 'ceremonie-1',
  referenceDossier: 'DOS-2026-0412',
  type: 'Type fictif',
  agenceId: 'agence-1',
  salleId: 'salle-1',
  equipeId: 'equipe-1',
  debut: '2026-12-10T14:00:00Z',
  dureeMinutes: 60,
  fin: '2026-12-10T15:00:00Z',
  statut: 'a_confirmer' as const,
}

function reponseJson(corps: unknown, status = 200): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => corps,
  } as Response
}

function preparerApi(options: { conflit?: boolean } = {}) {
  let chargementsAgenda = 0
  let statut: 'a_confirmer' | 'confirmee' = 'a_confirmer'
  const fetchMock = vi.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
    const chemin = String(url)
    if (chemin.endsWith('/agences')) return reponseJson(referentiels)
    if (chemin.includes('/agenda?')) {
      chargementsAgenda += 1
      return reponseJson(chargementsAgenda === 1 ? [] : [{ ...ceremonie, statut }])
    }
    if (init?.method === 'POST' && options.conflit) {
      return reponseJson(
        { title: 'Conflit', detail: 'Créneau indisponible.', code: 'conflit_salle' },
        409,
      )
    }
    if (init?.method === 'POST') return reponseJson({ id: ceremonie.id, statut: ceremonie.statut }, 201)
    if (init?.method === 'PATCH') {
      statut = 'confirmee'
      return reponseJson({ ...ceremonie, statut })
    }
    throw new Error(`Requête inattendue : ${chemin}`)
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

async function remplirFormulaire(wrapper: ReturnType<typeof mount>) {
  await wrapper.find('#referenceDossier').setValue('DOS-2026-0412')
  await wrapper.find('#type').setValue('Type fictif')
  await wrapper.find('#salle').setValue('salle-1')
  await wrapper.find('#equipe').setValue('equipe-1')
  await wrapper.find('#debutDate').setValue('2026-12-10')
  await wrapper.find('#debutHeure').setValue('15:00')
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('planification', () => {
  it('doit refuser une référence invalide quand le formulaire est vérifié', () => {
    const erreurs = validerPlanification({
      referenceDossier: 'Dossier sans référence',
      type: 'Type fictif',
      agenceId: 'agence-1',
      salleId: 'salle-1',
      equipeId: 'equipe-1',
      debutDate: '2026-12-10',
      debutHeure: '15:00',
      dureeMinutes: 60,
    })

    expect(erreurs.referenceDossier).toContain('DOS-AAAA-NNNN')
  })

  it('doit refuser une durée hors limites ou non multiple de cinq quand le formulaire est vérifié', () => {
    for (const dureeMinutes of [10, 245, 17]) {
      const erreurs = validerPlanification({
        referenceDossier: 'DOS-2026-0412',
        type: 'Type fictif',
        agenceId: 'agence-1',
        salleId: 'salle-1',
        equipeId: 'equipe-1',
        debutDate: '2026-12-10',
        debutHeure: '15:00',
        dureeMinutes,
      })
      expect(erreurs.dureeMinutes).toBeTruthy()
    }
  })

  it('doit proposer uniquement les transitions autorisées quand le statut change', () => {
    expect(actionsDisponibles('a_confirmer')).toEqual(['confirmee', 'annulee'])
    expect(actionsDisponibles('confirmee')).toEqual(['annulee'])
    expect(actionsDisponibles('annulee')).toEqual([])
  })

  it('doit convertir l’heure de l’agence en UTC quand elle planifie une cérémonie', () => {
    expect(dateHeureVersUtc('2026-12-10', '15:00', 'Europe/Paris')).toBe('2026-12-10T14:00:00.000Z')
  })

  it('doit calculer la semaine ISO quand une date est sélectionnée', () => {
    expect(semaineIsoPourDate('2026-12-10')).toBe('2026-W50')
  })

  it('doit filtrer les salles et les équipes quand l’agence change', async () => {
    preparerApi()
    const wrapper = mount(PagePlanification)
    await flushPromises()

    expect(wrapper.find('#salle').text()).toContain('Salle A')
    expect(wrapper.find('#equipe').text()).toContain('EQUIPE-A')

    await wrapper.find('#agence').setValue('agence-2')
    await flushPromises()

    expect(wrapper.find('#salle').text()).toContain('Salle B')
    expect(wrapper.find('#salle').text()).not.toContain('Salle A')
    expect(wrapper.find('#equipe').text()).toContain('EQUIPE-B')
    expect(wrapper.find('#equipe').text()).not.toContain('EQUIPE-A')
  })

  it('doit afficher le ProblemDetails quand une salle est en conflit', async () => {
    preparerApi({ conflit: true })
    const wrapper = mount(PagePlanification)
    await flushPromises()
    await remplirFormulaire(wrapper)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.get('[role="alert"]').text()).toContain('La salle est déjà réservée')
    expect(wrapper.get('[role="alert"]').text()).toContain('Créneau indisponible.')
  })

  it('doit rafraîchir l’agenda après la planification et le changement de statut', async () => {
    const fetchMock = preparerApi()
    const wrapper = mount(PagePlanification)
    await flushPromises()
    await remplirFormulaire(wrapper)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/ceremonies',
      expect.objectContaining({
        method: 'POST',
        body: expect.stringContaining('"debutUtc":"2026-12-10T14:00:00.000Z"'),
      }),
    )
    expect(fetchMock.mock.calls.filter(([url]) => String(url).includes('/agenda?'))).toHaveLength(2)
    expect(wrapper.text()).toContain('DOS-2026-0412')
    expect(wrapper.text()).toContain('Confirmer')
    expect(wrapper.text()).toContain('Annuler')

    const boutonConfirmer = wrapper.findAll('button').find((bouton) => bouton.text() === 'Confirmer')
    expect(boutonConfirmer).toBeDefined()
    await boutonConfirmer!.trigger('click')
    await flushPromises()
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/ceremonies/ceremonie-1/statut',
      expect.objectContaining({ method: 'PATCH', body: '{"statut":"confirmee"}' }),
    )
    expect(fetchMock.mock.calls.filter(([url]) => String(url).includes('/agenda?'))).toHaveLength(3)
    expect(wrapper.text()).toContain('Statut : Confirmée')
    expect(wrapper.text()).not.toContain('Confirmer')
    expect(wrapper.text()).toContain('Annuler')
  })
})
