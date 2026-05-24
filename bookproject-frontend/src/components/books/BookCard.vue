<template>
  <div class="book-card-wrap" ref="wrapRef" @mouseenter="onEnter" @mouseleave="isHovered = false">
    <RouterLink :to="`/books/${book.id}`" class="book-card">
      <div class="book-cover">
        <img v-if="coverUrl" :src="coverUrl" :alt="book.title" @error="imgError = true" />
        <div v-else class="cover-placeholder">
          <span class="cover-icon">📖</span>
          <span class="cover-title">{{ book.title }}</span>
        </div>
      </div>
    </RouterLink>

    <Teleport to="body">
      <div
        v-if="isHovered"
        class="book-tooltip"
        :style="tooltipStyle"
      >
        <h3 class="tt-title">{{ book.title }}</h3>
        <p class="tt-author">by {{ book.author }}</p>
        <div class="tt-meta">
          <span class="badge badge-gray">{{ pubYear }}</span>
          <span v-if="book.averageRating" class="tt-rating">
            ★ {{ book.averageRating.toFixed(1) }}
            <span class="tt-review-count">({{ book.reviewCount }})</span>
          </span>
          <span v-else class="tt-no-rating">No ratings yet</span>
        </div>
        <p class="tt-desc">{{ book.description || 'No description available.' }}</p>
      </div>
    </Teleport>
  </div>
</template>

<script setup>
import { computed, ref } from 'vue'

const props = defineProps({ book: { type: Object, required: true } })
const imgError = ref(false)
const isHovered = ref(false)
const wrapRef = ref(null)
const tooltipStyle = ref({})

const TOOLTIP_WIDTH = 220
const GAP = 12

function onEnter() {
  // On mobile (touch-only), skip the tooltip entirely
  if (window.matchMedia('(hover: none)').matches) return

  const rect = wrapRef.value?.getBoundingClientRect()
  if (!rect) return

  const spaceRight = window.innerWidth - rect.right
  const goLeft = spaceRight < TOOLTIP_WIDTH + GAP

  tooltipStyle.value = {
    position: 'fixed',
    top: `${rect.top}px`,
    height: `${rect.height}px`,
    width: `${TOOLTIP_WIDTH}px`,
    ...(goLeft
      ? { right: `${window.innerWidth - rect.left + GAP}px`, left: 'auto' }
      : { left: `${rect.right + GAP}px`, right: 'auto' }),
    zIndex: 9999,
  }

  isHovered.value = true
}

const coverUrl = computed(() => {
  if (imgError.value) return props.book.coverUrl || null
  if (props.book.openLibraryId) return `https://covers.openlibrary.org/b/olid/${props.book.openLibraryId}-M.jpg`
  return props.book.coverUrl || null
})

const pubYear = computed(() =>
  props.book.publishedDate ? new Date(props.book.publishedDate).getFullYear() : '—'
)
</script>

<style scoped>
.book-card-wrap {
  position: relative;
  width: 100%;
}

.book-card {
  display: block;
  text-decoration: none;
  border-radius: var(--radius);
  overflow: hidden;
}

.book-cover {
  aspect-ratio: 2/3;
  background: var(--bg-3);
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--border);
  border-radius: var(--radius);
}

.book-cover img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.3s, filter 0.3s;
  display: block;
}

.book-card-wrap:hover .book-cover img {
  transform: scale(1.04);
  filter: brightness(0.75);
}

.cover-placeholder {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  padding: 16px;
  text-align: center;
  height: 100%;
  justify-content: center;
}
.cover-icon { font-size: 2rem; opacity: 0.4; }
.cover-title { font-family: var(--font-display); font-style: italic; color: var(--text-3); font-size: 0.8rem; }
</style>

<style>
/* Global — tooltip is teleported to body so scoped won't reach it */
.book-tooltip {
  pointer-events: none;
  background: var(--bg-2);
  border: 1px solid var(--border);
  border-radius: var(--radius-2, 10px);
  padding: 14px;
  box-shadow: 0 8px 32px rgba(0,0,0,0.5);
  display: flex;
  flex-direction: column;
  gap: 8px;
  overflow: hidden;
  animation: tt-in 0.15s ease forwards;
}

@keyframes tt-in {
  from { opacity: 0; transform: translateX(-6px); }
  to   { opacity: 1; transform: translateX(0); }
}

.book-tooltip .tt-title {
  font-family: var(--font-display);
  font-size: 0.95rem;
  color: var(--text);
  line-height: 1.3;
  flex-shrink: 0;
}
.book-tooltip .tt-author {
  font-size: 0.8rem;
  color: var(--amber);
  font-style: italic;
  flex-shrink: 0;
}
.book-tooltip .tt-meta {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  flex-shrink: 0;
}
.book-tooltip .tt-rating {
  font-size: 0.82rem;
  color: var(--amber);
  font-weight: 600;
}
.book-tooltip .tt-review-count {
  font-weight: 400;
  color: var(--text-3);
}
.book-tooltip .tt-no-rating {
  font-size: 0.78rem;
  color: var(--text-3);
}
.book-tooltip .tt-desc {
  font-size: 0.8rem;
  color: var(--text-3);
  line-height: 1.5;
  overflow: hidden;
  flex: 1;
  min-height: 0;
}
</style>