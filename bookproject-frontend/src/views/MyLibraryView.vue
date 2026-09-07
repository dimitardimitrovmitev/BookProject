<template>
  <div>
    <div class="page-header">
      <div class="page-header-left">
        <span class="kicker kicker--amber">Your Shelves</span>
        <h1>My Library</h1>
        <p>Everything you're reading, meaning to read, and have read.</p>
      </div>
    </div>

    <!-- Top tabs -->
    <div class="lib-tabs">
      <button
        v-for="tab in tabs"
        :key="tab.value"
        :class="['lib-tab', { active: activeView === tab.value }]"
        @click="activeView = tab.value"
      >{{ tab.label }}</button>
    </div>

    <!-- BOOKS -->
    <div v-if="activeView === 'books'" class="lib-layout">
      <!-- Shelves sidebar -->
      <aside class="shelf-nav">
        <button
          v-for="shelf in shelves"
          :key="shelf.key"
          :class="['shelf-item', { active: activeShelf === shelf.key }]"
          @click="activeShelf = shelf.key"
        >
          <span class="shelf-icon">
            <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
              <path :d="shelf.icon" />
            </svg>
          </span>
          <span class="shelf-label">{{ shelf.label }}</span>
          <span class="shelf-count">{{ countByStatus(shelf.key) }}</span>
        </button>
      </aside>

      <!-- Main -->
      <div class="shelf-main">
        <div class="shelf-toolbar">
          <div class="search-bar shelf-search">
            <svg class="search-icon" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.35-4.35"/></svg>
            <input v-model="search" class="form-input" placeholder="Search your library…" />
          </div>
          <div class="shelf-sort">
            <span class="sort-label">Sort by</span>
            <select v-model="sortBy" class="form-select">
              <option value="recency">Recency</option>
              <option value="title">Title</option>
              <option value="author">Author</option>
            </select>
          </div>
        </div>

        <!-- Loading -->
        <div v-if="loading" style="display:flex;flex-direction:column;gap:10px;margin-top:8px">
          <div v-for="i in 4" :key="i" class="skeleton" style="height:82px;border-radius:0" />
        </div>

        <!-- Rows -->
        <div v-else-if="visibleBooks.length" class="lib-list">
          <div v-for="ub in visibleBooks" :key="ub.bookId" class="lib-row">
            <RouterLink :to="`/books/${ub.bookId}`" class="lib-row-cover">
              <img v-if="!coverErrors[ub.bookId] && coverUrl(ub)" :src="coverUrl(ub)" :alt="bookMap[ub.bookId]?.title" @error="coverErrors[ub.bookId] = true" />
              <span v-else class="lib-row-cover-fallback"><svg class="fallback-mark" viewBox="0 0 48 48" aria-hidden="true"><g stroke="var(--amber)" stroke-width="2.4" fill="none" stroke-linecap="square"><path d="M8 22 V8 H22" /><path d="M40 26 V40 H26" /><line x1="18" y1="24" x2="30" y2="24" /></g></svg></span>
            </RouterLink>

            <RouterLink :to="`/books/${ub.bookId}`" class="lib-row-main">
              <span class="lib-row-title">{{ bookMap[ub.bookId]?.title || `Book #${ub.bookId}` }}</span>
              <span class="lib-row-author">{{ bookMap[ub.bookId]?.author || '—' }}</span>
              <StarRating v-if="ub.userRating" :value="ub.userRating" style="margin-top:4px" />
            </RouterLink>

            <div class="lib-row-actions">
              <div class="shelf-pill" :class="statusClass(ub.status)">
                <svg class="pill-icon" width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path :d="iconForStatus(ub.status)" /></svg>
                <span class="pill-label">{{ statusMeta[ub.status]?.label || 'Want to read' }}</span>
                <svg class="pill-caret" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M6 9l6 6 6-6"/></svg>
                <select class="pill-select" :value="ub.status" aria-label="Change shelf" @click.stop @change="updateStatus(ub, $event.target.value)">
                  <option value="WantToRead">Want to read</option>
                  <option value="Reading">Currently reading</option>
                  <option value="DNF">Did not finish</option>
                  <option value="Read">Finished</option>
                </select>
              </div>

              <div class="row-menu-wrap">
                <button class="kebab-btn" title="More" @click.stop="toggleMenu(ub.bookId)">⋮</button>
                <div v-if="openMenu === ub.bookId" class="row-menu" @click.stop>
                  <RouterLink :to="`/books/${ub.bookId}`" class="row-menu-item">View book</RouterLink>
                  <button class="row-menu-item danger" @click="confirmRemove(ub)">Remove from library</button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- Empty -->
        <div v-else class="empty-state" style="padding:56px 0">
          <div class="empty-state-icon">📚</div>
          <h3>{{ search ? 'No matches' : 'Nothing on this shelf yet' }}</h3>
          <p v-if="!search">Browse the collection and add books to your library.</p>
          <RouterLink v-if="!search" to="/books" class="btn btn-primary" style="margin-top:16px;display:inline-flex">Browse Books</RouterLink>
        </div>
      </div>
    </div>

    <!-- REVIEWS -->
    <div v-else class="reviews-pane">
      <div class="subtabs">
        <button :class="['subtab', { active: reviewSub === 'book' }]" @click="reviewSub = 'book'">Book reviews</button>
        <button :class="['subtab', { active: reviewSub === 'character' }]" @click="reviewSub = 'character'">Character reviews</button>
      </div>

      <!-- Book reviews -->
      <div v-if="reviewSub === 'book'">
        <div v-if="reviewsLoading" style="margin-top:8px">
          <div v-for="i in 3" :key="i" class="skeleton" style="height:104px;border-radius:0;margin-bottom:12px" />
        </div>
        <div v-else-if="reviews.length" style="margin-top:8px">
          <RouterLink
            v-for="r in reviews"
            :key="r.bookReviewId"
            :to="`/books/${r.bookId}#my-review`"
            class="review-item card review-link"
          >
            <div class="review-item-header">
              <span class="review-book-link">{{ bookMap[r.bookId]?.title || `Book #${r.bookId}` }}</span>
              <StarRating :value="r.rating" :show-value="true" />
            </div>
            <p v-if="r.reviewText" class="review-body">{{ r.reviewText }}</p>
            <span class="text-muted review-date">{{ formatDate(r.createdAt) }}</span>
          </RouterLink>
        </div>
        <div v-else class="empty-state" style="padding:56px 0">
          <div class="empty-state-icon">✍️</div>
          <h3>No book reviews yet</h3>
          <p>Reviews you write on a book will show up here.</p>
        </div>
      </div>

      <!-- Character reviews -->
      <div v-else>
        <div v-if="charReviewsLoading" style="margin-top:8px">
          <div v-for="i in 3" :key="i" class="skeleton" style="height:150px;border-radius:0;margin-bottom:12px" />
        </div>
        <div v-else-if="charReviews.length" style="margin-top:8px">
          <RouterLink
            v-for="r in charReviews"
            :key="r.characterReviewId"
            :to="`/characters/${r.characterId}#my-review`"
            class="review-item card review-link char-review"
          >
            <div v-if="r.portraitImageUrl" class="cr-portrait">
              <img :src="resolveMediaUrl(r.portraitImageUrl)" :alt="charMap[r.characterId]?.name || 'Character portrait'" />
            </div>
            <div class="cr-body">
              <div class="review-item-header">
                <span class="review-book-link">{{ charMap[r.characterId]?.name || `Character #${r.characterId}` }}</span>
                <StarRating :value="r.overallRating" :show-value="true" />
              </div>
              <div class="cr-subratings">
                <div v-for="f in ratingFields" :key="f.key" class="cr-subrating">
                  <span class="cr-sub-label">{{ f.label }}</span>
                  <StarRating :value="r[f.key]" />
                </div>
              </div>
              <p v-if="r.reviewText" class="review-body">{{ r.reviewText }}</p>
              <span class="text-muted review-date">{{ formatDate(r.createdAt) }}</span>
            </div>
          </RouterLink>
        </div>
        <div v-else class="empty-state" style="padding:56px 0">
          <div class="empty-state-icon">👤</div>
          <h3>No character reviews yet</h3>
          <p>Reviews you write on a character will show up here.</p>
        </div>
      </div>
    </div>

    <ConfirmModal
      :show="showDelete"
      title="Remove from Library"
      :message="`Remove '${bookMap[removingBook?.bookId]?.title || 'this book'}' from your library?`"
      :loading="deleteLoading"
      @confirm="handleRemove"
      @cancel="showDelete = false"
    />
  </div>
</template>

<script setup>
import { ref, computed, watch, onMounted, onUnmounted } from 'vue'
import { userBooksApi, bookReviewsApi, characterReviewsApi, charactersApi } from '@/api/index'
import { booksApi } from '@/api/books'
import { resolveMediaUrl } from '@/api/client'
import { useToast } from '@/composables/useToast'
import StarRating from '@/components/common/StarRating.vue'
import ConfirmModal from '@/components/common/ConfirmModal.vue'

const toast = useToast()

const userBooks = ref([])
const bookMap = ref({})
const loading = ref(false)
const coverErrors = ref({})

const activeView = ref('books')
const activeShelf = ref('all')
const search = ref('')
const sortBy = ref('recency')
const openMenu = ref(null)

const reviewSub = ref('book')

const reviews = ref([])
const reviewsLoading = ref(false)
let reviewsLoaded = false

const charReviews = ref([])
const charReviewsLoading = ref(false)
let charReviewsLoaded = false
const charMap = ref({})

const ratingFields = [
  { key: 'depthComplexity',          label: 'Depth' },
  { key: 'characterDevelopment',     label: 'Development' },
  { key: 'consistencyBelievability', label: 'Consistency' },
  { key: 'impactOnStory',            label: 'Impact' },
  { key: 'memorability',             label: 'Memorability' },
]

const showDelete = ref(false)
const removingBook = ref(null)
const deleteLoading = ref(false)

const tabs = [
  { label: 'Books', value: 'books' },
  { label: 'Reviews', value: 'reviews' },
]

const shelves = [
  { key: 'all',        label: 'All books',         icon: 'M4 19V5M9 19V9M14 19v-7M19 19V7' },
  { key: 'WantToRead', label: 'Want to read',      icon: 'M6 3h12v18l-6-4-6 4V3z' },
  { key: 'Reading',    label: 'Currently reading', icon: 'M4 5a2 2 0 0 1 2-2h12v18H6a2 2 0 0 1-2-2V5zM8 3v18' },
  { key: 'DNF',        label: 'Did not finish',    icon: 'M12 3v10m0 0l-4-4m4 4l4-4M5 21h14' },
  { key: 'Read',       label: 'Finished',          icon: 'M4 12l5 5L20 6' },
]

const statusMeta = {
  WantToRead: { label: 'Want to read',      icon: 'M6 3h12v18l-6-4-6 4V3z',                       cls: 'pill-want' },
  Reading:    { label: 'Currently reading', icon: 'M4 5a2 2 0 0 1 2-2h12v18H6a2 2 0 0 1-2-2V5z', cls: 'pill-reading' },
  DNF:        { label: 'Did not finish',    icon: 'M12 3v10m0 0l-4-4m4 4l4-4M5 21h14',           cls: 'pill-dnf' },
  Read:       { label: 'Finished',          icon: 'M4 12l5 5L20 6',                               cls: 'pill-read' },
}
function iconForStatus(s) { return statusMeta[s]?.icon || statusMeta.WantToRead.icon }
function statusClass(s) { return statusMeta[s]?.cls || 'pill-want' }

const shelfBooks = computed(() =>
  activeShelf.value === 'all'
    ? userBooks.value
    : userBooks.value.filter(ub => ub.status === activeShelf.value)
)

const visibleBooks = computed(() => {
  let list = shelfBooks.value
  const q = search.value.trim().toLowerCase()
  if (q) {
    list = list.filter(ub => {
      const b = bookMap.value[ub.bookId]
      return (b?.title || '').toLowerCase().includes(q) || (b?.author || '').toLowerCase().includes(q)
    })
  }
  if (sortBy.value === 'title' || sortBy.value === 'author') {
    list = [...list].sort((a, b) => {
      const av = (bookMap.value[a.bookId]?.[sortBy.value] || '').toLowerCase()
      const bv = (bookMap.value[b.bookId]?.[sortBy.value] || '').toLowerCase()
      return av.localeCompare(bv)
    })
  }
  return list
})

function countByStatus(s) {
  return s === 'all' ? userBooks.value.length : userBooks.value.filter(ub => ub.status === s).length
}

function coverUrl(ub) {
  const b = bookMap.value[ub.bookId]
  if (b?.openLibraryId) return `https://covers.openlibrary.org/b/olid/${b.openLibraryId}-M.jpg`
  return b?.coverUrl || ''
}

function formatDate(d) {
  return new Date(d).toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' })
}

async function loadBooksInto(ids) {
  const missing = ids.filter(id => !bookMap.value[id])
  const results = await Promise.allSettled(missing.map(id => booksApi.getById(id)))
  results.forEach((r, i) => {
    if (r.status === 'fulfilled') bookMap.value[missing[i]] = r.value.data
  })
}

async function fetchLibrary() {
  loading.value = true
  try {
    const { data } = await userBooksApi.getMy({ pageSize: 200 })
    userBooks.value = data.items || []
    await loadBooksInto([...new Set(userBooks.value.map(ub => ub.bookId))])
  } catch { toast.error('Failed to load your library') }
  finally { loading.value = false }
}

async function fetchReviews() {
  if (reviewsLoaded) return
  reviewsLoading.value = true
  try {
    const { data } = await bookReviewsApi.getMy({ pageSize: 200 })
    reviews.value = data.items || (Array.isArray(data) ? data : [])
    await loadBooksInto([...new Set(reviews.value.map(r => r.bookId))])
    reviewsLoaded = true
  } catch { toast.error('Failed to load your reviews') }
  finally { reviewsLoading.value = false }
}

async function fetchCharReviews() {
  if (charReviewsLoaded) return
  charReviewsLoading.value = true
  try {
    const { data } = await characterReviewsApi.getMy({ pageSize: 200 })
    charReviews.value = data.items || (Array.isArray(data) ? data : [])
    const ids = [...new Set(charReviews.value.map(r => r.characterId))].filter(id => !charMap.value[id])
    const results = await Promise.allSettled(ids.map(id => charactersApi.getById(id)))
    results.forEach((r, i) => {
      if (r.status === 'fulfilled') charMap.value[ids[i]] = r.value.data
    })
    charReviewsLoaded = true
  } catch { toast.error('Failed to load your character reviews') }
  finally { charReviewsLoading.value = false }
}

async function updateStatus(ub, status) {
  try {
    const { data } = await userBooksApi.updateStatus(ub.bookId, { status })
    const idx = userBooks.value.findIndex(x => x.bookId === ub.bookId)
    if (idx !== -1) userBooks.value[idx] = data
    toast.success('Moved to ' + (statusMeta[status]?.label || status))
  } catch { toast.error('Failed to update') }
}

function toggleMenu(id) { openMenu.value = openMenu.value === id ? null : id }
function closeMenu() { openMenu.value = null }

function confirmRemove(ub) { removingBook.value = ub; openMenu.value = null; showDelete.value = true }

async function handleRemove() {
  deleteLoading.value = true
  try {
    await userBooksApi.remove(removingBook.value.bookId)
    userBooks.value = userBooks.value.filter(ub => ub.bookId !== removingBook.value.bookId)
    showDelete.value = false; removingBook.value = null
    toast.success('Removed from library')
  } catch { toast.error('Failed to remove') }
  finally { deleteLoading.value = false }
}

// Lazy-load review data the first time each (sub)tab is opened.
function loadActiveReviews() {
  if (reviewSub.value === 'book') fetchReviews()
  else fetchCharReviews()
}
watch(activeView, (v) => { if (v === 'reviews') loadActiveReviews() })
watch(reviewSub, () => { if (activeView.value === 'reviews') loadActiveReviews() })

onMounted(() => {
  fetchLibrary()
  document.addEventListener('click', closeMenu)
})
onUnmounted(() => document.removeEventListener('click', closeMenu))
</script>

<style scoped>
/* Tabs */
.lib-tabs { display:flex; gap:26px; border-bottom:1px solid var(--border); margin-bottom:24px; }
.lib-tab {
  background:none; border:none; padding:0 0 12px; cursor:pointer; margin-bottom:-1px;
  font-family:var(--font-display); font-size:1.05rem; color:var(--text-3);
  border-bottom:2px solid transparent; transition:color var(--transition), border-color var(--transition);
}
.lib-tab:hover { color:var(--text); }
.lib-tab.active { color:var(--text); border-bottom-color:var(--amber); }

/* Two-column layout */
.lib-layout { display:grid; grid-template-columns:232px 1fr; gap:32px; align-items:start; }

/* Shelf sidebar */
.shelf-nav { display:flex; flex-direction:column; gap:2px; position:sticky; top:16px; }
.shelf-item {
  display:flex; align-items:center; gap:11px; width:100%; text-align:left;
  background:none; border:none; cursor:pointer; padding:10px 12px; border-radius:var(--radius-2);
  color:var(--text-2); font-family:var(--font-body); font-size:0.9rem;
  transition:background var(--transition), color var(--transition);
}
.shelf-item:hover { background:var(--bg-3); color:var(--text); }
.shelf-item.active { background:var(--bg-3); color:var(--text); }
.shelf-item.active .shelf-icon { color:var(--amber); }
.shelf-icon { display:flex; color:var(--text-3); }
.shelf-label { flex:1; }
.shelf-count { font-family:var(--font-mono); font-size:0.72rem; color:var(--text-3); }
.shelf-item.active .shelf-count { color:var(--amber); }

/* Toolbar */
.shelf-toolbar { display:flex; align-items:center; justify-content:space-between; gap:14px; margin-bottom:18px; flex-wrap:wrap; }
.shelf-search { flex:1; min-width:200px; max-width:420px; }
.shelf-sort { display:flex; align-items:center; gap:8px; }
.sort-label { font-family:var(--font-mono); font-size:0.7rem; text-transform:uppercase; letter-spacing:0.1em; color:var(--text-3); white-space:nowrap; }
.shelf-sort .form-select { width:auto; padding-right:34px; }

/* List rows */
.lib-list { display:flex; flex-direction:column; }
.lib-row {
  display:flex; align-items:center; gap:16px; padding:14px 6px;
  border-bottom:1px solid var(--border-2, var(--border));
  transition:background var(--transition);
}
.lib-row:hover { background:var(--bg-2); }
.lib-row-cover {
  flex-shrink:0; width:46px; height:66px; background:var(--bg-3); overflow:hidden;
  border:1px solid var(--border-2, var(--border)); display:flex; align-items:center; justify-content:center;
}
.lib-row-cover img { width:100%; height:100%; object-fit:cover; }
.lib-row-cover-fallback { display:flex; opacity:0.5; }
.lib-row-cover-fallback .fallback-mark { width:22px; height:22px; }
.lib-row-main { flex:1; min-width:0; display:flex; flex-direction:column; color:inherit; text-decoration:none; }
.lib-row-title { font-family:var(--font-display); font-weight:700; font-size:1rem; color:var(--text); line-height:1.25; }
.lib-row:hover .lib-row-title { text-decoration:underline; text-decoration-color:var(--amber); text-underline-offset:3px; }
.lib-row-author { font-family:var(--font-display); font-style:italic; font-size:0.85rem; color:var(--text-2); margin-top:2px; }
.lib-row-actions { display:flex; align-items:center; gap:8px; flex-shrink:0; }

/* Status pill (wraps a native select) */
.shelf-pill {
  position:relative; display:inline-flex; align-items:center; gap:6px;
  padding:6px 10px; border-radius:999px; border:1px solid var(--border);
  background:var(--bg-3); color:var(--text-2); font-size:0.8rem;
  transition:border-color var(--transition), color var(--transition);
}
.shelf-pill:hover { border-color:var(--amber); color:var(--text); }
.shelf-pill .pill-label { white-space:nowrap; }
.shelf-pill .pill-icon, .shelf-pill .pill-caret { pointer-events:none; flex-shrink:0; }
.shelf-pill .pill-caret { opacity:0.7; }
/* Transparent select overlays the whole pill so a click anywhere opens the menu. */
.pill-select {
  position:absolute; inset:0; width:100%; height:100%;
  margin:0; padding:0; border:none; opacity:0; cursor:pointer;
}
.shelf-pill.pill-want    { color:var(--text-2); }
.shelf-pill.pill-reading { color:var(--amber); border-color:var(--amber-dim, var(--border)); }
.shelf-pill.pill-read    { color:var(--success, #6bbf74); }
.shelf-pill.pill-dnf     { color:var(--text-3); }

/* Kebab menu */
.row-menu-wrap { position:relative; }
.kebab-btn {
  background:none; border:none; cursor:pointer; color:var(--text-3);
  font-size:1.2rem; line-height:1; padding:4px 8px; border-radius:var(--radius-2);
}
.kebab-btn:hover { color:var(--text); background:var(--bg-3); }
.row-menu {
  position:absolute; right:0; top:calc(100% + 4px); z-index:20; min-width:180px;
  background:var(--bg-2); border:1px solid var(--border); border-radius:var(--radius-2);
  box-shadow:var(--shadow-2); overflow:hidden; display:flex; flex-direction:column;
}
.row-menu-item {
  text-align:left; background:none; border:none; cursor:pointer;
  padding:10px 14px; font-size:0.85rem; color:var(--text-2); text-decoration:none;
  transition:background var(--transition), color var(--transition);
}
.row-menu-item:hover { background:var(--bg-3); color:var(--text); }
.row-menu-item.danger { color:var(--danger); }
.row-menu-item.danger:hover { background:var(--danger-dim, rgba(220,60,60,0.12)); }

/* Reviews */
.subtabs { display:flex; gap:20px; margin-bottom:18px; }
.subtab {
  background:none; border:none; cursor:pointer; padding:6px 0; margin-bottom:-1px;
  font-family:var(--font-mono); font-size:0.72rem; text-transform:uppercase; letter-spacing:0.1em;
  color:var(--text-3); border-bottom:2px solid transparent;
  transition:color var(--transition), border-color var(--transition);
}
.subtab:hover { color:var(--text); }
.subtab.active { color:var(--amber); border-bottom-color:var(--amber); }

.review-item { padding:16px; margin-bottom:12px; }
.review-item-header { display:flex; align-items:center; justify-content:space-between; gap:12px; }
.review-book-link { font-family:var(--font-display); font-weight:700; font-size:1rem; color:var(--text); text-decoration:none; }
.review-link { display:block; color:inherit; text-decoration:none; transition:border-color var(--transition), box-shadow var(--transition); }
.review-link:hover { border-color:var(--amber); box-shadow:inset 3px 0 0 var(--amber); }
.review-link:hover .review-book-link { color:var(--amber); }
.review-body { color:var(--text); margin-top:8px; display:-webkit-box; -webkit-line-clamp:3; -webkit-box-orient:vertical; overflow:hidden; }
.review-date { font-size:0.78rem; margin-top:8px; display:block; }

.char-review { display:flex; gap:16px; align-items:flex-start; }
.cr-portrait { flex-shrink:0; width:64px; height:96px; overflow:hidden; background:var(--bg-3); border:1px solid var(--border-2, var(--border)); }
.cr-portrait img { width:100%; height:100%; object-fit:cover; }
.cr-body { flex:1; min-width:0; }
.cr-subratings { display:flex; flex-wrap:wrap; gap:12px 16px; margin-top:10px; }
.cr-subrating { display:flex; flex-direction:column; gap:2px; }
.cr-sub-label { font-size:0.64rem; color:var(--text-3); text-transform:uppercase; letter-spacing:0.05em; font-weight:600; }

@media (max-width: 780px) {
  .lib-layout { grid-template-columns:1fr; gap:18px; }
  .shelf-nav { flex-direction:row; flex-wrap:wrap; position:static; gap:6px; }
  .shelf-item { width:auto; }
  .shelf-label { display:none; }
  .shelf-item .shelf-count { margin-left:2px; }
}
</style>
