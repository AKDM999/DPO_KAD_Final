<template>
  <div>
    <div class="row">
      <div class="col-md-6 mb-4">
        <div class="card">
          <div class="card-header">
            <h5 class="mb-0">Соотношение категорий расходов</h5>
          </div>
          <div class="card-body">
            <Doughnut v-if="pieData" :data="pieData" :options="pieOptions" />
            <p v-else class="text-center text-muted">Нет данных для отображения</p>
          </div>
        </div>
      </div>
      
      <div class="col-md-6 mb-4">
        <div class="card">
          <div class="card-header d-flex justify-content-between align-items-center">
            <h5 class="mb-0">Доходы и расходы</h5>
            <select v-model="selectedPeriod" @change="loadAnalytics" class="form-select form-select-sm w-auto">
              <option value="month">Месяц</option>
              <option value="halfyear">Полгода</option>
              <option value="year">Год</option>
            </select>
          </div>
          <div class="card-body">
            <Line v-if="lineData" :data="lineData" :options="lineOptions" />
            <p v-else class="text-center text-muted">Нет данных для отображения</p>
          </div>
        </div>
      </div>
    </div>
    
    <div class="row">
      <div class="col-12">
        <div class="card">
          <div class="card-body">
            <div class="row text-center">
              <div class="col-4">
                <h6 class="text-muted">Доходы за период</h6>
                <h4 class="text-success">{{ formatCurrency(analyticsData.totalIncome) }}</h4>
              </div>
              <div class="col-4">
                <h6 class="text-muted">Расходы за период</h6>
                <h4 class="text-danger">{{ formatCurrency(analyticsData.totalExpenses) }}</h4>
              </div>
              <div class="col-4">
                <h6 class="text-muted">Баланс</h6>
                <h4 :class="analyticsData.balance >= 0 ? 'text-primary' : 'text-danger'">
                  {{ formatCurrency(analyticsData.balance) }}
                </h4>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { Doughnut, Line } from 'vue-chartjs'
import {
  Chart as ChartJS,
  ArcElement,
  Tooltip,
  Legend,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Title,
  Filler
} from 'chart.js'
import { analyticsApi } from '@/api'

ChartJS.register(
  ArcElement,
  Tooltip,
  Legend,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Title,
  Filler
)

const props = defineProps({
  budgetId: { type: Number, required: true }
})

const selectedPeriod = ref('month')
const analyticsData = ref({
  expensePie: [],
  incomeTimeline: [],
  expenseTimeline: [],
  totalIncome: 0,
  totalExpenses: 0,
  balance: 0
})

const pieData = computed(() => {
  if (!analyticsData.value.expensePie?.length) return null
  
  return {
    labels: analyticsData.value.expensePie.map(i => i.categoryName),
    datasets: [{
      data: analyticsData.value.expensePie.map(i => i.total),
      backgroundColor: analyticsData.value.expensePie.map(i => i.color),
      borderWidth: 1
    }]
  }
})

const lineData = computed(() => {
  if (!analyticsData.value.incomeTimeline?.length && !analyticsData.value.expenseTimeline?.length) return null
  
  const labels = [...new Set([
    ...analyticsData.value.incomeTimeline.map(i => i.date),
    ...analyticsData.value.expenseTimeline.map(i => i.date)
  ])].sort()
  
  return {
    labels,
    datasets: [
      {
        label: 'Доходы',
        data: labels.map(date => {
          const found = analyticsData.value.incomeTimeline.find(i => i.date === date)
          return found ? found.total : 0
        }),
        borderColor: '#28a745',
        backgroundColor: 'rgba(40, 167, 69, 0.1)',
        fill: true,
        tension: 0.4
      },
      {
        label: 'Расходы',
        data: labels.map(date => {
          const found = analyticsData.value.expenseTimeline.find(i => i.date === date)
          return found ? found.total : 0
        }),
        borderColor: '#dc3545',
        backgroundColor: 'rgba(220, 53, 69, 0.1)',
        fill: true,
        tension: 0.4
      }
    ]
  }
})

const pieOptions = {
  responsive: true,
  plugins: {
    legend: {
      position: 'bottom'
    }
  }
}

const lineOptions = {
  responsive: true,
  plugins: {
    legend: {
      position: 'bottom'
    }
  },
  scales: {
    y: {
      beginAtZero: true
    }
  }
}

async function loadAnalytics() {
  try {
    const response = await analyticsApi.getOverview(props.budgetId, selectedPeriod.value)
    analyticsData.value = response.data
  } catch (error) {
    console.error('Failed to load analytics:', error)
  }
}

function formatCurrency(amount) {
  return new Intl.NumberFormat('ru-RU', {
    style: 'currency',
    currency: 'RUB',
    minimumFractionDigits: 0
  }).format(amount)
}

onMounted(loadAnalytics)
</script>