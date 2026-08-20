<template>
  <header class="masthead">
    <!-- Top strip: wordmark + issue line + account -->
    <div class="masthead-top">
      <div class="masthead-top-inner">
        <RouterLink to="/" class="wordmark">
          <span class="wordmark-mark">B</span>
          <span class="wordmark-text">
            <span class="wordmark-title">BookProject</span>
            <span class="wordmark-sub">A Reading Companion</span>
          </span>
        </RouterLink>

        <div class="masthead-issue">
          <span class="issue-line">Est. MMXXVI</span>
          <span class="issue-line issue-dim">No. {{ issueNo }}</span>
        </div>

        <div class="account">
          <RouterLink to="/profile" class="account-user">
            <span class="account-avatar">{{ usernameInitial }}</span>
            <span class="account-name">{{ authStore.username || 'Reader' }}</span>
            <span v-if="authStore.isAdmin" class="account-role">Editor</span>
          </RouterLink>
          <button class="account-logout" @click="handleLogout" title="Sign out">Sign&nbsp;out</button>
        </div>
      </div>
    </div>

    <!-- Nav band -->
    <nav class="masthead-nav">
      <div class="masthead-nav-inner">
        <RouterLink v-for="item in nav" :key="item.to" :to="item.to" class="nav-link" :class="{ 'nav-link--home': item.to === '/' }">
          {{ item.label }}
        </RouterLink>
      </div>
    </nav>
  </header>
</template>

<script setup>
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const authStore = useAuthStore()
const router = useRouter()

const nav = [
  { to: '/',           label: 'Home' },
  { to: '/books',      label: 'Books' },
  { to: '/characters', label: 'Characters' },
  { to: '/my-library', label: 'My Library' },
  { to: '/scenes',     label: 'Scenes' },
  { to: '/explore',    label: 'Explore' },
  { to: '/users',      label: 'Readers' },
]

// A quiet, deterministic "issue number" — an intentional bit of masthead flavor.
const issueNo = computed(() => {
  const now = new Date()
  const start = new Date(now.getFullYear(), 0, 0)
  const day = Math.floor((now - start) / 86400000)
  return String(day).padStart(3, '0')
})

const usernameInitial = computed(() => (authStore.username || 'R').charAt(0).toUpperCase())

function handleLogout() {
  authStore.logout()
  router.push('/login')
}
</script>

<style scoped>
.masthead {
  position: sticky;
  top: 0;
  z-index: 100;
  background: var(--bg);
  border-bottom: 1px solid var(--rule);
}

/* ── Top strip ── */
.masthead-top { border-bottom: 1px solid var(--border); }
.masthead-top-inner {
  max-width: var(--shell-max);
  margin: 0 auto;
  padding: 16px 40px;
  display: grid;
  grid-template-columns: 1fr auto 1fr;
  align-items: center;
  gap: 20px;
}

.wordmark { display: inline-flex; align-items: center; gap: 12px; justify-self: start; }
.wordmark-mark {
  font-family: var(--font-display);
  font-weight: 900;
  font-size: 1.7rem;
  line-height: 1;
  color: #0d0d0f;
  background: var(--amber);
  width: 38px; height: 38px;
  display: flex; align-items: center; justify-content: center;
  /* deliberately NOT a circle — a printed block initial */
  border-radius: 1px;
}
.wordmark-text { display: flex; flex-direction: column; line-height: 1; }
.wordmark-title { font-family: var(--font-display); font-weight: 800; font-size: 1.25rem; color: var(--text); letter-spacing: -0.01em; }
.wordmark-sub { font-family: var(--font-mono); font-size: 0.62rem; text-transform: uppercase; letter-spacing: 0.22em; color: var(--text-3); margin-top: 3px; }

.masthead-issue { justify-self: center; text-align: center; display: flex; flex-direction: column; gap: 2px; }
.issue-line { font-family: var(--font-mono); font-size: 0.64rem; text-transform: uppercase; letter-spacing: 0.2em; color: var(--text-2); }
.issue-dim { color: var(--text-3); }

.account { justify-self: end; display: inline-flex; align-items: center; gap: 16px; }
.account-user { display: inline-flex; align-items: center; gap: 9px; color: var(--text-2); }
.account-user:hover { color: var(--text); }
.account-avatar {
  width: 30px; height: 30px; border-radius: 1px;
  background: transparent; color: var(--amber-2);
  border: 1px solid var(--border-2);
  font-family: var(--font-display); font-weight: 700; font-size: 0.9rem;
  display: flex; align-items: center; justify-content: center;
}
.account-name { font-family: var(--font-mono); font-size: 0.72rem; text-transform: uppercase; letter-spacing: 0.1em; }
.account-role {
  font-family: var(--font-mono); font-size: 0.58rem; text-transform: uppercase; letter-spacing: 0.12em;
  color: var(--rubric); border: 1px solid rgba(184,84,79,0.4); padding: 2px 6px; border-radius: 1px;
}
.account-logout {
  background: none; border: none; cursor: pointer;
  font-family: var(--font-mono); font-size: 0.66rem; text-transform: uppercase; letter-spacing: 0.12em;
  color: var(--text-3); transition: color var(--transition);
}
.account-logout:hover { color: var(--amber); }

/* ── Nav band ── */
.masthead-nav-inner {
  max-width: var(--shell-max);
  margin: 0 auto;
  padding: 0 40px;
  display: flex;
  align-items: stretch;
  gap: 4px;
  overflow-x: auto;
  scrollbar-width: none;
}
.masthead-nav-inner::-webkit-scrollbar { display: none; }

.nav-link {
  position: relative;
  font-family: var(--font-mono);
  font-size: 0.72rem;
  text-transform: uppercase;
  letter-spacing: 0.14em;
  color: var(--text-2);
  padding: 13px 16px;
  white-space: nowrap;
  border-bottom: 2px solid transparent;
  transition: color var(--transition), border-color var(--transition);
}
.nav-link:first-child { padding-left: 0; }
.nav-link:hover { color: var(--text); }
.nav-link.router-link-active {
  color: var(--amber);
  border-bottom-color: var(--amber);
}
/* Home matches exactly, so it doesn't light up on every child route */
.nav-link--home.router-link-active:not(.router-link-exact-active) {
  color: var(--text-2);
  border-bottom-color: transparent;
}
.nav-link--home.router-link-exact-active {
  color: var(--amber);
  border-bottom-color: var(--amber);
}

@media (max-width: 860px) {
  .masthead-top-inner { grid-template-columns: 1fr auto; }
  .masthead-issue { display: none; }
  .masthead-nav-inner { padding: 0 20px; }
  .masthead-top-inner { padding: 14px 20px; }
  .account-name { display: none; }
}
</style>
