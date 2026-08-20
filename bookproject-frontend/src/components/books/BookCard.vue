<template>
  <RouterLink :to="`/books/${book.id}`" class="book-card">
    <div class="book-cover">
      <img v-if="coverUrl" :src="coverUrl" :alt="book.title" @error="imgError = true" />
      <div v-else class="cover-placeholder">
        <span class="cover-title">{{ book.title }}</span>
        <span class="cover-author">{{ book.author }}</span>
      </div>
      <span class="cover-spine" aria-hidden="true"></span>
    </div>

    <div class="book-caption">
      <h3 class="bc-title">{{ book.title }}</h3>
      <p class="bc-author">{{ book.author }}</p>
      <div class="bc-meta">
        <span>{{ pubYear }}</span>
        <span class="bc-dot">·</span>
        <span v-if="book.averageRating" class="bc-rating">★ {{ book.averageRating.toFixed(1) }}
          <span class="bc-count">({{ book.reviewCount }})</span>
        </span>
        <span v-else class="bc-unrated">Unrated</span>
      </div>
      <div v-if="book.genres && book.genres.length" class="bc-genres">
        <span v-for="g in book.genres.slice(0, 3)" :key="g.genreId" class="bc-genre">{{ g.name }}</span>
        <span v-if="book.genres.length > 3" class="bc-genre bc-genre--more">+{{ book.genres.length - 3 }}</span>
      </div>
    </div>
  </RouterLink>
</template>

<script setup>
import { computed, ref } from 'vue'

const props = defineProps({ book: { type: Object, required: true } })
const imgError = ref(false)

const coverUrl = computed(() => {
  if (imgError.value) return null
  if (props.book.openLibraryId) return `https://covers.openlibrary.org/b/olid/${props.book.openLibraryId}-M.jpg`
  return props.book.coverUrl || null
})

const pubYear = computed(() =>
  props.book.publishedDate ? new Date(props.book.publishedDate).getFullYear() : '—'
)
</script>

<style scoped>
.book-card { display: block; color: inherit; }

.book-cover {
  position: relative;
  aspect-ratio: 2 / 3;
  background: var(--bg-3);
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
  /* square corners — a book cover is not a pill */
  border-radius: 0;
  border: 1px solid var(--border-2);
  transition: border-color var(--transition);
}
.book-cover img { width: 100%; height: 100%; object-fit: cover; display: block; }

/* A faint printed spine line at the binding edge — a small, deliberate imperfection */
.cover-spine {
  position: absolute; top: 0; bottom: 0; left: 6px; width: 1px;
  background: rgba(0,0,0,0.28);
  box-shadow: 1px 0 0 rgba(255,255,255,0.04);
  pointer-events: none;
}

.book-card:hover .book-cover { border-color: var(--amber); }

.cover-placeholder {
  display: flex; flex-direction: column; gap: 8px;
  padding: 18px 14px; text-align: center; height: 100%;
  align-items: center; justify-content: center;
}
.cover-title { font-family: var(--font-display); font-weight: 700; font-style: italic; color: var(--text-2); font-size: 0.95rem; line-height: 1.25; }
.cover-author { font-family: var(--font-mono); font-size: 0.6rem; text-transform: uppercase; letter-spacing: 0.14em; color: var(--text-3); }

.book-caption { padding: 10px 0 0; }
.bc-title {
  font-family: var(--font-display); font-weight: 700; font-size: 0.98rem; line-height: 1.2;
  color: var(--text); letter-spacing: -0.01em;
  display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;
}
.book-card:hover .bc-title { text-decoration: underline; text-decoration-color: var(--amber); text-underline-offset: 3px; }
.bc-author { font-family: var(--font-display); font-style: italic; font-size: 0.85rem; color: var(--text-2); margin-top: 2px; }
.bc-meta { display: flex; align-items: center; gap: 6px; margin-top: 6px; font-family: var(--font-mono); font-size: 0.66rem; letter-spacing: 0.04em; color: var(--text-3); }
.bc-dot { opacity: 0.5; }
.bc-rating { color: var(--amber); }
.bc-count { color: var(--text-3); }
.bc-unrated { color: var(--text-3); }
.bc-genres { display: flex; flex-wrap: wrap; gap: 4px; margin-top: 8px; }
.bc-genre {
  font-family: var(--font-mono); font-size: 0.58rem; text-transform: uppercase;
  letter-spacing: 0.08em; color: var(--text-3);
  border: 1px solid var(--border-2); border-radius: 999px; padding: 2px 7px;
  white-space: nowrap;
}
.bc-genre--more { color: var(--amber); border-color: var(--amber); }
</style>
