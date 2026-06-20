<template>
  <div class="card">
    <div class="card-header">
      <h5 class="mb-0">Вклад участников через личные бюджеты</h5>
    </div>
    <div class="card-body">
      <div v-if="!summary" class="text-center py-3">
        <div class="spinner-border" role="status"></div>
      </div>
      
      <div v-else>
        <div class="alert alert-info">
          <i class="bi bi-info-circle me-2"></i>
          Все доходы и расходы из прикрепленных личных бюджетов автоматически учитываются в семейном бюджете.
        </div>
        
        <div v-if="summary.linkedBudgets && summary.linkedBudgets.length > 0">
          <h6>Прикрепленные бюджеты:</h6>
          <div v-for="budget in summary.linkedBudgets" :key="budget.budgetName" class="card mb-2">
            <div class="card-body py-2">
              <div class="d-flex justify-content-between align-items-center">
                <div>
                  <strong>{{ budget.budgetName }}</strong>
                  <br>
                  <small class="text-muted">{{ budget.memberEmail }}</small>
                </div>
                <div class="text-end">
                  <div class="text-success">+{{ formatCurrency(budget.totalIncome) }}</div>
                  <div class="text-danger">-{{ formatCurrency(budget.totalExpenses) }}</div>
                </div>
              </div>
            </div>
          </div>
        </div>
        
        <div v-else class="text-center text-muted py-3">
          Нет прикрепленных личных бюджетов
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { analyticsApi } from '@/api'

const props = defineProps({
  budgetId: { type: Number, required: true }
})

const summary = ref(null)

onMounted(async () => {
  try {
    const response = await analyticsApi.getFamily(props.budgetId)
    summary.value = response.data
  } catch (error) {
    console.error('Failed to load family summary:', error)
  }
})

function formatCurrency(amount) {
  return new Intl.NumberFormat('ru-RU', {
    style: 'currency',
    currency: 'RUB',
    minimumFractionDigits: 0
  }).format(amount)
}
</script>