<template>
  <div>
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h2>Мои бюджеты</h2>
      <router-link to="/dashboard/create-budget" class="btn btn-primary">
        <i class="bi bi-plus-lg me-1"></i> Создать бюджет
      </router-link>
    </div>
    
    <div v-if="loading" class="text-center py-5">
      <div class="spinner-border text-primary" role="status">
        <span class="visually-hidden">Загрузка...</span>
      </div>
    </div>
    
    <div v-else-if="budgets.length === 0" class="text-center py-5">
      <i class="bi bi-inbox display-1 text-muted"></i>
      <p class="mt-3">У вас пока нет бюджетов</p>
      <router-link to="/dashboard/create-budget" class="btn btn-primary">
        Создать первый бюджет
      </router-link>
    </div>
    
    <div v-else class="row">
      <div v-for="budget in budgets" :key="budget.id" class="col-md-6 col-lg-4 mb-4">
        <div class="card budget-card h-100">
          <!-- Заголовок карточки -->
          <div class="card-header d-flex justify-content-between align-items-center bg-transparent border-bottom">
            <h5 class="card-title mb-0 me-2 text-truncate">{{ budget.name }}</h5>
            <span class="badge flex-shrink-0" :class="budget.isFamilyBudget ? 'bg-info' : 'bg-secondary'">
              {{ budget.isFamilyBudget ? 'Семейный' : 'Личный' }}
            </span>
          </div>
          
          <!-- Тело карточки -->
          <div class="card-body" @click="goToBudget(budget.id)" style="cursor: pointer;">
            <p class="text-muted small mb-3">{{ budget.description || 'Нет описания' }}</p>
            
            <div class="row mb-3">
              <div class="col-6">
                <small class="text-muted">Доходы</small>
                <div class="fw-bold text-success">{{ formatCurrency(budget.totalIncome) }}</div>
              </div>
              <div class="col-6">
                <small class="text-muted">Расходы</small>
                <div class="fw-bold text-danger">{{ formatCurrency(budget.totalExpenses) }}</div>
              </div>
            </div>
            
            <div class="d-flex justify-content-between align-items-center">
              <small class="text-muted">
                <i class="bi bi-people me-1"></i>{{ budget.membersCount }}
              </small>
              <small class="text-muted">
                {{ formatDate(budget.createdAt) }}
              </small>
            </div>
          </div>
          
          <!-- Футер карточки с кнопкой удаления -->
          <div class="card-footer bg-transparent border-top">
            <div class="d-flex justify-content-between align-items-center">
              <small class="text-muted">
                Баланс: 
                <span :class="(budget.totalIncome - budget.totalExpenses) >= 0 ? 'text-success' : 'text-danger'">
                  {{ formatCurrency(budget.totalIncome - budget.totalExpenses) }}
                </span>
              </small>
              <button 
                class="btn btn-outline-danger btn-sm"
                @click.stop="confirmDelete(budget)"
                :disabled="deletingId === budget.id"
                title="Удалить бюджет"
              >
                <span v-if="deletingId === budget.id" class="spinner-border spinner-border-sm"></span>
                <i v-else class="bi bi-trash"></i>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
    
    <!-- Модальное окно подтверждения удаления -->
    <div class="modal fade" id="deleteModal" tabindex="-1">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">Подтверждение удаления</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
          </div>
          <div class="modal-body">
            <p>Вы действительно хотите удалить бюджет <strong>{{ budgetToDelete?.name }}</strong>?</p>
            <div class="alert alert-danger">
              <i class="bi bi-exclamation-triangle me-1"></i>
              Это действие нельзя отменить. Все транзакции и категории будут удалены.
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Отмена</button>
            <button type="button" class="btn btn-danger" @click="deleteBudget">
              <i class="bi bi-trash me-1"></i> Удалить
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { budgetsApi } from '@/api'
import { Modal } from 'bootstrap'

const router = useRouter()
const budgets = ref([])
const loading = ref(true)
const deletingId = ref(null)
const budgetToDelete = ref(null)

let deleteModal = null

onMounted(async () => {
  await loadBudgets()
  
  // Инициализация модального окна
  setTimeout(() => {
    const modalElement = document.getElementById('deleteModal')
    if (modalElement) {
      deleteModal = new Modal(modalElement)
      console.log('Delete modal initialized')
    } else {
      console.error('Delete modal element not found')
    }
  }, 500)
})

async function loadBudgets() {
  try {
    loading.value = true
    const response = await budgetsApi.getAll()
    budgets.value = response.data
    console.log('Budgets loaded:', budgets.value)
  } catch (error) {
    console.error('Failed to load budgets:', error)
  } finally {
    loading.value = false
  }
}

function goToBudget(id) {
  router.push(`/dashboard/budgets/${id}`)
}

function confirmDelete(budget) {
  console.log('Confirm delete for budget:', budget)
  budgetToDelete.value = budget
  if (deleteModal) {
    deleteModal.show()
  } else {
    // Fallback: используем confirm
    if (confirm(`Удалить бюджет "${budget.name}"?`)) {
      deleteBudget()
    }
  }
}

async function deleteBudget() {
  if (!budgetToDelete.value) return
  
  try {
    deletingId.value = budgetToDelete.value.id
    console.log('Deleting budget:', budgetToDelete.value.id)
    
    await budgetsApi.delete(budgetToDelete.value.id)
    
    // Закрываем модальное окно
    if (deleteModal) {
      deleteModal.hide()
    }
    
    // Обновляем список бюджетов
    await loadBudgets()
    
    budgetToDelete.value = null
  } catch (error) {
    console.error('Failed to delete budget:', error)
    alert(error.response?.data?.error || 'Ошибка при удалении бюджета')
  } finally {
    deletingId.value = null
  }
}

function formatCurrency(amount) {
  return new Intl.NumberFormat('ru-RU', {
    style: 'currency',
    currency: 'RUB',
    minimumFractionDigits: 0
  }).format(amount)
}

function formatDate(date) {
  return new Date(date).toLocaleDateString('ru-RU')
}
</script>

<style scoped>
.budget-card {
  transition: transform 0.2s, box-shadow 0.2s;
}

.budget-card:hover {
  transform: translateY(-3px);
  box-shadow: 0 4px 15px rgba(0, 0, 0, 0.1);
}

.card-header {
  min-height: 56px;
}

.card-footer {
  background-color: transparent;
}

.stat-card {
  border-left: 4px solid;
}

.stat-card.income {
  border-left-color: #28a745;
}

.stat-card.expense {
  border-left-color: #dc3545;
}

.stat-card.balance {
  border-left-color: #007bff;
}
</style>