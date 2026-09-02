<template>
  <div class="profile">
    <!-- Header -->
    <header class="profile-top">
      <div class="profile-kicker-row">
        <p class="kicker kicker--amber">Your Account</p>
        <span :class="authStore.isAdmin ? 'badge badge-amber' : 'badge badge-gray'">
          {{ authStore.isAdmin ? 'Editor' : 'Reader' }}
        </span>
      </div>
    </header>

    <div class="profile-cols">
    <!-- Account -->
    <section class="acct">
      <h2 class="section-title">Account</h2>
      <div class="acct-list">
        <button class="acct-row" @click="openEdit('username')">
          <span class="acct-row-main">
            <span class="acct-label">Username</span>
            <span class="acct-value">{{ display.username }}</span>
          </span>
          <svg class="acct-chevron" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg>
        </button>

        <button class="acct-row" @click="openEdit('email')">
          <span class="acct-row-main">
            <span class="acct-label">Email</span>
            <span class="acct-value">{{ display.email || 'Not set' }}</span>
          </span>
          <svg class="acct-chevron" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg>
        </button>

        <button class="acct-row" @click="openEdit('password')">
          <span class="acct-row-main">
            <span class="acct-label">Password</span>
            <span class="acct-value acct-dots">••••••••••</span>
          </span>
          <svg class="acct-chevron" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg>
        </button>
      </div>
    </section>

    <!-- Reading stats -->
    <section class="stats">
      <h2 class="section-title">Reading Stats</h2>
      <div v-if="statsLoading" class="stats-grid">
        <div class="skeleton" style="height:52px" v-for="i in 6" :key="i" />
      </div>
      <div v-else class="stats-grid">
        <div class="stat" v-for="s in stats" :key="s.label">
          <span class="stat-num" :class="{ 'is-amber': s.amber }">{{ s.value }}</span>
          <span class="stat-label">{{ s.label }}</span>
        </div>
      </div>

      <div class="progress" v-if="!statsLoading && totalBooks > 0">
        <div class="progress-head">
          <span>Library Read</span>
          <span class="progress-pct">{{ readPct }}%</span>
        </div>
        <div class="progress-track"><div class="progress-fill" :style="{ width: readPct + '%' }"></div></div>
        <span class="progress-note">{{ readCount }} of {{ totalBooks }} books finished</span>
      </div>
    </section>
    </div>

    <!-- Edit popup -->
    <Teleport to="body">
      <div v-if="editing" class="modal-overlay" @click.self="closeEdit">
        <div class="modal" style="max-width:420px">
          <div class="modal-header">
            <h3>{{ editTitle }}</h3>
            <button class="btn-icon" @click="closeEdit">✕</button>
          </div>

          <div v-if="editing === 'username'" class="form-group">
            <label class="form-label">Username</label>
            <input v-model="form.username" class="form-input" autofocus @keyup.enter="saveEdit" />
          </div>

          <div v-else-if="editing === 'email'" class="form-group">
            <label class="form-label">Email</label>
            <input v-model="form.email" type="email" class="form-input" autofocus @keyup.enter="saveEdit" />
          </div>

          <template v-else-if="editing === 'password'">
            <div class="form-group">
              <label class="form-label">Current Password</label>
              <input v-model="form.currentPassword" type="password" class="form-input" autofocus />
            </div>
            <div class="form-group" style="margin-top:14px">
              <label class="form-label">New Password</label>
              <input v-model="form.newPassword" type="password" class="form-input" placeholder="Min 8 characters" @keyup.enter="saveEdit" />
            </div>
          </template>

          <p v-if="editError" class="edit-error">{{ editError }}</p>

          <div class="modal-footer">
            <button class="btn btn-secondary" @click="closeEdit">Cancel</button>
            <button class="btn btn-primary" :disabled="saving" @click="saveEdit">{{ saving ? 'Saving…' : 'Save' }}</button>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted, computed } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { userBooksApi, bookReviewsApi, characterReviewsApi, scenesApi } from '@/api/index'
import { usersApi } from '@/api/users'
import { useToast } from '@/composables/useToast'

const authStore = useAuthStore()
const toast = useToast()

const display = reactive({ username: authStore.username, email: authStore.email })

const statsLoading = ref(true)
const userBooks = ref([])
const bookReviews = ref([])
const charReviews = ref([])
const sceneCount = ref(0)

const totalBooks = computed(() => userBooks.value.length)
const readCount = computed(() => userBooks.value.filter(ub => ub.status === 'Read').length)
const readPct = computed(() => totalBooks.value ? Math.round((readCount.value / totalBooks.value) * 100) : 0)

const reviewCount = computed(() => bookReviews.value.length + charReviews.value.length)
const avgRating = computed(() => {
  const vals = [
    ...bookReviews.value.map(r => r.rating),
    ...charReviews.value.map(r => r.overallRating),
  ].filter(v => typeof v === 'number' && v > 0)
  return vals.length ? (vals.reduce((a, b) => a + b, 0) / vals.length).toFixed(1) : null
})

const stats = computed(() => {
  const reading = userBooks.value.filter(ub => ub.status === 'Reading').length
  const wtr = userBooks.value.filter(ub => ub.status === 'WantToRead').length
  return [
    { label: 'In Library', value: totalBooks.value },
    { label: 'Read', value: readCount.value },
    { label: 'Currently Reading', value: reading },
    { label: 'Want to Read', value: wtr },
    { label: 'Reviews Written', value: reviewCount.value },
    { label: 'Scenes Created', value: sceneCount.value },
    { label: 'Avg Rating Given', value: avgRating.value != null ? avgRating.value : '—', amber: avgRating.value != null },
  ]
})

/* ── Edit popups ── */
const editing = ref(null)
const saving = ref(false)
const editError = ref('')
const form = reactive({ username: '', email: '', currentPassword: '', newPassword: '' })

const editTitle = computed(() => ({
  username: 'Edit username',
  email: 'Edit email',
  password: 'Change password',
}[editing.value] || ''))

function openEdit(field) {
  editError.value = ''
  form.username = display.username || ''
  form.email = display.email || ''
  form.currentPassword = ''
  form.newPassword = ''
  editing.value = field
}

function closeEdit() {
  editing.value = null
}

async function saveEdit() {
  editError.value = ''
  const payload = {}
  if (editing.value === 'username') {
    const v = form.username.trim()
    if (v.length < 3) { editError.value = 'Username must be at least 3 characters.'; return }
    if (v === display.username) { closeEdit(); return }
    payload.username = v
  } else if (editing.value === 'email') {
    const v = form.email.trim()
    if (!/^\S+@\S+\.\S+$/.test(v)) { editError.value = 'Enter a valid email address.'; return }
    if (v === display.email) { closeEdit(); return }
    payload.email = v
  } else if (editing.value === 'password') {
    if (!form.currentPassword) { editError.value = 'Enter your current password.'; return }
    if (form.newPassword.length < 8) { editError.value = 'New password must be at least 8 characters.'; return }
    payload.currentPassword = form.currentPassword
    payload.newPassword = form.newPassword
  }

  saving.value = true
  try {
    await usersApi.update(payload)
    if (payload.username) { display.username = payload.username; toast.success('Username updated — sign in again to refresh it everywhere.') }
    else if (payload.email) { display.email = payload.email; toast.success('Email updated.') }
    else { toast.success('Password changed.') }
    closeEdit()
  } catch (e) {
    editError.value = (e.response && e.response.data) ? (typeof e.response.data === 'string' ? e.response.data : 'Update failed.') : 'Update failed.'
  } finally { saving.value = false }
}

/* ── Stats ── */
async function fetchStats() {
  statsLoading.value = true
  try {
    const [books, bReviews, cReviews, scenes] = await Promise.allSettled([
      userBooksApi.getMy({ pageSize: 500 }),
      bookReviewsApi.getMy({ pageSize: 500 }),
      characterReviewsApi.getMy({ pageSize: 500 }),
      scenesApi.getMy(),
    ])
    const arr = (r) => r.status === 'fulfilled' ? (r.value.data.items || r.value.data || []) : []
    userBooks.value = arr(books)
    bookReviews.value = arr(bReviews)
    charReviews.value = arr(cReviews)
    sceneCount.value = arr(scenes).length
  } catch {}
  finally { statsLoading.value = false }
}

onMounted(fetchStats)
</script>

<style scoped>
.profile { max-width: 1080px; }
.profile-cols { display: grid; grid-template-columns: minmax(0, 1.05fr) minmax(0, 1fr); gap: 56px; align-items: start; margin-top: 28px; }

/* Header */
.profile-top { padding-bottom: 2px; }
.profile-kicker-row { display: flex; align-items: center; gap: 12px; margin-bottom: 10px; flex-wrap: wrap; }
.profile-top h1 { margin: 0; }

.section-title { font-family: var(--font-display); font-weight: 700; font-size: 1.2rem; letter-spacing: -0.01em; }

/* Account list */
.acct { max-width: 560px; }
.acct-list { margin-top: 8px; }
.acct-row {
  width: 100%; display: flex; align-items: center; justify-content: space-between; gap: 16px;
  padding: 17px 6px; background: none; border: none; border-bottom: 1px solid var(--border);
  cursor: pointer; text-align: left; color: var(--text); transition: background var(--transition);
}
.acct-row:hover { background: var(--bg-2); }
.acct-row:focus-visible { outline: 2px solid var(--amber); outline-offset: -2px; }
.acct-row-main { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
.acct-label { font-family: var(--font-mono); font-size: 0.62rem; text-transform: uppercase; letter-spacing: 0.16em; color: var(--text-3); }
.acct-value { font-size: 1rem; color: var(--text); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; max-width: 100%; }
.acct-dots { letter-spacing: 2px; color: var(--text-2); }
.acct-chevron { color: var(--text-3); flex: none; transition: color var(--transition), transform var(--transition); }
.acct-row:hover .acct-chevron { color: var(--amber); transform: translateX(2px); }

/* Stats */
.stats { margin-top: 0; }
.stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(120px, 1fr)); gap: 24px 18px; margin-top: 16px; }
.stat { display: flex; flex-direction: column; gap: 6px; }
.stat-num { font-family: var(--font-display); font-weight: 800; font-size: 1.9rem; line-height: 1; color: var(--text); font-variant-numeric: lining-nums tabular-nums; }
.stat-num.is-amber { color: var(--amber); }
.stat-label { font-family: var(--font-mono); font-size: 0.6rem; text-transform: uppercase; letter-spacing: 0.12em; color: var(--text-3); }

/* Progress */
.progress { margin-top: 34px; max-width: 520px; }
.progress-head { display: flex; justify-content: space-between; align-items: baseline; font-family: var(--font-mono); font-size: 0.68rem; text-transform: uppercase; letter-spacing: 0.12em; color: var(--text-2); margin-bottom: 8px; }
.progress-pct { color: var(--amber); font-weight: 500; }
.progress-track { height: 4px; background: var(--bg-4); border-radius: 999px; overflow: hidden; }
.progress-fill { height: 100%; background: var(--amber); border-radius: 999px; transition: width 0.4s ease; }
.progress-note { display: block; margin-top: 8px; font-family: var(--font-mono); font-size: 0.62rem; letter-spacing: 0.04em; color: var(--text-3); }

@media (max-width: 860px) {
  .profile-cols { grid-template-columns: 1fr; gap: 40px; }
  .acct { max-width: none; }
}

.edit-error { color: var(--danger); font-size: 0.88rem; margin-top: 12px; }
</style>
