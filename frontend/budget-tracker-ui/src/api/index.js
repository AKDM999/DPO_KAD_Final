import http from './http'

export const authApi = {
  login: (credentials) => http.post('/auth/login', credentials),
  register: (userData) => http.post('/auth/register', userData),
  getProfile: () => http.get('/auth/profile'),
  deleteAccount: (password) => http.delete('/auth/account', { data: { password } })
}

export const budgetsApi = {
  getAll: () => http.get('/budgets'),
  getById: (id) => http.get(`/budgets/${id}`),
  create: (data) => http.post('/budgets', data),
  delete: (id) => http.delete(`/budgets/${id}`),
  getPersonal: () => http.get('/budgets/personal'),
  getUserPersonalBudgets: (userId) => http.get(`/budgets/user/${userId}/personal`),
  addMember: (budgetId, userEmail, personalBudgetIds = []) => 
    http.post(`/budgets/${budgetId}/members`, { 
      userEmail, 
      personalBudgetIds 
    }),
  linkPersonalBudget: (budgetId, memberId, personalBudgetId) =>
    http.post(`/budgets/${budgetId}/members/${memberId}/link`, { personalBudgetId }),
  unlinkPersonalBudget: (budgetId, linkId) =>
    http.delete(`/budgets/${budgetId}/links/${linkId}`)
}

export const transactionsApi = {
  getAll: (budgetId, params) => http.get(`/budgets/${budgetId}/transactions`, { params }),
  create: (budgetId, data) => http.post(`/budgets/${budgetId}/transactions`, data),
  update: (budgetId, transactionId, data) => 
    http.put(`/budgets/${budgetId}/transactions/${transactionId}`, data),
  delete: (budgetId, transactionId) => 
    http.delete(`/budgets/${budgetId}/transactions/${transactionId}`)
}

export const categoriesApi = {
  getAll: (budgetId) => http.get(`/budgets/${budgetId}/categories`),
  create: (budgetId, data) => http.post(`/budgets/${budgetId}/categories`, data),
  delete: (budgetId, categoryId) => http.delete(`/budgets/${budgetId}/categories/${categoryId}`),
  update: (budgetId, categoryId, data) => http.put(`/budgets/${budgetId}/categories/${categoryId}`, data)
}

export const analyticsApi = {
  getOverview: (budgetId, period) => 
    http.get(`/budgets/${budgetId}/analytics/overview`, { params: { period } }),
  getFamily: (budgetId) => 
    http.get(`/budgets/${budgetId}/analytics/family-summary`) // Измененный эндпоинт
}

// Также можно добавить дефолтный экспорт для совместимости
export default {
  authApi,
  budgetsApi,
  transactionsApi,
  categoriesApi,
  analyticsApi
}