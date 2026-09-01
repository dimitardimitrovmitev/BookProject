<template>
  <div>
    <div class="page-header">
      <div class="page-header-left">
        <h1>My Scenes</h1>
        <p>AI-generated scenes from the worlds of your books</p>
      </div>
      <div class="page-actions">
        <button class="btn btn-primary" @click="openGenerate">✨ New Scene</button>
      </div>
    </div>

    <!-- Loading skeletons -->
    <div v-if="loading" class="scene-gallery" style="margin-top:24px">
      <div v-for="i in 6" :key="i" class="skeleton" style="height:320px;border-radius:16px" />
    </div>

    <!-- Gallery of generated scenes (each scene IS its image) -->
    <div v-else-if="scenes.length" class="scene-gallery" style="margin-top:24px">
      <figure v-for="scene in scenes" :key="scene.imageGenerationId" class="scene-tile">
        <img
          :src="resolveMediaUrl(scene.imageUrl)"
          :alt="scene.sceneTitle || 'Scene'"
          class="scene-tile-img"
          @click="openLightbox(scene)"
        />
        <button class="scene-tile-delete" title="Delete scene" @click.stop="confirmDelete(scene)">✕</button>
        <figcaption class="scene-tile-caption">
          <div class="scene-tile-title">{{ scene.sceneTitle || scene.prompt }}</div>
          <div class="scene-tile-meta">
            <span v-if="scene.characters?.length" class="badge badge-amber">
              🎭 {{ scene.characters[0].name }}
            </span>
            <span class="text-muted" style="font-size:0.76rem">{{ formatDate(scene.generatedAt) }}</span>
          </div>
        </figcaption>
      </figure>
    </div>

    <!-- Empty state -->
    <div v-else class="empty-state">
      <div class="empty-state-icon">🎨</div>
      <h3>No scenes yet</h3>
      <p>Describe a place or moment from a book and generate it as an image</p>
      <button class="btn btn-primary" style="margin-top:12px" @click="openGenerate">✨ Generate your first scene</button>
    </div>

    <!-- One-step generate modal -->
    <Teleport to="body">
      <div v-if="showGenerate" class="modal-overlay" @click.self="closeGenerate">
        <div class="modal">
          <div class="modal-header">
            <h3>Generate a Scene</h3>
            <button class="btn-icon" @click="closeGenerate">✕</button>
          </div>

          <div style="display:flex;flex-direction:column;gap:14px">
            <div class="form-group">
              <label class="form-label">Title <span class="text-muted">(optional)</span></label>
              <input v-model="form.title" class="form-input" placeholder="e.g. The Shattered Plains" maxlength="200" :disabled="generating" />
            </div>

            <div class="form-group">
              <label class="form-label">Describe the scene *</label>
              <textarea
                v-model="form.prompt"
                class="form-textarea"
                placeholder="e.g. The Shattered Plains from the Stormlight Archive at dawn"
                style="min-height:110px"
                :disabled="generating"
              />
              <span v-if="error" class="form-error">{{ error }}</span>
            </div>

            <!-- Book-context enhancement (Gemini) -->
            <div class="form-group">
              <label class="char-toggle" :class="{ 'is-disabled': generating }">
                <input type="checkbox" v-model="enhanceBookContext" :disabled="generating" style="accent-color:var(--amber)" />
                <span>✨ Enhance with book context (AI)</span>
              </label>
              <span class="form-hint">
                Uses AI book knowledge to turn a place like "the Shattered Plains" into a detailed,
                lore-accurate description before rendering.
              </span>
            </div>

            <!-- Optional: include ONE character from your portraits -->
            <div class="form-group">
              <label class="char-toggle" :class="{ 'is-disabled': generating }">
                <input type="checkbox" v-model="includeCharacter" :disabled="generating" style="accent-color:var(--amber)" />
                <span>Include a character in the scene?</span>
              </label>
              <span class="form-hint">
                Pick one character you've generated a portrait for — their look is carried into the scene.
              </span>

              <div v-if="includeCharacter" style="margin-top:10px">
                <div v-if="portraitsLoading" class="char-picker-empty">Loading your portraits…</div>

                <div v-else-if="myPortraits.length" class="char-picker">
                  <label v-for="p in myPortraits" :key="p.characterId" class="char-option">
                    <input type="radio" name="scene-character" :value="p.characterId" v-model="selectedCharacterId" :disabled="generating" style="accent-color:var(--amber)" />
                    <img v-if="p.imageUrl" :src="resolveMediaUrl(p.imageUrl)" alt="" class="char-option-thumb" />
                    <span class="char-option-name">{{ p.characterName }}</span>
                    <span v-if="p.bookTitle" class="char-option-book">{{ p.bookTitle }}</span>
                  </label>
                </div>

                <div v-else class="char-picker-empty">
                  You haven't generated any character portraits yet. Generate one from a
                  character's page first, then it will show up here.
                </div>
              </div>
            </div>

            <!-- Rendering indicator -->
            <div v-if="generating" class="generating-note">
              <span class="spinner" /> Rendering your scene — this can take a moment on the first run…
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" @click="closeGenerate" :disabled="generating">Cancel</button>
            <button class="btn btn-primary" :disabled="generating" @click="handleGenerate">
              {{ generating ? 'Generating…' : 'Generate Scene' }}
            </button>
          </div>
        </div>
      </div>
    </Teleport>

    <!-- Full-size lightbox -->
    <Teleport to="body">
      <div v-if="lightboxScene" class="lightbox-overlay" @click.self="closeLightbox">
        <button class="lightbox-close" title="Close" @click="closeLightbox">✕</button>
        <figure class="lightbox-figure">
          <img :src="resolveMediaUrl(lightboxScene.imageUrl)" :alt="lightboxScene.sceneTitle || 'Scene'" class="lightbox-img" />
          <figcaption class="lightbox-caption">
            <span class="lightbox-title">{{ lightboxScene.sceneTitle || lightboxScene.prompt }}</span>
            <span v-if="lightboxScene.characters?.length" class="badge badge-amber">🎭 {{ lightboxScene.characters[0].name }}</span>
          </figcaption>
        </figure>
      </div>
    </Teleport>

    <ConfirmModal :show="showDelete" title="Delete Scene" :message="`Delete this scene?`" :loading="deleteLoading" @confirm="handleDelete" @cancel="showDelete=false" />
  </div>
</template>

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'
import { imageGenApi, scenesApi, portraitsApi } from '@/api/index'
import { resolveMediaUrl } from '@/api/client'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import ConfirmModal from '@/components/common/ConfirmModal.vue'

const auth = useAuthStore()
const toast = useToast()

// Each "scene" is a generated image (ImageGenerationReadDTO).
const scenes = ref([])
const loading = ref(false)

// The current user's portraits — source for the single-character picker.
const myPortraits = ref([])
const portraitsLoading = ref(false)

// Generate modal
const showGenerate = ref(false)
const form = ref({ title: '', prompt: '' })
const error = ref('')
const generating = ref(false)
const includeCharacter = ref(false)
const selectedCharacterId = ref(null)
const enhanceBookContext = ref(false)

// Lightbox
const lightboxScene = ref(null)

// Delete
const showDelete = ref(false)
const deletingScene = ref(null)
const deleteLoading = ref(false)

function formatDate(d) { return new Date(d).toLocaleDateString('en-US', { month:'short', day:'numeric', year:'numeric' }) }

// --- Lightbox ---------------------------------------------------------------
function openLightbox(scene) { lightboxScene.value = scene }
function closeLightbox() { lightboxScene.value = null }
function onKeydown(e) { if (e.key === 'Escape') closeLightbox() }

async function fetchScenes() {
  loading.value = true
  try {
    const { data } = await imageGenApi.getMy()
    scenes.value = Array.isArray(data) ? data : (data.items || [])
  } catch (e) {
    if (e.response?.status === 404) scenes.value = []
    else toast.error(e.response?.data?.message || 'Failed to load scenes')
  } finally { loading.value = false }
}

async function fetchMyPortraits() {
  if (!auth.userId) return
  portraitsLoading.value = true
  try {
    const { data } = await portraitsApi.gallery({ userId: auth.userId, pageSize: 500 })
    myPortraits.value = data.items || []
  } catch { myPortraits.value = [] }
  finally { portraitsLoading.value = false }
}

function openGenerate() {
  form.value = { title: '', prompt: '' }
  error.value = ''
  includeCharacter.value = false
  selectedCharacterId.value = null
  enhanceBookContext.value = false
  showGenerate.value = true
}

function closeGenerate() {
  if (generating.value) return
  showGenerate.value = false
}

async function handleGenerate() {
  if (!form.value.prompt?.trim()) { error.value = 'Please describe the scene'; return }
  error.value = ''
  generating.value = true

  // At most ONE character, only when opted in.
  const characterId = includeCharacter.value ? (selectedCharacterId.value ?? null) : null

  try {
    const { data } = await imageGenApi.generateScene({
      title: form.value.title?.trim() || null,
      prompt: form.value.prompt.trim(),
      characterId,
      enhanceWithBookContext: enhanceBookContext.value,
    })
    // Newest first — prepend to the gallery.
    scenes.value = [data, ...scenes.value]
    toast.success('Scene generated')
    showGenerate.value = false
  } catch (e) {
    const d = e.response?.data
    error.value = typeof d === 'string' ? d : d?.message || 'Failed to generate. Is ComfyUI running on port 8188?'
  } finally { generating.value = false }
}

function confirmDelete(scene) { deletingScene.value = scene; showDelete.value = true }

async function handleDelete() {
  deleteLoading.value = true
  const scene = deletingScene.value
  try {
    // A scene owns its image — deleting the scene cascades to the image.
    await scenesApi.delete(scene.sceneId)
    scenes.value = scenes.value.filter(s => s.imageGenerationId !== scene.imageGenerationId)
    if (lightboxScene.value?.imageGenerationId === scene.imageGenerationId) closeLightbox()
    toast.success('Scene deleted')
    showDelete.value = false; deletingScene.value = null
  } catch { toast.error('Failed to delete') }
  finally { deleteLoading.value = false }
}

onMounted(() => {
  fetchScenes(); fetchMyPortraits()
  window.addEventListener('keydown', onKeydown)
})
onUnmounted(() => {
  window.removeEventListener('keydown', onKeydown)
})
</script>

<style scoped>
.scene-gallery {
  display:grid;
  grid-template-columns:repeat(auto-fill, minmax(300px, 1fr));
  gap:20px;
}
.scene-tile {
  position:relative;
  margin:0;
  border-radius:16px;
  overflow:hidden;
  border:1px solid var(--border);
  background:var(--bg-3);
  box-shadow:0 2px 10px rgba(0,0,0,0.08);
}
.scene-tile-img {
  display:block;
  width:100%;
  height:340px;
  object-fit:cover;
  cursor:zoom-in;
  transition:transform 0.25s ease;
}
.scene-tile:hover .scene-tile-img { transform:scale(1.03); }
.scene-tile-delete {
  position:absolute;
  top:10px;
  right:10px;
  width:32px;height:32px;
  border:none;border-radius:50%;
  background:rgba(0,0,0,0.55);
  color:#fff;cursor:pointer;
  font-size:0.9rem;line-height:1;
  display:flex;align-items:center;justify-content:center;
  transition:background 0.15s;
  z-index:2;
}
.scene-tile-delete:hover { background:var(--danger, #d33); }
.scene-tile-caption {
  position:absolute;
  left:0;right:0;bottom:0;
  padding:14px 14px 12px;
  background:linear-gradient(to top, rgba(0,0,0,0.82), rgba(0,0,0,0.0));
  color:#fff;
  pointer-events:none;
}
.scene-tile-title {
  font-family:var(--font-display);
  font-size:1rem;
  font-weight:600;
  line-height:1.25;
  margin-bottom:8px;
  display:-webkit-box;
  -webkit-line-clamp:2;
  -webkit-box-orient:vertical;
  overflow:hidden;
}
.scene-tile-meta { display:flex;align-items:center;justify-content:space-between;gap:8px; }
.scene-tile-meta .text-muted { color:rgba(255,255,255,0.8) !important; }
.badge-amber { background:var(--amber, #e0a800);color:#1a1a1a;font-size:0.74rem;padding:2px 8px;border-radius:999px;font-weight:600; }

.char-toggle { display:flex;align-items:center;gap:10px;cursor:pointer;color:var(--text-2);font-weight:600; }
.char-toggle.is-disabled { opacity:0.6;cursor:not-allowed; }
.char-picker { margin-top:8px;max-height:240px;overflow-y:auto;border:1px solid var(--border);border-radius:var(--radius);background:var(--bg-3); }
.char-option { display:flex;align-items:center;gap:10px;padding:8px 12px;cursor:pointer;border-bottom:1px solid var(--border); }
.char-option:last-child { border-bottom:none; }
.char-option:hover { background:var(--bg-2); }
.char-option-thumb { width:30px;height:30px;border-radius:6px;object-fit:cover;border:1px solid var(--border); }
.char-option-name { color:var(--text-2); }
.char-option-book { margin-left:auto;font-size:0.78rem;color:var(--text-3);font-style:italic; }
.char-picker-empty { margin-top:8px;padding:16px;text-align:center;color:var(--text-3);font-size:0.85rem;border:1px dashed var(--border);border-radius:var(--radius); }

.generating-note { display:flex;align-items:center;gap:10px;color:var(--text-3);font-size:0.85rem; }
.spinner { width:16px;height:16px;border:2px solid var(--border);border-top-color:var(--amber, #e0a800);border-radius:50%;animation:spin 0.8s linear infinite;display:inline-block; }
@keyframes spin { to { transform:rotate(360deg); } }

/* Lightbox */
.lightbox-overlay {
  position:fixed;inset:0;z-index:1000;
  background:rgba(0,0,0,0.9);
  display:flex;align-items:center;justify-content:center;
  padding:24px;
}
.lightbox-close {
  position:absolute;top:18px;right:22px;
  width:42px;height:42px;border:none;border-radius:50%;
  background:rgba(255,255,255,0.12);color:#fff;
  font-size:1.1rem;cursor:pointer;
  display:flex;align-items:center;justify-content:center;
  transition:background 0.15s;
}
.lightbox-close:hover { background:rgba(255,255,255,0.25); }
.lightbox-figure { margin:0;display:flex;flex-direction:column;align-items:center;gap:14px;max-width:96vw;max-height:96vh; }
.lightbox-img { max-width:96vw;max-height:86vh;object-fit:contain;border-radius:10px;box-shadow:0 10px 40px rgba(0,0,0,0.5); }
.lightbox-caption { display:flex;align-items:center;gap:12px;flex-wrap:wrap;justify-content:center;color:#fff; }
.lightbox-title { font-family:var(--font-display);font-size:1.05rem;font-weight:600;text-align:center; }
</style>
