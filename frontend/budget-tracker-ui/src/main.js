import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'

// Bootstrap CSS и JS
import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap'
import 'bootstrap-icons/font/bootstrap-icons.css'

// Кастомные стили
import './assets/styles/main.css'

const app = createApp(App)

// Добавляем глобальный обработчик ошибок
app.config.errorHandler = (err, instance, info) => {
  console.error('Vue Error:', err)
  console.error('Info:', info)
}

app.use(createPinia())
app.use(router)

app.mount('#app')