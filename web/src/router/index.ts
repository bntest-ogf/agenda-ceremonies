import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { routesAgenda } from '../features/agenda/routes'

export const routes: RouteRecordRaw[] = [
  { path: '/', redirect: '/agenda' },
  ...routesAgenda,
]

export function creerRouteur(history = createWebHistory()) {
  return createRouter({ history, routes })
}
