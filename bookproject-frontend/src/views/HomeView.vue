<template>
  <div ref="root" class="home">

    <!-- ─── FEATURED HERO ─── -->
    <section class="hero reveal">
      <div class="hero-text">
        <span class="kicker kicker--amber">Featured · No. {{ issueNo }}</span>

        <template v-if="featured">
          <h1 class="hero-title display">{{ featured.title }}</h1>
          <p class="hero-author">by <span class="serif-italic">{{ featured.author }}</span></p>
          <p v-if="featured.description" class="hero-lead dropcap">{{ leadText }}</p>
          <p v-else class="hero-lead">A quiet entry in the collection, still waiting for its first reader to leave a mark.</p>

          <div class="hero-meta">
            <span class="badge badge-gray">{{ heroYear }}</span>
            <span v-if="featured.averageRating" class="hero-rating">
              <StarRating :value="featured.averageRating" :show-value="true" />
              <span class="hero-rating-count">{{ featured.reviewCount }} {{ featured.reviewCount === 1 ? 'review' : 'reviews' }}</span>
            </span>
            <span v-else class="meta-mono">Awaiting first review</span>
          </div>

          <div class="hero-actions">
            <RouterLink :to="`/books/${featured.id}`" class="btn btn-primary">Read the entry →</RouterLink>
            <RouterLink to="/books" class="btn btn-secondary">Browse the shelves</RouterLink>
          </div>
        </template>

        <template v-else-if="loading">
          <div class="skeleton" style="height:64px;width:80%;margin:14px 0" />
          <div class="skeleton" style="height:20px;width:40%;margin-bottom:20px" />
          <div class="skeleton" style="height:96px;width:100%" />
        </template>

        <template v-else>
          <h1 class="hero-title display">A shelf, quietly waiting.</h1>
          <p class="hero-lead">No books have been catalogued yet. Add the first title and this page begins to fill.</p>
          <div class="hero-actions"><RouterLink to="/books" class="btn btn-primary">Go to the collection →</RouterLink></div>
        </template>
      </div>

      <RouterLink v-if="featured" :to="`/books/${featured.id}`" class="hero-cover">
        <img v-if="heroCover" :src="heroCover" :alt="featured.title" @error="heroImgError = true" />
        <div v-else class="hero-cover-fallback">
          <span class="serif-italic">{{ featured.title }}</span>
        </div>
        <span class="hero-cover-caption meta-mono">The Featured Title</span>
      </RouterLink>
      <div v-else-if="loading" class="hero-cover skeleton" style="aspect-ratio:2/3" />
    </section>

    <!-- ─── STATS TICKER (full-bleed rule band) ─── -->
    <section class="ticker full-bleed reveal">
      <div class="ticker-inner">
        <span class="ticker-item"><strong>{{ stat(totalBooks) }}</strong> titles catalogued</span>
        <span class="ticker-sep">❧</span>
        <span class="ticker-item"><strong>{{ stat(totalCharacters) }}</strong> characters drawn</span>
        <span class="ticker-sep">❧</span>
        <span class="ticker-item"><strong>{{ stat(totalPortraits) }}</strong> portraits from the studio</span>
        <span class="ticker-sep">❧</span>
        <span class="ticker-item">Bound &amp; kept since MMXXVI</span>
      </div>
    </section>

    <!-- ─── THE SHELF (horizontal cover rail) ─── -->
    <section v-if="shelf.length" class="block reveal">
      <header class="block-head">
        <div>
          <span class="kicker">Newly shelved</span>
          <h2>On the shelf</h2>
        </div>
        <RouterLink to="/books" class="block-link">All titles →</RouterLink>
      </header>
      <div class="rail">
        <RouterLink v-for="b in shelf" :key="b.id" :to="`/books/${b.id}`" class="rail-item">
          <div class="rail-cover">
            <img v-if="coverFor(b)" :src="coverFor(b)" :alt="b.title" @error="markError(b.id)" />
            <div v-else class="rail-cover-fallback"><span class="serif-italic">{{ b.title }}</span></div>
          </div>
          <span class="rail-title">{{ b.title }}</span>
          <span class="rail-author">{{ b.author }}</span>
        </RouterLink>
      </div>
    </section>

    <!-- ─── MOST RATED (editorial numbered list, no cards) ─── -->
    <section v-if="topRated.length" class="block reveal">
      <header class="block-head">
        <div>
          <span class="kicker kicker--rubric">By the readers</span>
          <h2>Most rated</h2>
        </div>
        <span class="block-note serif-italic">a running tally of the well-thumbed</span>
      </header>

      <ol class="ranklist">
        <li v-for="(b, i) in topRated" :key="b.id" class="rank">
          <span class="index-num rank-num">{{ String(i + 1).padStart(2, '0') }}</span>
          <RouterLink :to="`/books/${b.id}`" class="rank-body">
            <span class="rank-title">{{ b.title }}</span>
            <span class="rank-author serif-italic">{{ b.author }}</span>
          </RouterLink>
          <span class="rank-rating">
            <StarRating :value="b.averageRating" />
            <span class="rank-score">{{ b.averageRating.toFixed(1) }}</span>
            <span class="rank-count meta-mono">({{ b.reviewCount }})</span>
          </span>
        </li>
      </ol>
    </section>

    <!-- ─── FROM THE STUDIO (ambient infinite marquee of community portraits) ─── -->
    <section v-if="portraits.length" class="studio full-bleed reveal">
      <div class="studio-inner">
        <header class="block-head">
          <div>
            <span class="kicker kicker--amber">From the studio</span>
            <h2>Faces, imagined</h2>
          </div>
          <RouterLink to="/explore" class="block-link">Enter the gallery →</RouterLink>
        </header>
      </div>

      <!-- Decorative, non-interactive drifting rows -->
      <div class="marquee" aria-hidden="true">
        <div
          v-for="(row, r) in marqueeRows"
          :key="r"
          class="marquee-row"
          :class="r % 2 === 0 ? 'marquee-row--left' : 'marquee-row--right'"
        >
          <div class="marquee-track">
            <div v-for="(p, i) in [...row, ...row]" :key="r + '-' + i" class="studio-item">
              <img :src="resolveMediaUrl(p.imageUrl)" :alt="p.characterName" loading="lazy" />
              <div class="studio-caption">
                <span class="studio-name">{{ p.characterName }}</span>
                <span v-if="p.bookTitle" class="studio-book serif-italic">{{ p.bookTitle }}</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- ─── CLOSER ─── -->
    <div class="fleuron reveal">❦</div>
    <section class="closer reveal">
      <p class="closer-quote quote-line">“A room without books is like a body without a soul.”</p>
      <RouterLink to="/my-library" class="btn btn-secondary">Open my library</RouterLink>
    </section>

  </div>
</template>

<script setup>
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { booksApi } from '@/api/books'
import { portraitsApi, charactersApi } from '@/api/index'
import { resolveMediaUrl } from '@/api/client'
import StarRating from '@/components/common/StarRating.vue'

const loading = ref(true)
const books = ref([])
const portraits = ref([])
const totalBooks = ref(0)
const totalCharacters = ref(0)
const totalPortraits = ref(0)

// Pull the real total off a paginated response, whatever the field is named.
function totalFrom(data, fallback = 0) {
  return data?.totalCount ?? data?.totalItems ?? data?.total ?? fallback
}
const coverErrors = ref({})
const heroImgError = ref(false)
const root = ref(null)

const issueNo = computed(() => {
  const now = new Date()
  const start = new Date(now.getFullYear(), 0, 0)
  return String(Math.floor((now - start) / 86400000)).padStart(3, '0')
})

// Featured = a rotating pick from the best-loved titles (so it varies each visit),
// preferring ones that have a cover. Falls back to any book if nothing is rated yet.
const featured = ref(null)
function pickFeatured(list) {
  if (!list.length) return null
  const rated = [...list].filter(b => b.averageRating > 0).sort((a, b) => b.averageRating - a.averageRating)
  const base = rated.length ? rated.slice(0, 10) : list
  const withCover = base.filter(b => b.openLibraryId || b.coverUrl)
  const pool = withCover.length ? withCover : base
  return pool[Math.floor(Math.random() * pool.length)]
}

const heroCover = computed(() => {
  const b = featured.value
  if (!b || heroImgError.value) return b?.coverUrl || null
  if (b.openLibraryId) return `https://covers.openlibrary.org/b/olid/${b.openLibraryId}-L.jpg`
  return b.coverUrl || null
})
const heroYear = computed(() => featured.value?.publishedDate ? new Date(featured.value.publishedDate).getFullYear() : '—')
const leadText = computed(() => {
  const d = featured.value?.description || ''
  return d.length > 320 ? d.slice(0, 317).trimEnd() + '…' : d
})

const shelf = computed(() => books.value.slice(0, 14))

// Single drifting row of the recent portraits.
const marqueeRows = computed(() => portraits.value.length ? [portraits.value] : [])
const topRated = computed(() =>
  books.value.filter(b => b.averageRating > 0)
    .sort((a, b) => b.averageRating - a.averageRating || b.reviewCount - a.reviewCount)
    .slice(0, 6)
)

function coverFor(b) {
  if (coverErrors.value[b.id]) return b.coverUrl || null
  if (b.openLibraryId) return `https://covers.openlibrary.org/b/olid/${b.openLibraryId}-M.jpg`
  return b.coverUrl || null
}
function markError(id) { coverErrors.value[id] = true }
function stat(n) { return (n ?? 0).toLocaleString('en-US') }

async function load() {
  loading.value = true
  try {
    const { data } = await booksApi.getAll({ pageNumber: 1, pageSize: 40, sortBy: 'title', isDescending: false })
    books.value = data.items || []
    featured.value = pickFeatured(books.value)
    // this call pulls 40 items, so use the response's real total (fallback: what we loaded)
    totalBooks.value = totalFrom(data, books.value.length)
  } catch { books.value = [] }

  try {
    // 20 most recent portrait generations for the ambient marquee
    const { data } = await portraitsApi.gallery({ pageSize: 20, sortBy: 'createdAt', isDescending: true })
    portraits.value = data.items || []
    totalPortraits.value = totalFrom(data, portraits.value.length)
  } catch { portraits.value = [] }

  try {
    // pageSize 1 → totalPages equals the true count when there's no explicit total field
    const { data } = await charactersApi.getAll({ pageNumber: 1, pageSize: 1 })
    totalCharacters.value = totalFrom(data) || data.totalPages || 0
  } catch { totalCharacters.value = 0 }

  loading.value = false
}

// ── Scroll reveal (subtle, respects reduced-motion) ──
let observer = null
function setupReveal() {
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  const els = root.value ? root.value.querySelectorAll('.reveal') : []
  if (reduce || !('IntersectionObserver' in window)) {
    els.forEach(el => el.classList.add('is-visible'))
    return
  }
  observer = new IntersectionObserver((entries) => {
    entries.forEach(e => { if (e.isIntersecting) { e.target.classList.add('is-visible'); observer.unobserve(e.target) } })
  }, { threshold: 0.12, rootMargin: '0px 0px -8% 0px' })
  els.forEach(el => observer.observe(el))
}

onMounted(async () => {
  setupReveal()
  await load()
  // re-scan for sections that mounted after data arrived
  requestAnimationFrame(setupReveal)
})
onBeforeUnmount(() => observer && observer.disconnect())
</script>

<style scoped>
.home { padding-bottom: 8px; }

/* ── Scroll reveal ── */
.reveal { opacity: 0; transform: translateY(22px); transition: opacity 0.7s cubic-bezier(.2,.6,.2,1), transform 0.7s cubic-bezier(.2,.6,.2,1); }
.reveal.is-visible { opacity: 1; transform: none; }

/* ── Hero ── */
.hero {
  display: grid;
  grid-template-columns: 1.5fr 0.9fr;
  gap: 56px;
  align-items: end;
  padding: 24px 0 44px;
  border-bottom: 1px solid var(--rule);
}
.hero-title { font-size: clamp(2.8rem, 6vw, 5rem); margin: 16px 0 4px; }
.hero-author { font-size: 1.3rem; color: var(--text-2); margin-bottom: 22px; }
.hero-lead { font-size: 1.15rem; line-height: 1.62; color: var(--text-2); max-width: 54ch; margin-bottom: 24px; }
.hero-meta { display: flex; align-items: center; gap: 18px; flex-wrap: wrap; margin-bottom: 26px; }
.hero-rating { display: inline-flex; align-items: center; gap: 12px; }
.hero-rating-count { font-family: var(--font-mono); font-size: 0.72rem; letter-spacing: 0.04em; color: var(--text-3); }
.hero-actions { display: flex; gap: 12px; flex-wrap: wrap; }

.hero-cover {
  position: relative;
  display: block;
  aspect-ratio: 2 / 3;
  border: 1px solid var(--border-2);
  background: var(--bg-3);
  box-shadow: var(--shadow-2);
}
.hero-cover img { width: 100%; height: 100%; object-fit: cover; display: block; }
.hero-cover-fallback { position: absolute; inset: 0; display: flex; align-items: center; justify-content: center; text-align: center; padding: 24px; color: var(--text-2); font-size: 1.2rem; }
.hero-cover-caption { position: absolute; top: 100%; right: 0; margin-top: 8px; }

/* ── Ticker band ── */
/* NB: only top/bottom margins here — full-bleed owns the left/right margins */
.ticker { border-top: 1px solid var(--border); border-bottom: 1px solid var(--border); background: var(--bg-2); margin-top: 40px; margin-bottom: 40px; }
.ticker-inner {
  max-width: var(--shell-max); margin: 0 auto; padding: 14px 40px;
  display: flex; align-items: center; gap: 18px; flex-wrap: wrap;
  font-family: var(--font-mono); font-size: 0.72rem; text-transform: uppercase; letter-spacing: 0.14em; color: var(--text-3);
}
.ticker-item strong { color: var(--amber); font-weight: 700; }
.ticker-sep { color: var(--border-2); }

/* ── Generic block ── */
.block { padding: 40px 0; }
.block-head { display: flex; align-items: flex-end; justify-content: space-between; gap: 20px; margin-bottom: 26px; padding-bottom: 14px; border-bottom: 1px solid var(--border); }
.block-head .kicker { display: flex; margin-bottom: 10px; }
.block-head h2 { font-size: clamp(1.8rem, 3vw, 2.6rem); }
.block-link { font-family: var(--font-mono); font-size: 0.7rem; text-transform: uppercase; letter-spacing: 0.14em; color: var(--text-2); white-space: nowrap; }
.block-link:hover { color: var(--amber); }
.block-note { color: var(--text-3); font-size: 1rem; }

/* ── Cover rail ── */
.rail { display: flex; gap: 24px; overflow-x: auto; padding-bottom: 14px; scrollbar-width: thin; scrollbar-color: var(--bg-4) transparent; }
.rail::-webkit-scrollbar { height: 8px; }
.rail::-webkit-scrollbar-track { background: transparent; }
.rail::-webkit-scrollbar-thumb { background: var(--bg-4); border-radius: 0; }
.rail::-webkit-scrollbar-thumb:hover { background: var(--amber-dim); }
.rail-item { flex: 0 0 148px; color: inherit; }
.rail-cover { aspect-ratio: 2/3; border: 1px solid var(--border-2); background: var(--bg-3); overflow: hidden; transition: border-color var(--transition); }
.rail-item:hover .rail-cover { border-color: var(--amber); }
.rail-cover img { width: 100%; height: 100%; object-fit: cover; display: block; }
.rail-cover-fallback { height: 100%; display: flex; align-items: center; justify-content: center; text-align: center; padding: 12px; color: var(--text-3); font-size: 0.85rem; }
.rail-title { display: block; font-family: var(--font-display); font-weight: 700; font-size: 0.9rem; margin-top: 10px; line-height: 1.2; color: var(--text); }
.rail-author { display: block; font-family: var(--font-display); font-style: italic; font-size: 0.8rem; color: var(--text-3); margin-top: 2px; }

/* ── Rank list (no cards) ── */
.ranklist { list-style: none; }
.rank { display: grid; grid-template-columns: 64px 1fr auto; align-items: center; gap: 20px; padding: 20px 4px; border-bottom: 1px solid var(--border); }
.rank:first-child { border-top: 1px solid var(--border); }
.rank-num { transition: color var(--transition); }
.rank:hover .rank-num { color: var(--amber); }
.rank-body { display: flex; flex-direction: column; gap: 3px; min-width: 0; }
.rank-title { font-family: var(--font-display); font-weight: 700; font-size: 1.35rem; color: var(--text); line-height: 1.15; letter-spacing: -0.01em; }
.rank:hover .rank-title { text-decoration: underline; text-underline-offset: 3px; text-decoration-color: var(--amber); }
.rank-author { font-size: 1rem; color: var(--text-2); }
.rank-rating { display: inline-flex; align-items: center; gap: 10px; white-space: nowrap; }
.rank-score { font-family: var(--font-display); font-weight: 700; font-size: 1.2rem; color: var(--amber); }
.rank-count { color: var(--text-3); }

/* ── Studio band ── */
.studio { background: var(--bg-2); border-top: 1px solid var(--rule); border-bottom: 1px solid var(--rule); margin-top: 44px; margin-bottom: 44px; padding-bottom: 40px; }
.studio-inner { max-width: var(--shell-max); margin: 0 auto; padding: 44px 40px 28px; }

/* Ambient infinite marquee — decorative, non-interactive */
.marquee {
  display: flex; flex-direction: column; gap: 20px;
  pointer-events: none; user-select: none;
  -webkit-mask-image: linear-gradient(to right, transparent, #000 5%, #000 95%, transparent);
          mask-image: linear-gradient(to right, transparent, #000 5%, #000 95%, transparent);
}
.marquee-row { overflow: hidden; }
.marquee-track { display: flex; width: max-content; will-change: transform; }
/* trailing margin per item (not flex-gap) so a 50% translate lands seam-perfect */
.marquee-track .studio-item { margin-right: 20px; }
.marquee-row--left  .marquee-track { animation: marquee-left  75s linear infinite; }
.marquee-row--right .marquee-track { animation: marquee-right 75s linear infinite; }
@keyframes marquee-left  { from { transform: translateX(0); }      to { transform: translateX(-50%); } }
@keyframes marquee-right { from { transform: translateX(-50%); }   to { transform: translateX(0); } }

.studio-item { position: relative; flex: 0 0 210px; aspect-ratio: 3/4; overflow: hidden; border: 1px solid var(--border); background: var(--bg-3); }
.studio-item img { width: 100%; height: 100%; object-fit: cover; display: block; filter: saturate(0.92); }
.studio-caption { position: absolute; left: 0; right: 0; bottom: 0; padding: 22px 14px 12px; background: linear-gradient(to top, rgba(10,10,12,0.92), transparent); display: flex; flex-direction: column; gap: 2px; }
.studio-name { font-family: var(--font-display); font-weight: 700; font-size: 0.92rem; color: var(--text); }
.studio-book { font-size: 0.8rem; color: var(--text-2); }

@media (prefers-reduced-motion: reduce) { .marquee-track { animation: none !important; } }

/* ── Closer ── */
.closer { text-align: center; padding: 24px 0 48px; display: flex; flex-direction: column; align-items: center; gap: 24px; }
.closer-quote { max-width: 40ch; text-align: left; }

@media (max-width: 860px) {
  .hero { grid-template-columns: 1fr; gap: 32px; }
  .hero-cover { max-width: 260px; }
  .studio-grid { grid-template-columns: repeat(2, 1fr); }
  .ticker-inner { padding: 14px 20px; }
  .studio-inner { padding: 32px 20px; }
  .rank { grid-template-columns: 44px 1fr; gap: 14px; }
  .rank-rating { grid-column: 2; margin-top: 4px; }
}
</style>
