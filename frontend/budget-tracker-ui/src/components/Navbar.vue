<template>
  <nav class="navbar navbar-expand-lg">
    <div class="container">
      <router-link class="navbar-brand" to="/dashboard">
        <i class="bi bi-wallet2 me-2"></i>
        BudgetTracker
      </router-link>
      
      <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#navbarNav">
        <span class="navbar-toggler-icon"></span>
      </button>
      
      <div class="collapse navbar-collapse" id="navbarNav">
        <ul class="navbar-nav me-auto">
          <li class="nav-item">
            <router-link class="nav-link" to="/dashboard">
              <i class="bi bi-grid me-1"></i> Мои бюджеты
            </router-link>
          </li>
          <li class="nav-item">
            <router-link class="nav-link" to="/dashboard/create-budget">
              <i class="bi bi-plus-circle me-1"></i> Создать бюджет
            </router-link>
          </li>
        </ul>
        
        <div class="d-flex align-items-center">
          <button @click="themeStore.toggleTheme" class="btn btn-link text-decoration-none me-3">
            <i v-if="themeStore.currentTheme === 'light'" class="bi bi-moon-stars-fill"></i>
            <i v-else class="bi bi-sun-fill"></i>
          </button>
          
          <div class="dropdown">
            <button class="btn btn-outline-secondary dropdown-toggle" type="button" data-bs-toggle="dropdown">
              <i class="bi bi-person-circle me-1"></i>
              {{ authStore.user?.email || 'Пользователь' }}
            </button>
            <ul class="dropdown-menu dropdown-menu-end">
              <li>
                <router-link class="dropdown-item" to="/dashboard/profile">
                  <i class="bi bi-person me-2"></i> Профиль
                </router-link>
              </li>
              <li><hr class="dropdown-divider"></li>
              <li>
                <button class="dropdown-item text-danger" @click="authStore.logout">
                  <i class="bi bi-box-arrow-right me-2"></i> Выйти
                </button>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>
  </nav>
</template>

<script setup>
import { useAuthStore } from '@/stores/authStore'
import { useThemeStore } from '@/stores/themeStore'

const authStore = useAuthStore()
const themeStore = useThemeStore()
</script>