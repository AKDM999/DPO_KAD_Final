<script setup>
import { reactive, ref, onMounted } from 'vue'
import { categoriesApi, transactionsApi } from '@/api'
import { Modal } from 'bootstrap'

const props = defineProps({
  budgetId: { type: Number, required: true }
})

const emit = defineEmits(['transaction-added'])

const categories = ref([])
const loading = ref(false)

const loadCategories = async () => {
  try {
    const response = await categoriesApi.getAll(props.budgetId)
    categories.value = response.data
  } catch (error) {
    console.error('Failed to load categories:', error)
  }
}

const form = reactive({
  type: 0,
  amount: '',
  description: '',
  categoryId: null,
  date: new Date().toISOString().split('T')[0]
})

onMounted(async () => {
  try {
    const response = await categoriesApi.getAll(props.budgetId)
    categories.value = response.data
  } catch (error) {
    console.error('Failed to load categories:', error)
  }
})

async function handleSubmit() {
  try {
    loading.value = true
    
    const payload = {
      amount: parseFloat(form.amount),
      description: form.description,
      type: form.type,
      categoryId: form.categoryId || null,
      date: new Date(form.date).toISOString()
    }
    
    console.log('Creating transaction:', payload) // Логирование
    
    await transactionsApi.create(props.budgetId, payload)
    
    // Закрываем модальное окно
    const modalElement = document.getElementById('transactionModal')
    if (modalElement) {
      const modal = Modal.getInstance(modalElement)
      if (modal) {
        modal.hide()
      }
    }
    
    // Сбрасываем форму
    form.type = 0
    form.amount = ''
    form.description = ''
    form.categoryId = null
    form.date = new Date().toISOString().split('T')[0]
    
    emit('transaction-added')
  } catch (error) {
    console.error('Failed to create transaction:', error)
    alert('Ошибка при добавлении транзакции: ' + (error.response?.data || error.message))
  } finally {
    loading.value = false
  }
}

// Вызывайте loadCategories при открытии модального окна
onMounted(() => {
  loadCategories()
  
  // Обновляем категории при открытии модального окна
  const modalElement = document.getElementById('transactionModal')
  if (modalElement) {
    modalElement.addEventListener('show.bs.modal', loadCategories)
  }
})
</script>

<template>
  <div class="modal fade" id="transactionModal" tabindex="-1">
    <div class="modal-dialog">
      <div class="modal-content">
        <div class="modal-header">
          <h5 class="modal-title">Добавить транзакцию</h5>
          <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
        </div>
        <form @submit.prevent="handleSubmit">
          <div class="modal-body">
            <div class="mb-3">
              <label class="form-label">Тип</label>
              <select v-model.number="form.type" class="form-select" required>
                <option :value="0">Расход</option>
                <option :value="1">Доход</option>
              </select>
            </div>
            
            <div class="mb-3">
              <label class="form-label">Сумма</label>
              <input 
                v-model="form.amount" 
                type="number" 
                step="0.01" 
                min="0.01" 
                class="form-control" 
                required
              >
            </div>
            
            <div class="mb-3">
              <label class="form-label">Описание</label>
              <input 
                v-model="form.description" 
                type="text" 
                class="form-control"
                placeholder="Например: Продукты в магазине"
              >
            </div>
            
            <div class="mb-3" v-if="form.type === 0">
              <label class="form-label">Категория</label>
              <select v-model="form.categoryId" class="form-select">
                <option :value="null">Без категории</option>
                <option 
                  v-for="cat in categories" 
                  :key="cat.id" 
                  :value="cat.id"
                >
                  {{ cat.name }}
                </option>
              </select>
            </div>
            
            <div class="mb-3">
              <label class="form-label">Дата</label>
              <input 
                v-model="form.date" 
                type="date" 
                class="form-control" 
                required
              >
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Отмена</button>
            <button type="submit" class="btn btn-primary" :disabled="loading">
              <span v-if="loading" class="spinner-border spinner-border-sm me-2"></span>
              Добавить
            </button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>