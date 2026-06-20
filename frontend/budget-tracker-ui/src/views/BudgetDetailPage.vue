<template>
  <div v-if="budget">
    <!-- Header -->
    <div class="d-flex justify-content-between align-items-center mb-4">
      <div>
        <router-link to="/dashboard" class="text-decoration-none">
          <i class="bi bi-arrow-left me-1"></i> Назад
        </router-link>
        <h2 class="mt-2">{{ budget.name }}</h2>
        <span class="badge" :class="budget.isFamilyBudget ? 'bg-info' : 'bg-secondary'">
          {{ budget.isFamilyBudget ? 'Семейный' : 'Личный' }}
        </span>
      </div>
      <div class="d-flex gap-2">
        <button class="btn btn-primary" data-bs-toggle="modal" data-bs-target="#transactionModal">
          <i class="bi bi-plus-lg me-1"></i> Добавить транзакцию
        </button>
        <button 
          v-if="isOwner"
          class="btn btn-outline-danger"
          @click="confirmDelete"
        >
          <i class="bi bi-trash me-1"></i> Удалить
        </button>
      </div>
    </div>

    <!-- Stats Cards -->
    <div class="row mb-4">
      <div class="col-md-4 mb-3">
        <div class="card stat-card income">
          <div class="card-body">
            <small class="text-muted">Доходы</small>
            <h4 class="text-success mb-0">{{ formatCurrency(budget.totalIncome) }}</h4>
          </div>
        </div>
      </div>
      <div class="col-md-4 mb-3">
        <div class="card stat-card expense">
          <div class="card-body">
            <small class="text-muted">Расходы</small>
            <h4 class="text-danger mb-0">{{ formatCurrency(budget.totalExpenses) }}</h4>
          </div>
        </div>
      </div>
      <div class="col-md-4 mb-3">
        <div class="card stat-card balance">
          <div class="card-body">
            <small class="text-muted">Баланс</small>
            <h4 class="text-primary mb-0">
              {{ formatCurrency(budget.totalIncome - budget.totalExpenses) }}
            </h4>
          </div>
        </div>
      </div>
    </div>

    <!-- Tabs -->
    <ul class="nav nav-tabs mb-4">
      <li class="nav-item">
        <button class="nav-link" :class="{ active: activeTab === 'transactions' }" @click="activeTab = 'transactions'">
          <i class="bi bi-list-ul me-1"></i> Транзакции
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" :class="{ active: activeTab === 'analytics' }" @click="activeTab = 'analytics'">
          <i class="bi bi-graph-up me-1"></i> Аналитика
        </button>
      </li>
      <li v-if="budget.isFamilyBudget" class="nav-item">
        <button class="nav-link" :class="{ active: activeTab === 'family' }" @click="activeTab = 'family'">
          <i class="bi bi-people me-1"></i> Семейный анализ
        </button>
      </li>
      <li v-if="budget.isFamilyBudget" class="nav-item">
        <button class="nav-link" :class="{ active: activeTab === 'members' }" @click="activeTab = 'members'">
          <i class="bi bi-people-fill me-1"></i> Участники
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" :class="{ active: activeTab === 'categories' }" @click="activeTab = 'categories'">
          <i class="bi bi-tags me-1"></i> Категории
        </button>
      </li>
    </ul>

    <!-- Transactions Tab -->
    <div v-if="activeTab === 'transactions'">
      <div class="card">
        <div class="card-body">
          <div class="table-responsive">
            <table class="table table-hover">
              <thead>
                <tr>
                  <th>Дата</th>
                  <th>Описание</th>
                  <th>Категория</th>
                  <th>Тип</th>
                  <th>Сумма</th>
                  <th v-if="budget.isFamilyBudget">Источник</th>
                  <th>Действия</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="transaction in transactions" :key="transaction.id"
                    :class="{ 'table-light': transaction.sourceBudgetName && transaction.sourceBudgetName !== 'Основной бюджет' }">
                  <td>{{ formatDate(transaction.date) }}</td>
                  <td>{{ transaction.description }}</td>
                  <td>
                    <span v-if="transaction.categoryName" class="badge bg-secondary">
                      {{ transaction.categoryName }}
                    </span>
                  </td>
                  <td>
                    <span :class="transaction.type === 0 ? 'text-danger' : 'text-success'">
                      {{ transaction.type === 0 ? 'Расход' : 'Доход' }}
                    </span>
                  </td>
                  <td :class="transaction.type === 0 ? 'text-danger' : 'text-success'">
                    {{ formatCurrency(transaction.amount) }}
                  </td>
                  <td v-if="budget.isFamilyBudget">
                    <span class="badge bg-info" v-if="transaction.sourceBudgetName">
                      {{ transaction.sourceBudgetName }}
                    </span>
                  </td>
                  <td>
                    <div class="d-flex gap-1">
                      <!-- Кнопка редактирования -->
                      <button 
                        v-if="!transaction.sourceBudgetName || transaction.sourceBudgetName === 'Основной бюджет'"
                        class="btn btn-sm btn-outline-primary"
                        @click="editTransaction(transaction)"
                        title="Редактировать"
                      >
                        <i class="bi bi-pencil"></i>
                      </button>
                      
                      <!-- Кнопка удаления -->
                      <button 
                        v-if="!transaction.sourceBudgetName || transaction.sourceBudgetName === 'Основной бюджет'"
                        class="btn btn-sm btn-outline-danger"
                        @click="deleteTransaction(transaction.id)"
                        title="Удалить"
                      >
                        <i class="bi bi-trash"></i>
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>

              <!-- Добавьте модальное окно редактирования -->
              <EditTransactionModal 
                ref="editModalRef"
                :transaction="selectedTransaction"
                :budget-id="budgetId"
                @updated="loadData"
              />
            </table>
          </div>
        </div>
      </div>
    </div>

    <!-- Analytics Tab -->
    <div v-if="activeTab === 'analytics'">
      <BudgetAnalytics :budget-id="budget.id" />
    </div>

    <!-- Family Analytics Tab -->
    <div v-if="activeTab === 'family' && budget.isFamilyBudget">
      <FamilyAnalytics :budget-id="budget.id" />
    </div>

    <!-- Members Tab -->
    <div v-if="activeTab === 'members' && budget.isFamilyBudget">
      <FamilyBudgetManager :budget="budget" @updated="loadData" />
    </div>

    <!-- Categories Tab -->
    <div v-if="activeTab === 'categories'">
      <CategoriesManager :budget-id="budget.id" />
    </div>

    <!-- Transaction Modal -->
    <TransactionModal :budget-id="budget.id" @transaction-added="loadData" />

    <!-- Delete Budget Modal -->
    <div class="modal fade" id="deleteBudgetModal" tabindex="-1">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header">
            <h5 class="modal-title">Удалить бюджет</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
          </div>
          <div class="modal-body">
            <p>Вы уверены, что хотите удалить бюджет <strong>{{ budget.name }}</strong>?</p>
            <div class="alert alert-danger">
              <i class="bi bi-exclamation-triangle me-2"></i>
              Все транзакции, категории и связи будут безвозвратно удалены!
            </div>
          </div>
          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Отмена</button>
            <button type="button" class="btn btn-danger" @click="deleteBudget" :disabled="deleting">
              <span v-if="deleting" class="spinner-border spinner-border-sm me-1"></span>
              Удалить
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>

  <!-- Loading state -->
  <div v-else class="text-center py-5">
    <div class="spinner-border" role="status">
      <span class="visually-hidden">Загрузка...</span>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { budgetsApi, transactionsApi } from '@/api'
import { Modal } from 'bootstrap'
import BudgetAnalytics from '@/components/BudgetAnalytics.vue'
import FamilyAnalytics from '@/components/FamilyAnalytics.vue'
import CategoriesManager from '@/components/CategoriesManager.vue'
import TransactionModal from '@/components/TransactionModal.vue'
import EditTransactionModal from '@/components/EditTransactionModal.vue'
import FamilyBudgetManager from '@/components/FamilyBudgetManager.vue'

const route = useRoute()
const router = useRouter()
const budgetId = parseInt(route.params.id)

const budget = ref(null)
const transactions = ref([])
const activeTab = ref('transactions')
const deleting = ref(false)
const editModalRef = ref(null)
const selectedTransaction = ref(null)

let deleteModal = null

const isOwner = computed(() => {
  if (!budget.value) return false
  const user = JSON.parse(localStorage.getItem('user') || '{}')
  return budget.value.ownerId === user.id
})

onMounted(async () => {
  await loadData()
  
  // Инициализация модального окна после загрузки DOM
  setTimeout(() => {
    const modalElement = document.getElementById('deleteBudgetModal')
    if (modalElement) {
      deleteModal = new Modal(modalElement)
    }
  }, 100)
})

async function loadData() {
  try {
    const [budgetRes, transactionRes] = await Promise.all([
      budgetsApi.getById(budgetId),
      transactionsApi.getAll(budgetId)
    ])
    budget.value = budgetRes.data
    transactions.value = transactionRes.data
  } catch (error) {
    console.error('Failed to load data:', error)
  }
}

function confirmDelete() {
  if (deleteModal) {
    deleteModal.show()
  }
}

async function deleteBudget() {
  try {
    deleting.value = true
    await budgetsApi.delete(budgetId)
    
    if (deleteModal) {
      deleteModal.hide()
    }
    
    router.push('/dashboard')
  } catch (error) {
    console.error('Failed to delete budget:', error)
    alert(error.response?.data?.error || 'Ошибка при удалении')
  } finally {
    deleting.value = false
  }
}

function editTransaction(transaction) {
  selectedTransaction.value = { ...transaction }
  // Небольшая задержка для обновления данных в модальном окне
  setTimeout(() => {
    if (editModalRef.value) {
      editModalRef.value.show()
    }
  }, 100)
}

async function deleteTransaction(id) {
  if (!confirm('Удалить транзакцию?')) return
  try {
    await transactionsApi.delete(budgetId, id)
    await loadData()
  } catch (error) {
    console.error('Failed to delete transaction:', error)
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