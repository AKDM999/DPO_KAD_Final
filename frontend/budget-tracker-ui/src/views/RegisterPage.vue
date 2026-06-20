<template>
  <div class="container mt-5">
    <div class="row justify-content-center">
      <div class="col-md-6 col-lg-4">
        <div class="card">
          <div class="card-body">
            <h3 class="text-center mb-4">Регистрация</h3>
            
            <div v-if="error" class="alert alert-danger">{{ error }}</div>
            
            <form @submit.prevent="handleRegister">
              <div class="mb-3">
                <label class="form-label">Имя</label>
                <input v-model="form.firstName" type="text" class="form-control">
              </div>
              
              <div class="mb-3">
                <label class="form-label">Фамилия</label>
                <input v-model="form.lastName" type="text" class="form-control">
              </div>
              
              <div class="mb-3">
                <label class="form-label">Email</label>
                <input v-model="form.email" type="email" class="form-control" required>
              </div>
              
              <div class="mb-3">
                <label class="form-label">Пароль</label>
                <input 
                  v-model="form.password" 
                  type="password" 
                  class="form-control" 
                  required 
                  minlength="6"
                >
              </div>
              
              <button 
                type="submit" 
                class="btn btn-primary w-100" 
                :disabled="authStore.loading"
              >
                <span v-if="authStore.loading" class="spinner-border spinner-border-sm me-2"></span>
                Зарегистрироваться
              </button>
            </form>
            
            <p class="text-center mt-3">
              Уже есть аккаунт? 
              <router-link to="/login">Войти</router-link>
            </p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useAuthStore } from '@/stores/authStore'

const authStore = useAuthStore()
const error = ref('')

const form = reactive({
  firstName: '',
  lastName: '',
  email: '',
  password: ''
})

async function handleRegister() {
  try {
    error.value = ''
    await authStore.register(form)
  } catch (err) {
    error.value = typeof err === 'string' ? err : 'Ошибка регистрации'
  }
}
</script>