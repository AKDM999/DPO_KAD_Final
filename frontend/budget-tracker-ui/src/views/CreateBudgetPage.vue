<template>
  <div class="row justify-content-center">
    <div class="col-md-6">
      <div class="card">
        <div class="card-body">
          <h3 class="mb-4">Создать бюджет</h3>
          
          <form @submit.prevent="handleCreate">
            <div class="mb-3">
              <label class="form-label">Название</label>
              <input 
                v-model="form.name" 
                type="text" 
                class="form-control" 
                required
                placeholder="Например: Семейный бюджет 2026"
              >
            </div>
            
            <div class="mb-3">
              <label class="form-label">Описание</label>
              <textarea 
                v-model="form.description" 
                class="form-control" 
                rows="3"
                placeholder="Дополнительная информация"
              ></textarea>
            </div>
            
            <div class="mb-4">
              <div class="form-check">
                <input 
                  v-model="form.isFamilyBudget" 
                  class="form-check-input" 
                  type="checkbox" 
                  id="familyBudget"
                >
                <label class="form-check-label" for="familyBudget">
                  Семейный бюджет
                </label>
              </div>
              <small class="text-muted">
                В семейный бюджет можно приглашать других пользователей
              </small>
            </div>
            
            <div class="d-flex gap-2">
              <button type="submit" class="btn btn-primary" :disabled="loading">
                <span v-if="loading" class="spinner-border spinner-border-sm me-2"></span>
                Создать
              </button>
              <router-link to="/dashboard" class="btn btn-outline-secondary">Отмена</router-link>
            </div>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { budgetsApi } from '@/api'

const router = useRouter()
const loading = ref(false)

const form = reactive({
  name: '',
  description: '',
  isFamilyBudget: false
})

async function handleCreate() {
  try {
    loading.value = true
    await budgetsApi.create(form)
    router.push('/dashboard')
  } catch (error) {
    console.error('Failed to create budget:', error)
    alert('Ошибка при создании бюджета')
  } finally {
    loading.value = false
  }
}
</script>