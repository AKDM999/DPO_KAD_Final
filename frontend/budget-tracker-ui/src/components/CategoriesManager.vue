<template>
  <div class="card">
    <div class="card-header d-flex justify-content-between align-items-center">
      <h5 class="mb-0">Категории расходов</h5>
      <button class="btn btn-primary btn-sm" data-bs-toggle="modal" data-bs-target="#categoryModal">
        <i class="bi bi-plus-lg me-1"></i> Добавить категорию
      </button>
    </div>
    <div class="card-body">
      <div v-if="loading" class="text-center py-3">
        <div class="spinner-border spinner-border-sm" role="status"></div>
      </div>
      
      <div v-else-if="categories.length === 0" class="text-center text-muted py-3">
        Нет категорий
      </div>
      
      <div v-else class="row">
        <div v-for="category in categories" :key="category.id" class="col-md-6 mb-3">
          <div class="d-flex align-items-center p-3 border rounded position-relative">
            <div 
              class="me-3 flex-shrink-0" 
              :style="{ 
                width: '24px', 
                height: '24px', 
                backgroundColor: category.color,
                borderRadius: '50%',
                border: '2px solid #dee2e6'
              }"
            ></div>
            <div class="flex-grow-1">
              <div class="fw-bold">{{ category.name }}</div>
              <small class="text-muted">
                {{ category.isDefault ? 'Стандартная' : 'Пользовательская' }} · 
                {{ category.transactionCount }} операций
              </small>
            </div>
            
            <!-- Кнопки действий (только для пользовательских категорий) -->
            <div v-if="!category.isDefault" class="ms-2">
              <button 
                class="btn btn-outline-danger btn-sm"
                @click="confirmDelete(category)"
                :disabled="deletingId === category.id"
                title="Удалить категорию"
              >
                <span v-if="deletingId === category.id" class="spinner-border spinner-border-sm"></span>
                <i v-else class="bi bi-trash"></i>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
    
    <!-- Add Category Modal -->
    <div class="modal fade" id="categoryModal" tabindex="-1" ref="categoryModalRef">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">{{ editingCategory ? 'Изменить категорию' : 'Новая категория' }}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" @click="resetForm"></button>
          </div>
          <form @submit.prevent="editingCategory ? updateCategory() : addCategory()">
            <div class="modal-body">
              <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>
              
              <div class="mb-3">
                <label class="form-label">Название</label>
                <input 
                  v-model="newCategory.name" 
                  type="text" 
                  class="form-control" 
                  required
                  placeholder="Например: Подписки"
                >
              </div>
              <div class="mb-3">
                <label class="form-label">Цвет</label>
                <div class="d-flex align-items-center gap-2">
                  <input 
                    v-model="newCategory.color" 
                    type="color" 
                    class="form-control form-control-color" 
                    style="width: 50px;"
                  >
                  <span class="text-muted small">{{ newCategory.color }}</span>
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal" @click="resetForm">Отмена</button>
              <button type="submit" class="btn btn-primary" :disabled="saving">
                <span v-if="saving" class="spinner-border spinner-border-sm me-2"></span>
                {{ saving ? 'Сохранение...' : (editingCategory ? 'Сохранить' : 'Добавить') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Delete Confirmation Modal -->
    <div class="modal fade" id="deleteCategoryModal" tabindex="-1" ref="deleteCategoryModalRef">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">Удалить категорию</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
          </div>
          <div class="modal-body">
            <p>Вы уверены, что хотите удалить категорию <strong>{{ categoryToDelete?.name }}</strong>?</p>
            
            <div v-if="categoryToDelete?.transactionCount > 0" class="alert alert-info">
              <i class="bi bi-info-circle me-1"></i>
              {{ categoryToDelete.transactionCount }} транзакций будут автоматически перенесены в категорию <strong>"Другое"</strong>
            </div>
            <div v-else class="alert alert-light">
              С этой категорией нет связанных транзакций
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Отмена</button>
            <button type="button" class="btn btn-danger" @click="deleteCategory" :disabled="deletingId">
              <span v-if="deletingId" class="spinner-border spinner-border-sm me-1"></span>
              Удалить
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { categoriesApi } from '@/api'
import { Modal } from 'bootstrap'

const props = defineProps({
  budgetId: { type: Number, required: true }
})

const categories = ref([])
const loading = ref(true)
const saving = ref(false)
const error = ref('')
const deletingId = ref(null)
const categoryToDelete = ref(null)
const editingCategory = ref(null)

const categoryModalRef = ref(null)
const deleteCategoryModalRef = ref(null)
let modalInstance = null
let deleteModalInstance = null

const newCategory = reactive({
  name: '',
  color: '#6c757d'
})

onMounted(async () => {
  await loadCategories()
  
  // Инициализация модальных окон
  if (categoryModalRef.value) {
    modalInstance = new Modal(categoryModalRef.value)
  }
  if (deleteCategoryModalRef.value) {
    deleteModalInstance = new Modal(deleteCategoryModalRef.value)
  }
})

async function loadCategories() {
  try {
    loading.value = true
    const response = await categoriesApi.getAll(props.budgetId)
    categories.value = response.data
  } catch (err) {
    console.error('Failed to load categories:', err)
  } finally {
    loading.value = false
  }
}

function resetForm() {
  newCategory.name = ''
  newCategory.color = '#6c757d'
  editingCategory.value = null
  error.value = ''
}

async function addCategory() {
  if (!newCategory.name.trim()) {
    error.value = 'Введите название категории'
    return
  }
  
  try {
    saving.value = true
    error.value = ''
    
    await categoriesApi.create(props.budgetId, {
      name: newCategory.name.trim(),
      color: newCategory.color
    })
    
    resetForm()
    
    if (modalInstance) {
      modalInstance.hide()
    }
    
    await loadCategories()
  } catch (err) {
    console.error('Failed to add category:', err)
    error.value = err.response?.data?.message || 'Ошибка при добавлении категории'
  } finally {
    saving.value = false
  }
}

async function updateCategory() {
  if (!newCategory.name.trim() || !editingCategory.value) {
    error.value = 'Введите название категории'
    return
  }
  
  try {
    saving.value = true
    error.value = ''
    
    await categoriesApi.update(props.budgetId, editingCategory.value.id, {
      name: newCategory.name.trim(),
      color: newCategory.color
    })
    
    resetForm()
    
    if (modalInstance) {
      modalInstance.hide()
    }
    
    await loadCategories()
  } catch (err) {
    console.error('Failed to update category:', err)
    error.value = err.response?.data?.message || 'Ошибка при обновлении категории'
  } finally {
    saving.value = false
  }
}

function confirmDelete(category) {
  categoryToDelete.value = category
  if (deleteModalInstance) {
    deleteModalInstance.show()
  } else if (confirm(`Удалить категорию "${category.name}"?`)) {
    deleteCategory()
  }
}

async function deleteCategory() {
  if (!categoryToDelete.value) return
  
  try {
    deletingId.value = categoryToDelete.value.id
    
    await categoriesApi.delete(props.budgetId, categoryToDelete.value.id)
    
    if (deleteModalInstance) {
      deleteModalInstance.hide()
    }
    
    categoryToDelete.value = null
    await loadCategories()
  } catch (err) {
    console.error('Failed to delete category:', err)
    alert(err.response?.data?.message || 'Ошибка при удалении категории')
  } finally {
    deletingId.value = null
  }
}
</script>