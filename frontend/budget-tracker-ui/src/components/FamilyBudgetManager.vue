<template>
  <div>
    <div class="d-flex justify-content-between align-items-center mb-3">
      <h5>Участники семейного бюджета</h5>
      <button class="btn btn-primary" @click="showAddForm = !showAddForm">
        <i class="bi" :class="showAddForm ? 'bi-x-lg' : 'bi-person-plus'"></i>
        {{ showAddForm ? 'Отмена' : 'Добавить участника' }}
      </button>
    </div>

    <!-- Форма добавления участника -->
    <div v-if="showAddForm" class="card mb-4">
      <div class="card-body">
        <h6>Добавить нового участника</h6>
        
        <!-- Шаг 1: Ввод email -->
        <div class="mb-3">
          <label class="form-label">Email участника</label>
          <div class="input-group">
            <input 
              v-model="email" 
              type="email" 
              class="form-control" 
              placeholder="email@example.com"
              @blur="loadUserBudgets"
            >
            <button 
              class="btn btn-outline-secondary" 
              @click="loadUserBudgets"
              :disabled="!email || loadingBudgets"
            >
              <span v-if="loadingBudgets" class="spinner-border spinner-border-sm"></span>
              <i v-else class="bi bi-search"></i>
            </button>
          </div>
        </div>

        <!-- Шаг 2: Выбор бюджетов для прикрепления -->
        <div v-if="userBudgets.length > 0" class="mb-3">
          <label class="form-label">
            Выберите личные бюджеты для прикрепления
            <small class="text-muted">(можно выбрать несколько)</small>
          </label>
          
          <div class="list-group">
            <label 
              v-for="budget in userBudgets" 
              :key="budget.id" 
              class="list-group-item d-flex justify-content-between align-items-center"
              :class="{ active: selectedBudgets.includes(budget.id) }"
            >
              <div>
                <input 
                  type="checkbox" 
                  :value="budget.id" 
                  v-model="selectedBudgets"
                  class="form-check-input me-2"
                >
                <strong>{{ budget.name }}</strong>
                <br>
                <small class="text-muted">
                  Баланс: {{ formatCurrency(budget.balance) }}
                </small>
              </div>
            </label>
          </div>
        </div>

        <div v-else-if="email && !loadingBudgets" class="alert alert-info py-2">
          <i class="bi bi-info-circle me-1"></i>
          У этого пользователя пока нет личных бюджетов
        </div>

        <div v-if="error" class="alert alert-danger mt-2 py-2">{{ error }}</div>

        <div class="d-flex gap-2">
          <button 
            class="btn btn-success" 
            @click="addMember"
            :disabled="!email || loading"
          >
            <span v-if="loading" class="spinner-border spinner-border-sm me-1"></span>
            Добавить участника
          </button>
          <button class="btn btn-outline-secondary" @click="resetForm">
            Отмена
          </button>
        </div>
      </div>
    </div>

    <!-- Список участников -->
    <div v-if="members.length === 0" class="text-center py-5">
      <i class="bi bi-people display-1 text-muted"></i>
      <p class="mt-3">В семейном бюджете пока нет участников</p>
      <button class="btn btn-primary" @click="showAddForm = true">
        <i class="bi bi-person-plus me-1"></i> Добавить первого участника
      </button>
    </div>

    <div v-else>
      <div v-for="member in members" :key="member.id" class="card mb-3">
        <div class="card-body">
          <div class="d-flex justify-content-between align-items-start mb-3">
            <div>
              <h6 class="mb-1">{{ member.email }}</h6>
              <small class="text-muted">
                Присоединился: {{ formatDate(member.joinedAt) }}
              </small>
            </div>
            <button 
              class="btn btn-outline-primary btn-sm"
              @click="toggleLinkSelector(member)"
            >
              <i class="bi bi-link me-1"></i>
              Прикрепить бюджет ({{ member.linkedBudgets?.length || 0 }})
            </button>
          </div>

          <!-- Список прикрепленных бюджетов -->
          <div v-if="member.linkedBudgets?.length > 0" class="mb-2">
            <div v-for="link in member.linkedBudgets" :key="link.linkId" 
                 class="d-flex justify-content-between align-items-center p-2 bg-success bg-opacity-10 rounded mb-1">
              <div>
                <span class="badge bg-success me-2">🔗</span>
                <strong>{{ link.budgetName }}</strong>
                <small class="text-muted ms-2">
                  Баланс: {{ formatCurrency(link.balance) }}
                </small>
              </div>
              <button 
                class="btn btn-outline-danger btn-sm"
                @click="unlink(member, link)"
                :disabled="loading"
              >
                <i class="bi bi-x-lg"></i>
              </button>
            </div>
          </div>

          <!-- Селектор для прикрепления нового бюджета -->
          <div v-if="selectedMemberId === member.id" class="mt-2 p-3 border rounded bg-light">
            <h6>Прикрепить еще один бюджет</h6>
            
            <!-- Загружаем бюджеты этого участника -->
            <div class="mb-2">
              <button 
                class="btn btn-outline-secondary btn-sm" 
                @click="loadMemberBudgets(member)"
                :disabled="loadingBudgets"
              >
                <span v-if="loadingBudgets" class="spinner-border spinner-border-sm me-1"></span>
                Загрузить личные бюджеты
              </button>
            </div>
            
            <select v-if="memberBudgets.length > 0" v-model="selectedBudgetId" class="form-select form-select-sm mb-2">
              <option :value="null" disabled>Выберите бюджет</option>
              <option v-for="b in memberBudgets" :key="b.id" :value="b.id">
                {{ b.name }} (Баланс: {{ formatCurrency(b.balance) }})
              </option>
            </select>
            
            <div class="d-flex gap-2" v-if="memberBudgets.length > 0">
              <button 
                class="btn btn-success btn-sm" 
                @click="link(member)"
                :disabled="!selectedBudgetId || loading"
              >
                <i class="bi bi-check-lg me-1"></i> Прикрепить
              </button>
              <button 
                class="btn btn-outline-secondary btn-sm" 
                @click="cancelLinkSelector"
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
import { budgetsApi } from '@/api'

const props = defineProps({
  budget: Object
})

const emit = defineEmits(['updated'])

const members = ref([])
const userBudgets = ref([])
const memberBudgets = ref([])
const showAddForm = ref(false)
const email = ref('')
const selectedBudgets = ref([])
const loading = ref(false)
const loadingBudgets = ref(false)
const error = ref('')
const selectedMemberId = ref(null)
const selectedBudgetId = ref(null)

onMounted(() => {
  members.value = props.budget?.members || []
})

async function loadUserBudgets() {
  if (!email.value || !email.value.includes('@')) return
  
  try {
    loadingBudgets.value = true
    error.value = ''
    
    // Ищем пользователя по email и получаем его личные бюджеты
    // Здесь нужен эндпоинт для поиска пользователя
    // Пока просто загружаем все личные бюджеты текущего пользователя
    const response = await budgetsApi.getPersonal()
    userBudgets.value = response.data
    selectedBudgets.value = []
  } catch (err) {
    console.error('Failed to load user budgets:', err)
    error.value = 'Не удалось загрузить бюджеты пользователя'
  } finally {
    loadingBudgets.value = false
  }
}

async function loadMemberBudgets(member) {
  try {
    loadingBudgets.value = true
    const response = await budgetsApi.getUserPersonalBudgets(member.userId)
    memberBudgets.value = response.data.filter(b => {
      const linkedIds = (member.linkedBudgets || []).map(l => l.budgetId)
      return !linkedIds.includes(b.id)
    })
  } catch (err) {
    console.error('Failed to load member budgets:', err)
    memberBudgets.value = []
  } finally {
    loadingBudgets.value = false
  }
}

function toggleLinkSelector(member) {
  if (selectedMemberId.value === member.id) {
    cancelLinkSelector()
  } else {
    selectedMemberId.value = member.id
    selectedBudgetId.value = null
    memberBudgets.value = []
  }
}

function cancelLinkSelector() {
  selectedMemberId.value = null
  selectedBudgetId.value = null
  memberBudgets.value = []
}

function resetForm() {
  email.value = ''
  selectedBudgets.value = []
  userBudgets.value = []
  showAddForm.value = false
  error.value = ''
}

async function addMember() {
  if (!email.value) return
  
  try {
    loading.value = true
    error.value = ''
    
    await budgetsApi.addMember(props.budget.id, email.value, selectedBudgets.value)
    
    resetForm()
    emit('updated')
  } catch (err) {
    error.value = err.response?.data?.error || 'Ошибка при добавлении участника'
  } finally {
    loading.value = false
  }
}

async function link(member) {
  if (!selectedBudgetId.value) return
  
  try {
    loading.value = true
    await budgetsApi.linkPersonalBudget(
      props.budget.id,
      member.id,
      selectedBudgetId.value
    )
    cancelLinkSelector()
    emit('updated')
  } catch (err) {
    alert(err.response?.data?.error || 'Ошибка при прикреплении')
  } finally {
    loading.value = false
  }
}

async function unlink(member, link) {
  if (!confirm(`Открепить бюджет "${link.budgetName}"?`)) return
  
  try {
    loading.value = true
    await budgetsApi.unlinkPersonalBudget(props.budget.id, link.linkId)
    emit('updated')
  } catch (err) {
    alert(err.response?.data?.error || 'Ошибка при откреплении')
  } finally {
    loading.value = false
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
  return new Date(date).toLocaleDateString('ru-RU', {
    year: 'numeric',
    month: 'long',
    day: 'numeric'
  })
}
</script>