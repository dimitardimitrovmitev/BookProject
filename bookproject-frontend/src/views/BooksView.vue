<template>
  <div>
    <div class="page-header">
      <div class="page-header-left">
        <span class="kicker kicker--amber">The Collection</span>
        <h1>Books</h1>
        <p>Every title on the shelves, by hand and by heart.</p>
      </div>
      <div class="page-actions">
        <button v-if="authStore.isAdmin" class="btn btn-primary" @click="showForm = true">
          + Add Book
        </button>
      </div>
    </div>

    <!-- Filters -->
    <div class="filters-bar">
      <div class="search-bar" style="flex:1;max-width:360px">
        <svg class="search-icon" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.35-4.35"/></svg>
        <input v-model="search" class="form-input" placeholder="Search by title or author…" @input="onSearch" />
      </div>
      <select v-model="sortBy" class="form-select" style="width:180px" @change="fetchBooks">
        <option value="title">Sort by Title</option>
        <option value="author">Sort by Author</option>
        <option value="publishedDate">Sort by Date</option>
      </select>
      <select v-model="sortDesc" class="form-select" style="width:120px" @change="fetchBooks">
        <option :value="false">Asc</option>
        <option :value="true">Desc</option>
      </select>
      <button
        class="btn btn-secondary genre-toggle"
        :class="{ 'genre-toggle--active': selectedGenreIds.length }"
        @click="showGenrePanel = !showGenrePanel"
      >
        Genres
        <span v-if="selectedGenreIds.length" class="genre-count">{{ selectedGenreIds.length }}</span>
        <span class="genre-caret">{{ showGenrePanel ? '▴' : '▾' }}</span>
      </button>
    </div>

    <!-- Genre filter panel -->
    <div v-if="showGenrePanel" class="genre-panel">
      <div class="genre-panel-head">
        <div class="match-mode">
          <span class="match-label">Match</span>
          <div class="segmented">
            <button :class="{ active: matchAll }" @click="setMatch(true)">All</button>
            <button :class="{ active: !matchAll }" @click="setMatch(false)">Any</button>
          </div>
          <span class="match-hint">{{ matchAll ? 'has every selected genre' : 'has any selected genre' }}</span>
        </div>
        <button v-if="selectedGenreIds.length" class="btn btn-ghost btn-sm" @click="clearGenres">Clear</button>
      </div>
      <div class="genre-chips">
        <button
          v-for="g in allGenres"
          :key="g.genreId"
          class="genre-chip"
          :class="{ selected: selectedGenreIds.includes(g.genreId) }"
          @click="toggleGenre(g.genreId)"
        >
          {{ g.name }}
        </button>
      </div>
    </div>

    <!-- Grid -->
    <div v-if="loading" class="grid-6" style="margin-top:24px">
      <div v-for="i in 12" :key="i" class="skeleton" style="aspect-ratio:2/3;border-radius:0" />
    </div>

    <div v-else-if="books.length" class="grid-6" style="margin-top:24px">
      <div v-for="book in books" :key="book.id" style="position:relative">
        <BookCard :book="book" />
        <div v-if="authStore.isAdmin" class="admin-actions">
          <button class="btn-icon" @click.prevent="editBook(book)" title="Edit">✎</button>
          <button class="btn-icon" @click.prevent="confirmDelete(book)" title="Delete" style="color:var(--danger)">✕</button>
        </div>
      </div>
    </div>

    <div v-else class="empty-state">
      <div class="empty-state-icon">📚</div>
      <h3>No books found</h3>
      <p>Try a different search term</p>
    </div>

    <div style="margin-top:32px">
      <AppPagination v-model="page" :total-pages="totalPages" @update:model-value="fetchBooks" />
    </div>

    <!-- Modals -->
    <BookFormModal
      :show="showForm"
      :book="editingBook"
      :genres="allGenres"
      :loading="formLoading"
      @close="closeForm"
      @submit="handleSubmit"
    />
    <ConfirmModal
      :show="showDelete"
      title="Delete Book"
      :message="`Delete '${deletingBook?.title}'? This cannot be undone.`"
      :loading="deleteLoading"
      @confirm="handleDelete"
      @cancel="showDelete = false"
    />
  </div>
</template>

<script setup>
import { ref, onMounted, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { booksApi } from '@/api/books'
import { genresApi } from '@/api/genres'
import { useToast } from '@/composables/useToast'
import BookCard from '@/components/books/BookCard.vue'
import BookFormModal from '@/components/books/BookFormModal.vue'
import AppPagination from '@/components/common/AppPagination.vue'
import ConfirmModal from '@/components/common/ConfirmModal.vue'

const authStore = useAuthStore()
const route = useRoute()
const toast = useToast()

const books = ref([])
const loading = ref(false)
const page = ref(1)
const totalPages = ref(1)
const search = ref('')
const sortBy = ref('title')
const sortDesc = ref(false)
let searchTimer = null

const allGenres = ref([])
const selectedGenreIds = ref([])
const matchAll = ref(true)
const showGenrePanel = ref(false)

const showForm = ref(false)
const editingBook = ref(null)
const formLoading = ref(false)
const showDelete = ref(false)
const deletingBook = ref(null)
const deleteLoading = ref(false)

async function fetchBooks() {
  loading.value = true
  try {
    const { data } = await booksApi.getAll({
      pageNumber: page.value,
      pageSize: 12,
      search: search.value || undefined,
      sortBy: sortBy.value,
      isDescending: sortDesc.value,
      genreIds: selectedGenreIds.value.length ? selectedGenreIds.value : undefined,
      genreMatchAll: matchAll.value,
    })
    books.value = data.items
    totalPages.value = data.totalPages
  } catch { toast.error('Failed to load books') }
  finally { loading.value = false }
}

async function fetchGenres() {
  try {
    const { data } = await genresApi.getAll()
    allGenres.value = data
  } catch { /* non-fatal: filter just stays empty */ }
}

function onSearch() {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(() => { page.value = 1; fetchBooks() }, 400)
}

function toggleGenre(id) {
  const i = selectedGenreIds.value.indexOf(id)
  if (i === -1) selectedGenreIds.value.push(id)
  else selectedGenreIds.value.splice(i, 1)
  page.value = 1
  fetchBooks()
}

function setMatch(all) {
  if (matchAll.value === all) return
  matchAll.value = all
  if (selectedGenreIds.value.length > 1) { page.value = 1; fetchBooks() }
}

function clearGenres() {
  if (!selectedGenreIds.value.length) return
  selectedGenreIds.value = []
  page.value = 1
  fetchBooks()
}

// Read ?genres=1,5 (or repeated ?genres=1&genres=5) into the filter.
function readGenresFromQuery() {
  const raw = route.query.genres
  if (raw == null) return []
  const parts = Array.isArray(raw) ? raw : String(raw).split(',')
  return parts.map(v => parseInt(v)).filter(n => Number.isInteger(n))
}

// Keep the filter in sync when arriving with a ?genres query (e.g. from a book
// page). Only refetch when it actually changes.
watch(() => route.query.genres, () => {
  const ids = readGenresFromQuery()
  if (JSON.stringify(ids) === JSON.stringify(selectedGenreIds.value)) return
  selectedGenreIds.value = ids
  if (ids.length) showGenrePanel.value = true
  page.value = 1
  fetchBooks()
})

function editBook(book) { editingBook.value = book; showForm.value = true }
function closeForm() { showForm.value = false; editingBook.value = null }
function confirmDelete(book) { deletingBook.value = book; showDelete.value = true }

async function handleSubmit(formData) {
  formLoading.value = true
  try {
    if (editingBook.value) {
      await booksApi.update(editingBook.value.id, formData)
      toast.success('Book updated')
    } else {
      await booksApi.create(formData)
      toast.success('Book added')
    }
    closeForm(); fetchBooks()
  } catch (e) { toast.error(e.response?.data || 'Failed to save book') }
  finally { formLoading.value = false }
}

async function handleDelete() {
  deleteLoading.value = true
  try {
    await booksApi.delete(deletingBook.value.id)
    toast.success('Book deleted')
    showDelete.value = false; deletingBook.value = null; fetchBooks()
  } catch { toast.error('Failed to delete book') }
  finally { deleteLoading.value = false }
}

onMounted(() => {
  const ids = readGenresFromQuery()
  if (ids.length) { selectedGenreIds.value = ids; showGenrePanel.value = true }
  fetchGenres()
  fetchBooks()
})
</script>

<style scoped>
.filters-bar { display: flex; gap: 12px; flex-wrap: wrap; align-items: center; }
.admin-actions {
  position: absolute; top: 8px; right: 8px;
  display: flex; gap: 4px; opacity: 0; transition: opacity var(--transition);
}
div:hover > .admin-actions { opacity: 1; }

/* Genre filter */
.genre-toggle { display: inline-flex; align-items: center; gap: 8px; }
.genre-toggle--active { border-color: var(--amber); color: var(--amber); }
.genre-count {
  display: inline-flex; align-items: center; justify-content: center;
  min-width: 18px; height: 18px; padding: 0 5px; border-radius: 9px;
  background: var(--amber); color: #1a1a1a; font-size: 0.7rem; font-weight: 700;
}
.genre-caret { font-size: 0.7rem; opacity: 0.7; }

.genre-panel {
  margin-top: 14px; padding: 16px; border: 1px solid var(--border-2);
  border-radius: var(--radius-2, 6px); background: var(--bg-2, var(--bg-3));
}
.genre-panel-head {
  display: flex; align-items: center; justify-content: space-between;
  gap: 12px; flex-wrap: wrap; margin-bottom: 12px;
}
.match-mode { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
.match-label {
  font-family: var(--font-mono); font-size: 0.66rem; text-transform: uppercase;
  letter-spacing: 0.14em; color: var(--text-3);
}
.match-hint { font-size: 0.78rem; color: var(--text-3); font-style: italic; }
.segmented { display: inline-flex; border: 1px solid var(--border-2); border-radius: 999px; overflow: hidden; }
.segmented button {
  padding: 4px 14px; background: transparent; border: none; cursor: pointer;
  color: var(--text-2); font-size: 0.8rem; font-family: var(--font-mono);
  transition: background var(--transition), color var(--transition);
}
.segmented button.active { background: var(--amber); color: #1a1a1a; font-weight: 700; }

.genre-chips { display: flex; flex-wrap: wrap; gap: 8px; }
.genre-chip {
  padding: 5px 12px; border: 1px solid var(--border-2); border-radius: 999px;
  background: transparent; color: var(--text-2); cursor: pointer;
  font-size: 0.8rem; transition: all var(--transition);
}
.genre-chip:hover { border-color: var(--amber); color: var(--amber); }
.genre-chip.selected { background: var(--amber); border-color: var(--amber); color: #1a1a1a; font-weight: 600; }
</style>