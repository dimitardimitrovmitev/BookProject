<template>
  <div v-if="book">
    <!-- Header -->
    <div class="book-hero">
      <div class="book-cover-large">
        <img v-if="!imgError && coverUrl" :src="coverUrl" :alt="book.title" @error="imgError = true" />
        <div v-else class="cover-fallback"><svg class="fallback-mark" viewBox="0 0 48 48" aria-hidden="true"><g stroke="var(--amber)" stroke-width="2.4" fill="none" stroke-linecap="square"><path d="M8 22 V8 H22" /><path d="M40 26 V40 H26" /><line x1="18" y1="24" x2="30" y2="24" /></g></svg></div>
      </div>
      <div class="book-hero-info">
        <RouterLink to="/books" class="back-link">← Back to Books</RouterLink>
        <h1>{{ book.title }}</h1>
        <p class="hero-author">by <span class="text-amber">{{ book.author }}</span></p>
        <p class="hero-desc">{{ book.description }}</p>
        <div class="hero-meta">
          <span class="badge badge-gray">{{ pubYear }}</span>
          <span class="badge badge-blue">{{ book.openLibraryId }}</span>
        </div>
        <div v-if="book.genres && book.genres.length" class="hero-genres">
          <RouterLink
            v-for="g in book.genres"
            :key="g.genreId"
            :to="{ path: '/books', query: { genres: String(g.genreId) } }"
            class="detail-genre"
            :title="`Browse ${g.name} books`"
          >{{ g.name }}</RouterLink>
        </div>
        <div class="hero-actions">
          <button v-if="!inLibrary" class="btn btn-primary" :disabled="libraryLoading" @click="addToLibrary">
            + Add to Library
          </button>
          <template v-else>
            <div class="library-status">
              <span class="badge badge-green">✓ In Library</span>
              <select v-model="statusValue" class="form-select" style="width:160px" @change="updateStatus">
                <option value="WantToRead">Want to Read</option>
                <option value="Reading">Reading</option>
                <option value="Read">Read</option>
                <option value="DNF">DNF</option>
              </select>
              <div class="inline-stars">
                <StarInput v-model="currentRating" @update:modelValue="openReviewModalWithRating" />
              </div>
              <button class="btn btn-ghost btn-sm" @click="removeFromLibrary">Remove from Library</button>
            </div>
            <button class="btn btn-secondary" @click="openReviewModal">
              {{ userReview ? 'Edit Review' : 'Write Review' }}
            </button>
          </template>
          <template v-if="authStore.isAdmin">
            <span class="action-separator">|</span>
            <button class="btn btn-ghost" @click="showEdit = true">Edit</button>
          </template>
        </div>
      </div>
    </div>

    <!-- Characters -->
    <section class="detail-section">
      <h2>Characters</h2>
      <div v-if="characters.length" class="grid-4" style="margin-top:16px">
        <CharacterCard v-for="c in characters" :key="c.characterId" :character="c" />
      </div>
      <p v-else class="text-muted" style="margin-top:12px">No characters listed for this book.</p>
    </section>

    <!-- Reviews -->
    <section class="detail-section">
      <div class="flex items-center justify-between mb-4">
        <h2>Reviews</h2>
        <div v-if="avgRating" class="flex items-center gap-2">
          <StarRating :value="avgRating" :show-value="true" />
          <span class="text-muted" style="font-size:0.85rem">({{ reviews.length }})</span>
        </div>
      </div>
      <div v-if="reviews.length" style="display:flex;flex-direction:column;gap:12px">
        <div
          v-for="r in sortedReviews"
          :key="r.bookReviewId"
          :id="r.userId === authStore.userId ? 'my-review' : null"
          class="card review-card"
          :class="{ 'is-mine': r.userId === authStore.userId }"
          @click="openExpanded(r)"
        >
          <div class="review-header">
            <RouterLink
              :to="`/users/${r.userId}`"
              class="reviewer"
              @click.stop
            >
              <span class="reviewer-avatar">{{ initialOf(r.username) }}</span>
              <div class="reviewer-meta">
                <span class="reviewer-name">
                  {{ r.username || 'Unknown reader' }}
                  <span v-if="r.userId === authStore.userId" class="you-tag">You</span>
                </span>
                <StarRating :value="r.rating" />
              </div>
            </RouterLink>
            <div class="flex gap-2" v-if="r.userId === authStore.userId" @click.stop>
              <button class="btn-icon" style="font-size:0.8rem" @click="editReview(r)">✎ Edit</button>
              <button class="btn-icon" style="font-size:0.8rem;color:var(--danger)" @click="deleteReview(r)">✕</button>
            </div>
          </div>
          <div class="review-text-fade-wrap">
            <p class="review-text-inner">{{ r.reviewText }}</p>
            <div class="text-fade-edge"></div>
          </div>
          <div class="review-footer">
            <span class="text-muted" style="font-size:0.78rem">{{ formatDate(r.createdAt) }}</span>
          </div>
          <span class="expand-hint">Click to expand</span>
        </div>
      </div>
      <div v-else class="empty-state" style="padding:40px 0">
        <div class="empty-state-icon">✍️</div>
        <h3>No reviews yet</h3>
        <p>Be the first to review this book</p>
      </div>
    </section>

    <!-- Modals -->
    <BookReviewModal :show="showReviewModal" :review="editingReview" :pending-rating="pendingRating" :loading="reviewLoading" @close="closeReview" @submit="submitReview" />
    <BookFormModal :show="showEdit" :book="book" :genres="allGenres" :loading="editLoading" @close="showEdit=false" @submit="handleEdit" />

    <!-- Expanded review popup -->
    <Teleport to="body">
      <Transition name="rv-expand">
        <div v-if="expandedReview" class="rv-overlay" @click.self="closeExpanded">
          <div class="rv-card">
            <button class="rv-close" @click="closeExpanded">✕</button>
            <div class="rv-head">
              <span class="reviewer-avatar rv-avatar-lg">{{ initialOf(expandedReview.username) }}</span>
              <div>
                <div class="rv-name">
                  {{ expandedReview.username || 'Unknown reader' }}
                  <span v-if="expandedReview.userId === authStore.userId" class="you-tag">You</span>
                </div>
                <StarRating :value="expandedReview.rating" :show-value="true" />
              </div>
            </div>
            <div class="rv-divider"></div>
            <p class="rv-text">{{ expandedReview.reviewText }}</p>
            <div class="rv-meta">
              <span class="text-muted" style="font-size:0.78rem">{{ formatDate(expandedReview.createdAt) }}</span>
            </div>
          </div>
        </div>
      </Transition>
    </Teleport>

  </div>

  <div v-else-if="notFound" class="empty-state" style="padding:80px">
    <div class="empty-state-icon">🔍</div>
    <h3>Book not found</h3>
    <RouterLink to="/books" class="btn btn-secondary" style="margin-top:16px;display:inline-flex">← Back</RouterLink>
  </div>

  <div v-else class="empty-state" style="padding:80px">
    <div class="skeleton" style="height:40px;width:300px;margin:0 auto 16px" />
    <div class="skeleton" style="height:20px;width:200px;margin:0 auto" />
  </div>
</template>

<script setup>
import { ref, computed, nextTick, onMounted, onUnmounted } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { booksApi } from '@/api/books'
import { genresApi } from '@/api/genres'
import { bookReviewsApi, charactersApi, userBooksApi } from '@/api/index'
import { useToast } from '@/composables/useToast'
import StarRating from '@/components/common/StarRating.vue'
import StarInput from '@/components/common/StarInput.vue'
import CharacterCard from '@/components/characters/CharacterCard.vue'
import BookReviewModal from '@/components/reviews/BookReviewModal.vue'
import BookFormModal from '@/components/books/BookFormModal.vue'

const route = useRoute()
const authStore = useAuthStore()
const toast = useToast()

const book = ref(null)
const notFound = ref(false)
const imgError = ref(false)
const characters = ref([])
const reviews = ref([])
const userBook = ref(null)
const libraryLoading = ref(false)
const statusValue = ref('WantToRead')

const showReviewModal = ref(false)
const editingReview = ref(null)
const pendingRating = ref(0)
const reviewLoading = ref(false)
const showEdit = ref(false)
const editLoading = ref(false)
const allGenres = ref([])

const userReview = computed(() => reviews.value.find(r => r.userId === authStore.userId) || null)
const currentRating = computed({
  get: () => userReview.value?.rating ?? 0,
  set: () => {}
})

function openReviewModal() {
  editingReview.value = userReview.value || null
  showReviewModal.value = true
}

function openReviewModalWithRating(val) {
  editingReview.value = userReview.value ? { ...userReview.value, rating: val } : null
  pendingRating.value = val
  showReviewModal.value = true
}

const coverUrl = computed(() => {
  if (imgError.value) return book.value?.coverUrl || null
  if (book.value?.openLibraryId) return `https://covers.openlibrary.org/b/olid/${book.value.openLibraryId}-L.jpg`
  return book.value?.coverUrl || null
})
const pubYear = computed(() => book.value?.publishedDate ? new Date(book.value.publishedDate).getFullYear() : '—')
const inLibrary = computed(() => !!userBook.value)
const avgRating = computed(() => {
  if (!reviews.value.length) return 0
  return reviews.value.reduce((a, b) => a + b.rating, 0) / reviews.value.length
})

const sortedReviews = computed(() => {
  const mine = reviews.value.filter(r => r.userId === authStore.userId)
  const others = reviews.value.filter(r => r.userId !== authStore.userId)
  return [...mine, ...others]
})


async function scrollToMyReview() {
  if (route.hash !== '#my-review') return
  await nextTick()
  const el = document.getElementById('my-review')
  if (el) el.scrollIntoView({ behavior: 'smooth', block: 'center' })
}

function initialOf(name) { return (name || '?').charAt(0).toUpperCase() }

const expandedReview = ref(null)
function openExpanded(r) { expandedReview.value = r }
function closeExpanded() { expandedReview.value = null }
function onKeyDown(e) { if (e.key === 'Escape') closeExpanded() }
onMounted(() => window.addEventListener('keydown', onKeyDown))
onUnmounted(() => window.removeEventListener('keydown', onKeyDown))

function formatDate(d) { return new Date(d).toLocaleDateString('en-US', { year:'numeric', month:'short', day:'numeric' }) }

async function fetchAll() {
  const id = route.params.id
  try {
    const [b, c, r] = await Promise.all([
      booksApi.getById(id),
      charactersApi.getByBook(id, { pageSize: 20 }).catch(() => ({ data: { items: [] } })),
      bookReviewsApi.getByBook(id).catch(() => ({ data: [] })),
    ])
    book.value = b.data
    characters.value = c.data.items || []
    reviews.value = Array.isArray(r.data) ? r.data : []
  } catch { notFound.value = true }

  scrollToMyReview()

  try {
    const my = await userBooksApi.getMy({ pageSize: 200 })
    const found = (my.data.items || []).find(ub => ub.bookId === parseInt(id))
    if (found) { userBook.value = found; statusValue.value = found.status }
  } catch {}
}

async function addToLibrary() {
  libraryLoading.value = true
  try {
    const { data } = await userBooksApi.add({ bookId: book.value.id })
    userBook.value = data; statusValue.value = data.status; toast.success('Added to library!')
  } catch (e) { toast.error(e.response?.data || 'Failed to add') }
  finally { libraryLoading.value = false }
}

async function updateStatus() {
  try {
    const { data } = await userBooksApi.updateStatus(book.value.id, { status: statusValue.value })
    userBook.value = data; toast.success('Status updated')
  } catch { toast.error('Failed to update status') }
}



async function removeFromLibrary() {
  try {
    await userBooksApi.remove(book.value.id)
    userBook.value = null; toast.success('Removed from library')
  } catch { toast.error('Failed to remove') }
}

function closeReview() { showReviewModal.value = false; editingReview.value = null; pendingRating.value = 0 }
function editReview(r) { editingReview.value = r; showReviewModal.value = true }

async function submitReview(formData) {
  reviewLoading.value = true
  try {
    if (editingReview.value?.bookReviewId) {
      await bookReviewsApi.update(editingReview.value.bookReviewId, formData)
      toast.success('Review updated')
    } else {
      await bookReviewsApi.create({ ...formData, bookId: book.value.id })
      toast.success('Review submitted!')
    }
    closeReview()
    const r = await bookReviewsApi.getByBook(book.value.id).catch(() => ({ data: [] }))
    reviews.value = Array.isArray(r.data) ? r.data : []
  } catch (e) { toast.error(e.response?.data || 'Failed to submit review') }
  finally { reviewLoading.value = false }
}

async function deleteReview(r) {
  try {
    await bookReviewsApi.delete(r.bookReviewId)
    reviews.value = reviews.value.filter(x => x.bookReviewId !== r.bookReviewId)
    toast.success('Review deleted')
  } catch { toast.error('Failed to delete review') }
}

async function handleEdit(formData) {
  editLoading.value = true
  try {
    const { data } = await booksApi.update(book.value.id, formData)
    book.value = data; showEdit.value = false; toast.success('Book updated')
  } catch { toast.error('Failed to update') }
  finally { editLoading.value = false }
}

async function fetchGenres() {
  try {
    const { data } = await genresApi.getAll()
    allGenres.value = data
  } catch { /* non-fatal */ }
}

onMounted(() => { fetchAll(); fetchGenres() })
</script>

<style scoped>
.book-hero { display: flex; gap: 40px; margin-bottom: 48px; }
.book-cover-large { flex-shrink: 0; width: 200px; border-radius: var(--radius-2); overflow: hidden; border: 1px solid var(--border); box-shadow: var(--shadow-2); }
.book-cover-large img { width: 100%; display: block; }
.cover-fallback { height: 280px; display: flex; align-items: center; justify-content: center; background: var(--bg-3); }
.cover-fallback .fallback-mark { width: 56px; height: 56px; opacity: 0.45; }
.back-link { font-size: 0.85rem; color: var(--text-3); text-decoration: none; display: block; margin-bottom: 12px; }
.back-link:hover { color: var(--amber); }
.hero-author { color: var(--text-2); font-style: italic; font-size: 1.05rem; margin: 8px 0; }
.hero-desc { color: var(--text-2); max-width: 600px; line-height: 1.6; margin: 12px 0; }
.hero-meta { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 12px; }
.hero-genres { display: flex; gap: 6px; flex-wrap: wrap; margin-bottom: 16px; }
.detail-genre {
  font-family: var(--font-mono); font-size: 0.66rem; text-transform: uppercase;
  letter-spacing: 0.1em; color: var(--amber);
  border: 1px solid var(--amber); border-radius: 999px; padding: 3px 10px;
  text-decoration: none; cursor: pointer; transition: background var(--transition), color var(--transition);
}
.detail-genre:hover { background: var(--amber); color: #1a1a1a; }
.hero-actions { display: flex; gap: 10px; flex-wrap: wrap; align-items: center; }
.library-status { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
.detail-section { margin-bottom: 48px; }
.detail-section h2 { margin-bottom: 4px; }
.review-card { padding: 16px; position: relative; cursor: pointer; transition: border-color var(--transition), box-shadow var(--transition); }
.review-card:hover { border-color: var(--amber); box-shadow: 0 0 0 1px var(--amber-dim, var(--border)); }
.review-card.is-mine { border-color: var(--amber); box-shadow: inset 3px 0 0 var(--amber); }
.review-card.is-mine:hover { box-shadow: inset 3px 0 0 var(--amber), 0 0 0 1px var(--amber-dim, var(--border)); }
.review-header { display: flex; align-items: flex-start; justify-content: space-between; gap: 12px; }

/* Reviewer identity */
.reviewer { display: flex; align-items: center; gap: 10px; text-decoration: none; color: inherit; }
.reviewer-avatar {
  flex-shrink: 0; width: 34px; height: 34px; border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  background: var(--amber-dim, rgba(200,146,58,0.15)); color: var(--amber-2, var(--amber));
  font-family: var(--font-display); font-weight: 700; font-size: 0.95rem;
  border: 1px solid rgba(200,146,58,0.3);
}
.reviewer-meta { display: flex; flex-direction: column; gap: 3px; }
.reviewer-name { font-family: var(--font-display); font-weight: 700; font-size: 0.92rem; color: var(--text); display: flex; align-items: center; gap: 6px; }
.reviewer:hover .reviewer-name { color: var(--amber); }
.you-tag {
  font-family: var(--font-mono); font-size: 0.58rem; text-transform: uppercase; letter-spacing: 0.08em;
  color: var(--amber); border: 1px solid var(--amber); border-radius: 999px; padding: 1px 6px;
}

.review-text-fade-wrap { position: relative; overflow: hidden; max-height: 108px; margin-top: 10px; }
.review-text-inner { color: var(--text); line-height: 1.6; word-break: break-word; }
.text-fade-edge { position: absolute; left: 0; right: 0; bottom: 0; height: 48px; background: linear-gradient(to bottom, transparent, var(--bg-2)); pointer-events: none; }
.review-footer { display: flex; align-items: center; justify-content: space-between; padding-top: 8px; }
.expand-hint { position: absolute; bottom: 10px; right: 14px; font-size: 0.7rem; color: var(--text-3); font-style: italic; opacity: 0; transition: opacity var(--transition); pointer-events: none; }
.review-card:hover .expand-hint { opacity: 1; }

.rv-overlay { position: fixed; inset: 0; background: rgba(0,0,0,0.75); display: flex; align-items: center; justify-content: center; padding: 24px; z-index: 200; }
.rv-card { position: relative; width: min(560px, 100%); max-height: 80vh; overflow-y: auto; background: var(--bg-2); border: 1px solid var(--border); border-radius: var(--radius-2); box-shadow: var(--shadow-2); padding: 26px; }
.rv-close { position: absolute; top: 12px; right: 12px; background: none; border: none; color: var(--text-3); font-size: 1.1rem; cursor: pointer; }
.rv-close:hover { color: var(--text); }
.rv-head { display: flex; align-items: center; gap: 12px; }
.rv-avatar-lg { width: 44px; height: 44px; font-size: 1.2rem; }
.rv-name { font-family: var(--font-display); font-weight: 700; font-size: 1.05rem; color: var(--text); display: flex; align-items: center; gap: 8px; margin-bottom: 4px; }
.rv-divider { height: 1px; background: var(--border); margin: 18px 0; }
.rv-text { color: var(--text); line-height: 1.7; white-space: pre-wrap; word-break: break-word; }
.rv-meta { margin-top: 16px; }
.rv-expand-enter-active, .rv-expand-leave-active { transition: opacity 0.18s ease; }
.rv-expand-enter-from, .rv-expand-leave-to { opacity: 0; }
.inline-stars { display: flex; align-items: center; }
.action-separator { color: var(--border); font-size: 1.2rem; margin: 0 2px; user-select: none; }
@media (max-width: 700px) { .book-hero { flex-direction: column; } .book-cover-large { width: 140px; } }
</style>