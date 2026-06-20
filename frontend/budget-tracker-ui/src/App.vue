<template>
  <div id="app">
    <router-view v-slot="{ Component, route }">
      <transition name="fade" mode="out-in">
        <component :is="Component" :key="route.path" />
      </transition>
    </router-view>
  </div>
</template>

<script setup>
import { onErrorCaptured } from 'vue'
import { useRouter } from 'vue-router'

const router = useRouter()

onErrorCaptured((err, instance, info) => {
  console.error('Global error:', err, info)
  // Можно перенаправить на страницу ошибки
  return false
})
</script>

<style>
.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.3s ease;
}

.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>