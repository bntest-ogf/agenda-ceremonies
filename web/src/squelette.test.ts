import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { defineComponent, h } from 'vue'

describe('squelette front', () => {
  it('doit monter un composant quand Vue Test Utils est configuré', () => {
    const Bonjour = defineComponent({ render: () => h('p', 'Agenda') })

    const wrapper = mount(Bonjour)

    expect(wrapper.text()).toBe('Agenda')
  })
})
