import type { RouteRecordRaw } from 'vue-router'

export const routesAgenda: RouteRecordRaw[] = [
  {
    path: '/agenda',
    name: 'agenda',
    component: () => import('./components/AgendaSemaine.vue'),
  },
]
