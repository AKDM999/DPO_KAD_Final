<template>
  <div class="modal fade" id="editTransactionModal" tabindex="-1" ref="modalRef">
    <div class="modal-dialog">
      <div class="modal-content">
        <div class="modal-header">
          <h5 class="modal-title">Редактировать транзакцию</h5>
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
                v-model.number="form.amount" 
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
            <button type="submit" class="btn btn-primary" :disabled="saving">
              <span v-if="saving" class="spinner-border spinner-border-sm me-2"></span>
              Сохранить
            </button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, watch, onMounted } from 'vue'
import { categoriesApi } from '@/api'
import { Modal } from 'bootstrap'

const props = defineProps({
  transaction: { type: Object, default: null },
  budgetId: { type: Number, required: true }
})

const emit = defineEmits(['updated'])

const modalRef = ref(null)
let modalInstance = null

const categories = ref([])
const saving = ref(false)

const form = ref({
  type: 0,
  amount: 0,
  description: '',
  categoryId: null,
  date: new Date().toISOString().split('T')[0]
})

// Заполняем форму при открытии
watch(() => props.transaction, (newVal) => {
  if (newVal) {
    form.value = {
      type: newVal.type,
      amount: newVal.amount,
      description: newVal.description || '',
      categoryId: newVal.categoryId,
      date: newVal.date ? new Date(newVal.date).toISOString().split('T')[0] : ''
    }
  }
}, { immediate: true })

onMounted(async () => {
  if (modalRef.value) {
    modalInstance = new Modal(modalRef.value)
  }
  await loadCategories()
})

async function loadCategories() {
  try {
    const response = await categoriesApi.getAll(props.budgetId)
    categories.value = response.data
  } catch (error) {
    console.error('Failed to load categories:', error)
  }
}

function show() {
  if (modalInstance) {
    modalInstance.show()
  }
}

function hide() {
  if (modalInstance) {
    modalInstance.hide()
  }
}

async function handleSubmit() {
  if (!props.transaction) return
  
  try {
    saving.value = true
    
    const payload = {
      amount: form.value.amount,
      description: form.value.description,
      type: form.value.type,
      categoryId: form.value.categoryId,
      date: new Date(form.value.date).toISOString()
    }
    
    await transactionsApi.update(props.budgetId, props.transaction.id, payload)
    
    hide()
    emit('updated')
  } catch (error) {
    console.error('Failed to update transaction:', error)
    alert(error.response?.data?.message || 'Ошибка при обновлении транзакции')
  } finally {
    saving.value = false
  }
}

defineExpose({ show, hide })
</script>

<script>
import { transactionsApi } from '@/api'
</script>