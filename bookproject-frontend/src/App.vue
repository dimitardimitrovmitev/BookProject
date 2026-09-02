<template>
  <div>
    <template v-if="showLayout">
      <div class="layout">
        <AppMasthead />
        <main class="main-content">
          <RouterView />
        </main>
        <AppFooter />
      </div>
    </template>
    <template v-else>
      <RouterView />
    </template>
    <ToastContainer />
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import AppMasthead from '@/components/common/AppMasthead.vue'
import AppFooter from '@/components/common/AppFooter.vue'
import ToastContainer from '@/components/common/ToastContainer.vue'

const route = useRoute()
const guestRoutes = ['/login', '/register']
const showLayout = computed(() => !guestRoutes.includes(route.path))
</script>
