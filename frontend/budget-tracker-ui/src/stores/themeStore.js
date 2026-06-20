import { defineStore } from 'pinia'
import { ref, watch } from 'vue'

export const useThemeStore = defineStore('theme', () => {
  const currentTheme = ref(localStorage.getItem('theme') || 'light')

  function toggleTheme() {
    currentTheme.value = currentTheme.value === 'light' ? 'dark' : 'light'
    localStorage.setItem('theme', currentTheme.value)
    applyTheme(currentTheme.value)
  }

  function applyTheme(theme) {
    document.documentElement.setAttribute('data-bs-theme', theme)
  }

  watch(currentTheme, applyTheme, { immediate: true })

  return { currentTheme, toggleTheme }
})