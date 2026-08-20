<template>
  <div v-if="character">
    <RouterLink to="/characters" class="back-link">← Back to Characters</RouterLink>

    <div class="char-hero">
      <div class="char-big-avatar">{{ initial }}</div>
      <div class="char-hero-info">
        <div class="flex items-center gap-3" style="flex-wrap:wrap">
          <h1>{{ character.name }}</h1>
          <span v-if="character.verified" class="badge badge-green">✓ Verified</span>
          <span v-else class="badge badge-gray">Unverified</span>
        </div>
        <p v-if="character.bookTitle" style="color:var(--text-3);margin:6px 0">
          From <RouterLink :to="`/books/${character.bookId}`" class="text-amber" style="font-style:italic">{{ character.bookTitle }}</RouterLink>
        </p>
        <p class="char-desc">{{ character.description }}</p>
        <div class="flex gap-2" style="margin-top:16px">
          <button v-if="!userHasReviewed" class="btn btn-primary" @click="showReviewModal = true">Write Character Review</button>
          <span v-else class="badge badge-gray" style="padding:8px 14px">✓ You reviewed this character</span>
          <template v-if="authStore.isAdmin">
            <button class="btn btn-ghost" @click="showEdit = true">Edit</button>
          </template>
        </div>
      </div>
    </div>

    <!-- Your portrait -->
    <section class="card portrait-panel">
      <div class="portrait-panel-preview">
        <img
          v-if="myPortrait"
          :src="resolveMediaUrl(myPortrait.imageUrl)"
          :alt="`Your portrait of ${character.name}`"
          class="portrait-panel-img"
        />
        <div v-else class="portrait-panel-empty">
          <span>🎨</span>
          <span style="font-size:0.8rem;color:var(--text-3)">No portrait yet</span>
        </div>
      </div>
      <div class="portrait-panel-controls">
        <h3 style="font-family:var(--font-display);margin-bottom:6px">Your Portrait</h3>
        <p class="text-muted" style="font-size:0.82rem;margin-bottom:10px">
          Generate a front-facing portrait of {{ character.name }}. It's reused to keep their look consistent in your scenes.
        </p>
        <label class="form-label">Appearance</label>
        <textarea
          v-model="appearanceInput"
          class="form-textarea"
          :placeholder="character.description"
          style="min-height:84px"
        />
        <span class="form-hint">Leave blank to use the character's default description.</span>
        <div class="flex gap-2" style="margin-top:12px">
          <button class="btn btn-primary" :disabled="portraitLoading" @click="generatePortrait">
            {{ portraitLoading ? 'Generating…' : (myPortrait ? 'Regenerate' : 'Generate Portrait') }}
          </button>
          <button v-if="myPortrait" class="btn btn-ghost" :disabled="portraitLoading" @click="deletePortrait">Remove</button>
        </div>
      </div>
    </section>

    <!-- Reviews -->
    <section style="margin-top:48px">
      <div class="flex items-center justify-between mb-4">
        <h2>Character Reviews</h2>
        <div v-if="avgOverall" class="flex items-center gap-2">
          <StarRating :value="avgOverall" :show-value="true" />
          <span class="text-muted" style="font-size:0.85rem">({{ reviews.length }})</span>
        </div>
      </div>

      <div v-if="reviews.length" style="display:flex;flex-direction:column;gap:12px">
        <div
          v-for="r in sortedReviews"
          :key="r.characterReviewId"
          :id="r.userId === authStore.userId ? 'my-review' : null"
          class="card review-card"
          :class="{ 'is-mine': r.userId === authStore.userId }"
          @click="openExpanded(r)"
        >
          <!-- Top-right action buttons (owner only) -->
          <div v-if="r.userId === authStore.userId" class="review-actions" @click.stop>
            <button class="btn-icon action-btn" title="Edit" @click="editReview(r)">✎</button>
            <button class="btn-icon action-btn action-btn--danger" title="Delete" @click="deleteReview(r)">✕</button>
          </div>

          <!-- Three-column layout: portrait | ratings | text -->
          <div class="review-row">

            <!-- 1. Portrait -->
            <div class="review-portrait">
              <img
                v-if="r.aiImageUrl"
                :src="resolveMediaUrl(r.aiImageUrl)"
                :alt="`Portrait for ${character.name}`"
                class="portrait-img"
              />
              <div v-else class="portrait-placeholder">
                <svg viewBox="0 0 512 768" xmlns="http://www.w3.org/2000/svg" class="placeholder-svg">
                  <rect width="512" height="768" fill="none"/>
                  <path d="M256 420 C140 420 60 490 40 768 L472 768 C452 490 372 420 256 420Z"
                    fill="rgba(200,146,58,0.08)" stroke="rgba(200,146,58,0.2)" stroke-width="4"/>
                  <circle cx="256" cy="280" r="120"
                    fill="rgba(200,146,58,0.08)" stroke="rgba(200,146,58,0.2)" stroke-width="4"/>
                  <text x="256" y="310" text-anchor="middle"
                    font-family="'Playfair Display', Georgia, serif"
                    font-size="120" font-weight="700" fill="rgba(200,146,58,0.45)">{{ initial }}</text>
                </svg>
              </div>
            </div>

            <!-- 2. Ratings (label + stars aligned, fixed label width) -->
            <div class="review-ratings">
              <div v-for="field in ratingFields" :key="field.key" class="rating-row">
                <span class="sub-label">{{ field.label }}</span>
                <StarRating :value="r[field.key]" />
              </div>
              <div class="rating-row overall-row">
                <span class="sub-label overall-label">Overall</span>
                <StarRating :value="r.overallRating" :show-value="true" class="overall-stars" />
              </div>
            </div>

            <!-- 3. Text + footer -->
            <div class="review-text-col">
              <div class="review-text-fade-wrap">
                <p class="review-text-inner">{{ r.reviewText }}</p>
                <div class="text-fade-edge"></div>
              </div>
              <div class="review-footer">
                <RouterLink :to="`/users/${r.userId}`" class="cr-reviewer" @click.stop>
                  {{ r.username || 'Unknown reader' }}
                  <span v-if="r.userId === authStore.userId" class="you-tag">You</span>
                </RouterLink>
                <span class="text-muted" style="font-size:0.75rem">{{ formatDate(r.createdAt) }}</span>
              </div>
            </div>

          </div>

          <!-- Expand hint pinned to bottom-right of the card -->
          <span class="expand-hint">Click to expand</span>
        </div>
      </div>

      <div v-else class="empty-state" style="padding:40px 0">
        <div class="empty-state-icon">✍️</div>
        <h3>No reviews yet</h3>
        <p>Be the first to review {{ character.name }}</p>
      </div>
    </section>

    <!-- ── Expanded popup ── -->
    <Teleport to="body">
      <Transition name="card-expand">
        <div v-if="expandedReview" class="expand-overlay" @click.self="closeExpanded">
          <div class="expand-card">
            <button class="expand-close" @click="closeExpanded">✕</button>

            <!-- Character name title -->
            <div class="expand-title">{{ character.name }}</div>

            <!-- Top section: portrait (left) + ratings (right) -->
            <div class="expand-top">

              <!-- Portrait with spacing and border -->
              <div class="expand-portrait-wrap">
                <img
                  v-if="expandedReview.aiImageUrl"
                  :src="resolveMediaUrl(expandedReview.aiImageUrl)"
                  :alt="`Portrait for ${character.name}`"
                  class="expand-portrait-img"
                />
                <div v-else class="expand-portrait-placeholder">
                  <svg viewBox="0 0 512 768" xmlns="http://www.w3.org/2000/svg" class="placeholder-svg">
                    <rect width="512" height="768" fill="none"/>
                    <path d="M256 420 C140 420 60 490 40 768 L472 768 C452 490 372 420 256 420Z"
                      fill="rgba(200,146,58,0.08)" stroke="rgba(200,146,58,0.2)" stroke-width="4"/>
                    <circle cx="256" cy="280" r="120"
                      fill="rgba(200,146,58,0.08)" stroke="rgba(200,146,58,0.2)" stroke-width="4"/>
                    <text x="256" y="310" text-anchor="middle"
                      font-family="'Playfair Display', Georgia, serif"
                      font-size="120" font-weight="700" fill="rgba(200,146,58,0.45)">{{ initial }}</text>
                  </svg>
                </div>
              </div>

              <!-- Ratings: 5 sub-ratings + overall, stacked to fill portrait height, aligned -->
              <div class="expand-ratings">
                <div v-for="field in ratingFields" :key="field.key" class="expand-rating-row">
                  <span class="sub-label">{{ field.label }}</span>
                  <StarRating :value="expandedReview[field.key]" class="expand-stars" />
                </div>
                <div class="expand-rating-row expand-overall-row">
                  <span class="sub-label overall-label">Overall</span>
                  <StarRating :value="expandedReview.overallRating" :show-value="true" class="expand-stars overall-stars" />
                </div>
              </div>

            </div>

            <!-- Divider -->
            <div class="expand-hdivider"></div>

            <!-- Bottom: scrollable text -->
            <div class="expand-bottom">
              <p class="expand-text">{{ expandedReview.reviewText }}</p>
              <div class="expand-meta">
                <RouterLink :to="`/users/${expandedReview.userId}`" class="cr-reviewer">
                  {{ expandedReview.username || 'Unknown reader' }}
                  <span v-if="expandedReview.userId === authStore.userId" class="you-tag">You</span>
                </RouterLink>
                <span class="text-muted" style="font-size:0.78rem">{{ formatDate(expandedReview.createdAt) }}</span>
              </div>
            </div>

          </div>
        </div>
      </Transition>
    </Teleport>

    <CharacterReviewModal :show="showReviewModal" :review="editingReview" :loading="reviewLoading" @close="closeReview" @submit="submitReview" />
    <CharacterFormModal :show="showEdit" :character="character" :books="books" :loading="editLoading" @close="showEdit=false" @submit="handleEdit" />
  </div>
</template>

<script setup>
import { ref, computed, nextTick, onMounted, onUnmounted } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { charactersApi, characterReviewsApi, portraitsApi } from '@/api/index'
import { booksApi } from '@/api/books'
import { resolveMediaUrl } from '@/api/client'
import { useToast } from '@/composables/useToast'
import StarRating from '@/components/common/StarRating.vue'
import CharacterReviewModal from '@/components/reviews/CharacterReviewModal.vue'
import CharacterFormModal from '@/components/characters/CharacterFormModal.vue'

const route = useRoute()
const authStore = useAuthStore()
const toast = useToast()

const character       = ref(null)
const reviews         = ref([])
const books           = ref([])
const showReviewModal = ref(false)
const editingReview   = ref(null)
const reviewLoading   = ref(false)
const showEdit        = ref(false)
const editLoading     = ref(false)
const expandedReview  = ref(null)

// Portrait panel state
const myPortrait      = ref(null)
const appearanceInput = ref('')
const portraitLoading = ref(false)

const ratingFields = [
  { key: 'depthComplexity',          label: 'Depth' },
  { key: 'characterDevelopment',     label: 'Development' },
  { key: 'consistencyBelievability', label: 'Consistency' },
  { key: 'impactOnStory',            label: 'Impact' },
  { key: 'memorability',             label: 'Memorability' },
]

const initial = computed(() => character.value?.name?.charAt(0)?.toUpperCase() || '?')
const avgOverall = computed(() => {
  if (!reviews.value.length) return 0
  return reviews.value.reduce((a, b) => a + b.overallRating, 0) / reviews.value.length
})
const userHasReviewed = computed(() =>
  reviews.value.some(r => r.userId === authStore.userId)
)

// The current user's own review always sits at the top of the list.
const sortedReviews = computed(() => {
  const mine = reviews.value.filter(r => r.userId === authStore.userId)
  const others = reviews.value.filter(r => r.userId !== authStore.userId)
  return [...mine, ...others]
})

// When arriving via a "#my-review" link (e.g. from My Library), centre the
// user's review in the viewport once it has rendered.
async function scrollToMyReview() {
  if (route.hash !== '#my-review') return
  await nextTick()
  const el = document.getElementById('my-review')
  if (el) el.scrollIntoView({ behavior: 'smooth', block: 'center' })
}

function formatDate(d) {
  return new Date(d).toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' })
}

function openExpanded(r) { expandedReview.value = r }
function closeExpanded()  { expandedReview.value = null }

function onKeyDown(e) { if (e.key === 'Escape') closeExpanded() }
onMounted(() => window.addEventListener('keydown', onKeyDown))
onUnmounted(() => window.removeEventListener('keydown', onKeyDown))

async function fetchAll() {
  const id = route.params.id
  try {
    const [c, r] = await Promise.all([
      charactersApi.getById(id),
      characterReviewsApi.getAll({ characterId: id, pageSize: 100 }).catch(() => ({ data: { items: [] } })),
    ])
    character.value = c.data
    reviews.value   = r.data.items || []
  } catch { toast.error('Failed to load character') }

  scrollToMyReview()

  try {
    const { data } = await booksApi.getAll({ pageSize: 200 })
    books.value = data.items
  } catch {}

  fetchMyPortrait()
}

async function fetchMyPortrait() {
  try {
    const { data } = await portraitsApi.getMine(route.params.id)
    myPortrait.value = data && data.imageUrl ? data : null
  } catch { myPortrait.value = null }
}

async function generatePortrait() {
  portraitLoading.value = true
  try {
    const { data } = await portraitsApi.generate({
      characterId: character.value.characterId,
      appearanceDescription: appearanceInput.value?.trim() || null,
    })
    myPortrait.value = data
    toast.success('Portrait generated')
    // Refresh reviews so the mirrored portrait shows on the user's review.
    const r = await characterReviewsApi.getAll({ characterId: route.params.id, pageSize: 100 }).catch(() => ({ data: { items: [] } }))
    reviews.value = r.data.items || []
  } catch (e) {
    const data = e.response?.data
    const message = typeof data === 'string' ? data : data?.message || 'Failed to generate portrait. Is the image server running?'
    toast.error(message)
  } finally { portraitLoading.value = false }
}

async function deletePortrait() {
  try {
    await portraitsApi.remove(character.value.characterId)
    myPortrait.value = null
    toast.success('Portrait removed')
  } catch { toast.error('Failed to remove portrait') }
}

function closeReview() { showReviewModal.value = false; editingReview.value = null }
function editReview(r) { editingReview.value = r; showReviewModal.value = true }

async function submitReview(formData) {
  reviewLoading.value = true
  try {
    if (editingReview.value) {
      await characterReviewsApi.update(editingReview.value.characterReviewId, formData)
      toast.success('Review updated')
    } else {
      await characterReviewsApi.create({ ...formData, characterId: character.value.characterId })
      toast.success('Review submitted!')
    }
    closeReview()
    const r = await characterReviewsApi.getAll({ characterId: route.params.id, pageSize: 100 }).catch(() => ({ data: { items: [] } }))
    reviews.value = r.data.items || []
  } catch (e) {
    const data    = e.response?.data
    const message = typeof data === 'string' ? data : data?.message || data?.title || 'Failed to submit review'
    toast.error(message)
  } finally { reviewLoading.value = false }
}

async function deleteReview(r) {
  try {
    await characterReviewsApi.delete(r.characterReviewId)
    reviews.value = reviews.value.filter(x => x.characterReviewId !== r.characterReviewId)
    toast.success('Review deleted')
  } catch { toast.error('Failed to delete') }
}

async function handleEdit(formData) {
  editLoading.value = true
  try {
    const { data } = await charactersApi.update(character.value.characterId, formData)
    character.value = data; showEdit.value = false; toast.success('Updated')
  } catch { toast.error('Failed to update') }
  finally { editLoading.value = false }
}

onMounted(fetchAll)
</script>

<style scoped>
/* ── Back link ── */
.back-link { font-size:0.85rem;color:var(--text-3);text-decoration:none;display:block;margin-bottom:20px; }
.back-link:hover { color:var(--amber); }

/* ── Hero ── */
.char-hero { display:flex;gap:32px;margin-bottom:16px;align-items:flex-start; }
.char-big-avatar { flex-shrink:0;width:80px;height:80px;border-radius:50%;background:var(--amber-dim);border:2px solid rgba(200,146,58,0.3);color:var(--amber-2);font-family:var(--font-display);font-weight:700;font-size:2rem;display:flex;align-items:center;justify-content:center; }
.char-desc { color:var(--text-2);line-height:1.65;max-width:700px;margin-top:10px; }

/* ── Portrait panel ── */
.portrait-panel { margin-top:32px; display:flex; gap:20px; align-items:flex-start; }
.portrait-panel-preview { flex-shrink:0; width:160px; height:240px; border-radius:var(--radius); overflow:hidden; border:1px solid var(--border-2); background:var(--bg-3); }
.portrait-panel-img { width:100%; height:100%; object-fit:cover; display:block; }
.portrait-panel-empty { width:100%; height:100%; display:flex; flex-direction:column; align-items:center; justify-content:center; gap:8px; }
.portrait-panel-controls { flex:1; min-width:0; }
@media (max-width:560px) { .portrait-panel { flex-direction:column; } }

/* ════════════════════════════════════════
   REVIEW CARD
════════════════════════════════════════ */
.review-card {
  padding: 14px 16px;
  /* right padding reserves space for the 2 action buttons (26px each + 5px gap + 10px margin = ~77px) */
  padding-right: 80px;
  position: relative;
  cursor: pointer;
  transition: border-color var(--transition), box-shadow var(--transition);
}
.review-card:hover {
  border-color: var(--amber);
  box-shadow: 0 0 0 1px var(--amber-dim);
}
.review-card.is-mine { border-color: var(--amber); box-shadow: inset 3px 0 0 var(--amber); }

/* Action buttons — absolute top-right */
.review-actions {
  position: absolute;
  top: 10px;
  right: 10px;
  display: flex;
  gap: 5px;
  z-index: 2;
}
.action-btn { font-size: 0.75rem; width: 26px; height: 26px; padding: 0; }
.action-btn--danger:hover { border-color: var(--danger); color: var(--danger); background: rgba(184,84,80,0.12); }

/* Three-column row */
.review-row {
  display: flex;
  gap: 14px;
  align-items: stretch;
}

/* ── 1. Portrait ── */
.review-portrait {
  flex-shrink: 0;
  width: 152px;
  height: 228px;
  border-radius: var(--radius);
  overflow: hidden;
  border: 1px solid var(--border-2);
  background: var(--bg-3);
}
.portrait-img { width:100%; height:100%; object-fit:cover; display:block; }
.portrait-placeholder { width:100%; height:100%; display:flex; align-items:center; justify-content:center; }
.placeholder-svg { width:100%; height:100%; }

/* ── 2. Ratings column ── */
.review-ratings {
  flex-shrink: 0;
  /* 72px label + 5×1rem stars (~90px) + value (~30px) + gaps = ~210px min */
  width: 210px;
  display: flex;
  flex-direction: column;
  gap: 0;
  padding-top: 2px;
  padding-right: 12px;
}
.rating-row {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 5px 0;
}
.rating-row + .rating-row {
  border-top: 1px solid rgba(255,255,255,0.04);
}
/* Fixed-width label keeps all star columns aligned */
.sub-label {
  font-size: 0.62rem;
  color: var(--text-3);
  text-transform: uppercase;
  letter-spacing: 0.06em;
  font-weight: 600;
  font-family: var(--font-body);
  white-space: nowrap;
  /* All labels same width → stars line up */
  min-width: 72px;
}
/* Overall row */
.overall-row {
  padding-top: 7px !important;
  margin-top: 7px;
  border-top: 1px solid var(--border) !important;
}
.overall-label { color: var(--amber-2); }
.overall-stars :deep(.star)       { font-size: 1.05rem; }
.overall-stars :deep(.star-value) { font-size: 0.88rem; color: var(--amber-2); font-weight: 600; }

/* ── 3. Text column ── */
.review-text-col {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  border-left: 1px solid var(--border);
  padding-left: 14px;
}

/* Fading text — taller so more content shows */
.review-text-fade-wrap {
  position: relative;
  flex: 1;
  overflow: hidden;
  /* portrait 228px minus footer 28px = 200px */
  max-height: 200px;
}
.review-text-inner {
  color: var(--text);
  font-size: 0.9rem;
  line-height: 1.6;
  word-break: break-word;
}
.text-fade-edge {
  position: absolute;
  bottom: 0;
  left: 0;
  right: 0;
  height: 56px;
  background: linear-gradient(to bottom, transparent, var(--bg-2));
  pointer-events: none;
}

/* Footer */
.review-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-top: 6px;
  flex-shrink: 0;
}
.expand-hint {
  position: absolute;
  bottom: 10px;
  right: 14px;
  font-size: 0.7rem;
  color: var(--text-3);
  font-style: italic;
  opacity: 0;
  transition: opacity var(--transition);
  pointer-events: none;
}
.review-card:hover .expand-hint { opacity: 1; }


/* ════════════════════════════════════════
   EXPANDED POPUP
════════════════════════════════════════ */
.expand-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0,0,0,0.75);
  backdrop-filter: blur(6px);
  z-index: 1100;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 24px;
}

.expand-card {
  background: var(--bg-2);
  border: 1px solid var(--border-2);
  border-radius: var(--radius-2);
  box-shadow: var(--shadow-2);
  display: flex;
  flex-direction: column;
  overflow-y: auto;
  max-width: 680px;
  width: 100%;
  max-height: 88vh;
  position: relative;
}

.expand-close {
  position: absolute;
  top: 12px;
  right: 12px;
  z-index: 10;
  width: 28px;
  height: 28px;
  border-radius: var(--radius);
  border: 1px solid var(--border-2);
  background: var(--bg-3);
  color: var(--text-2);
  cursor: pointer;
  font-size: 0.8rem;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all var(--transition);
}
.expand-close:hover { border-color: var(--danger); color: var(--danger); background: rgba(184,84,80,0.12); }

/* ── Top: portrait + ratings ── */
.expand-title {
  font-family: var(--font-display);
  font-size: 1.25rem;
  font-weight: 700;
  color: var(--text);
  padding: 18px 20px 0 20px;
  flex-shrink: 0;
  text-align: center;
}

.expand-top {
  display: flex;
  gap: 0;
  flex-shrink: 0;
}

/* Portrait: spaced from edges, bordered, rounded */
.expand-portrait-wrap {
  flex-shrink: 0;
  padding: 16px 0 16px 16px;
}
.expand-portrait-img,
.expand-portrait-placeholder {
  width: 200px;
  height: 300px; /* 2:3 */
  border-radius: var(--radius);
  border: 1px solid var(--border-2);
  object-fit: cover;
  display: block;
}
.expand-portrait-placeholder {
  background: var(--bg-3);
  display: flex;
  align-items: center;
  justify-content: center;
}
.expand-portrait-placeholder .placeholder-svg { width:100%; height:100%; }

/* Ratings: fill remaining width, stacked to match portrait height */
.expand-ratings {
  flex: 1;
  display: flex;
  flex-direction: column;
  justify-content: space-evenly;
  padding: 16px 40px 16px 24px; /* extra right so close btn doesn't overlap */
  min-width: 0;
}
.expand-rating-row {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 4px 0;
}
.expand-rating-row + .expand-rating-row {
  border-top: 1px solid rgba(255,255,255,0.04);
}
.expand-overall-row {
  margin-top: 7px;
  padding-top: 8px !important;
  border-top: 1px solid var(--border) !important;
}
/* Fixed label width for star alignment in popup */
.expand-rating-row .sub-label {
  min-width: 80px;
}
/* Slightly bigger stars in popup */
.expand-stars :deep(.star)       { font-size: 1.1rem; }
.expand-stars :deep(.star-value) { font-size: 0.9rem; color: var(--amber-2); font-weight: 600; }

/* ── Horizontal divider ── */
.expand-hdivider {
  flex-shrink: 0;
  height: 1px;
  background: var(--border);
  margin: 0 16px;
}

/* ── Bottom: text ── */
.expand-bottom {
  flex-shrink: 0;
  padding: 16px 20px 20px 16px;
  display: flex;
  flex-direction: column;
}
.expand-text {
  color: var(--text);
  font-size: 0.95rem;
  line-height: 1.72;
  white-space: pre-wrap;
  word-break: break-word;
}
.expand-meta { margin-top: 12px; flex-shrink: 0; display: flex; align-items: center; justify-content: space-between; gap: 10px; }

/* Reviewer name on character reviews */
.cr-reviewer {
  display: inline-flex; align-items: center; gap: 6px;
  font-family: var(--font-display); font-weight: 700; font-size: 0.82rem;
  color: var(--text-2); text-decoration: none;
}
.cr-reviewer:hover { color: var(--amber); }
.you-tag {
  font-family: var(--font-mono); font-size: 0.56rem; text-transform: uppercase; letter-spacing: 0.08em;
  color: var(--amber); border: 1px solid var(--amber); border-radius: 999px; padding: 1px 5px;
}

/* ── Transitions ── */
.card-expand-enter-active { animation: overlayIn 0.2s ease; }
.card-expand-leave-active { animation: overlayIn 0.16s ease reverse; }
@keyframes overlayIn {
  from { opacity: 0; }
  to   { opacity: 1; }
}
.card-expand-enter-active .expand-card {
  animation: cardSlideIn 0.26s cubic-bezier(0.22, 1, 0.36, 1);
}
.card-expand-leave-active .expand-card {
  animation: cardSlideIn 0.18s cubic-bezier(0.22, 1, 0.36, 1) reverse;
}
@keyframes cardSlideIn {
  from { transform: scale(0.94) translateY(14px); opacity: 0; }
  to   { transform: scale(1) translateY(0); opacity: 1; }
}
</style>