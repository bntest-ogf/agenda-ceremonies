import { createApp } from 'vue'
import './style.css'
import App from './App.vue'
import { creerRouteur } from './router'

createApp(App).use(creerRouteur()).mount('#app')
