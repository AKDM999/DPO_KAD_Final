<template>
  <div class="row justify-content-center">
    <div class="col-md-8 col-lg-6">
      <div class="card mb-4">
        <div class="card-header">
          <h5 class="mb-0">Профиль</h5>
        </div>
        <div class="card-body">
          <div v-if="loading" class="text-center py-3">
            <div class="spinner-border" role="status"></div>
          </div>
          
          <div v-else-if="profile">
            <div class="mb-3">
              <label class="text-muted small">Email</label>
              <div class="fw-bold">{{ profile.email }}</div>
            </div>
            
            <div class="row mb-3">
              <div class="col-6">
                <label class="text-muted small">Имя</label>
                <div class="fw-bold">{{ profile.firstName || 'Не указано' }}</div>
              </div>
              <div class="col-6">
                <label class="text-muted small">Фамилия</label>
                <div class="fw-bold">{{ profile.lastName || 'Не указано' }}</div>
              </div>
            </div>
            
            <div class="mb-3">
              <label class="text-muted small">Дата регистрации</label>
              <div class="fw-bold">{{ formatDate(profile.createdAt) }}</div>
            </div>
            
            <div class="mb-3">
              <label class="text-muted small">Количество бюджетов</label>
              <div class="fw-bold">{{ profile.budgetsCount }}</div>
            </div>
          </div>
        </div>
      </div>
      
      <!-- Опасная зона -->
      <div class="card border-danger">
        <div class="card-header bg-danger bg-opacity-10 text-danger">
          <h5 class="mb-0">
            <i class="bi bi-exclamation-triangle me-2"></i>
            Опасная зона
          </h5>
        </div>
        <div class="card-body">
          <p class="text-muted">
            После удаления аккаунта все ваши данные будут безвозвратно удалены, включая:
          </p>
          <ul class="text-muted">
            <li>Все личные бюджеты</li>
            <li>Все транзакции</li>
            <li>Все категории</li>
            <li>Участие в семейных бюджетах</li>
          </ul>
          
          <button class="btn btn-outline-danger" @click="showDeleteConfirm = true">
            <i class="bi bi-trash me-1"></i> Удалить аккаунт
          </button>
          
          <!-- Форма подтверждения удаления -->
          <div v-if="showDeleteConfirm" class="mt-3 p-3 border border-danger rounded">
            <h6>Подтвердите удаление</h6>
            <p class="text-danger small">Введите ваш пароль для подтверждения:</p>
            
            <div v-if="deleteError" class="alert alert-danger py-2">{{ deleteError }}</div>
            
            <div class="mb-2">
              <input 
                v-model="password" 
                type="password" 
                class="form-control" 
                placeholder="Ваш пароль"
                @keyup.enter="deleteAccount"
              >
            </div>
            
            <div class="d-flex gap-2">
              <button 
                class="btn btn-danger" 
                @click="deleteAccount"
                :disabled="!password || deleting"
              >
                <span v-if="deleting" class="spinner-border spinner-border-sm me-1"></span>
                Подтвердить удаление
              </button>
              <button 
                class="btn btn-outline-secondary" 
                @click="showDeleteConfirm = false; password = ''; deleteError = ''"
              >
                Отмена
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { authApi } from '@/api'
import { useAuthStore } from '@/stores/authStore'

const router = useRouter()
const authStore = useAuthStore()

const profile = ref(null)
const loading = ref(true)
const showDeleteConfirm = ref(false)
const password = ref('')
const deleting = ref(false)
const deleteError = ref('')

onMounted(async () => {
  await loadProfile()
})

async function loadProfile() {
  try {
    loading.value = true
    const response = await authApi.getProfile()
    profile.value = response.data
  } catch (error) {
    console.error('Failed to load profile:', error)
  } finally {
    loading.value = false
  }
}

async function deleteAccount() {
  if (!password.value) {
    deleteError.value = 'Введите пароль'
    return
  }
  
  try {
    deleting.value = true
    deleteError.value = ''
    
    await authApi.deleteAccount(password.value)
    
    // Выходим из системы
    authStore.logout()
    
    router.push('/login')
  } catch (error) {
    console.error('Failed to delete account:', error)
    deleteError.value = error.response?.data?.message || 'Ошибка при удалении аккаунта'
  } finally {
    deleting.value = false
  }
}

function formatDate(date) {
  return new Date(date).toLocaleDateString('ru-RU', {
    year: 'numeric',
    month: 'long',
    day: 'numeric'
  })
}
</script>