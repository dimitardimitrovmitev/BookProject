<template>
  <div>
    <div class="page-header">
      <div class="page-header-left">
        <h1>My Scenes</h1>
        <p>Character groupings for AI image generation</p>
      </div>
      <div class="page-actions">
        <button class="btn btn-primary" @click="showForm = true">+ New Scene</button>
      </div>
    </div>

    <div v-if="loading" class="grid-3" style="margin-top:24px">
      <div v-for="i in 6" :key="i" class="skeleton" style="height:180px;border-radius:12px" />
    </div>

    <div v-else-if="scenes.length" class="grid-3" style="margin-top:24px">
      <div v-for="scene in scenes" :key="scene.sceneId" class="card scene-card">
        <div class="scene-header">
          <h3 class="scene-title">{{ scene.title }}</h3>
          <div class="flex gap-2">
            <button class="btn-icon" @click="editScene(scene)">✎</button>
            <button class="btn-icon" @click="confirmDelete(scene)" style="color:var(--danger)">✕</button>
          </div>
        </div>
        <div class="scene-meta">
          <span class="badge badge-gray">{{ scene.characterIds?.length || 0 }} characters</span>
          <span class="text-muted" style="font-size:0.78rem">{{ formatDate(scene.createdAt) }}</span>
        </div>
        <div v-if="scene.imageUrls?.length" class="scene-images">
          <img v-for="url in scene.imageUrls" :key="url" :src="resolveMediaUrl(url)" alt="Scene" class="scene-img" />
        </div>
        <div v-else class="scene-placeholder">
          <span>🎨</span>
          <span style="font-size:0.82rem;color:var(--text-3)">No images yet</span>
        </div>
        <button class="btn btn-secondary" style="width:100%;margin-top:4px" @click="openGenerate(scene)">
          ✨ Generate Image
        </button>
      </div>
    </div>

    <div v-else class="empty-state">
      <div class="empty-state-icon">🎭</div>
      <h3>No scenes yet</h3>
      <p>Create a scene to group characters together for AI image generation</p>
    </div>

    <!-- Scene form modal -->
    <Teleport to="body">
      <div v-if="showForm" class="modal-overlay" @click.self="closeForm">
        <div class="modal">
          <div class="modal-header">
            <h3>{{ editingScene ? 'Edit Scene' : 'New Scene' }}</h3>
            <button class="btn-icon" @click="closeForm">✕</button>
          </div>
          <div style="display:flex;flex-direction:column;gap:16px">
            <div class="form-group">
              <label class="form-label">Scene Title *</label>
              <input v-model="form.title" class="form-input" placeholder="e.g. The Final Confrontation" />
              <span v-if="formError" class="form-error">{{ formError }}</span>
            </div>
            <div class="form-group">
              <label class="form-label">Characters</label>
              <input v-model="characterSearch" class="form-input" placeholder="Search characters…" />
              <div v-if="charactersLoading" class="char-picker-empty">Loading characters…</div>
              <div v-else-if="filteredCharacters.length" class="char-picker">
                <label v-for="c in filteredCharacters" :key="c.characterId" class="char-option">
                  <input type="checkbox" :value="c.characterId" v-model="selectedCharacterIds" style="accent-color:var(--amber)" />
                  <span class="char-option-name">{{ c.name }}</span>
                  <span v-if="c.bookTitle" class="char-option-book">{{ c.bookTitle }}</span>
                </label>
              </div>
              <div v-else class="char-picker-empty">No characters found</div>
              <span class="form-hint">{{ selectedCharacterIds.length }} selected</span>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" @click="closeForm">Cancel</button>
            <button class="btn btn-primary" :disabled="formLoading" @click="handleSubmit">
              {{ formLoading ? 'Saving…' : (editingScene ? 'Save' : 'Create Scene') }}
            </button>
          </div>
        </div>
      </div>
    </Teleport>

    <!-- Generate image modal -->
    <Teleport to="body">
      <div v-if="showGenerate" class="modal-overlay" @click.self="closeGenerate">
        <div class="modal">
          <div class="modal-header">
            <h3>Generate Scene Image</h3>
            <button class="btn-icon" @click="closeGenerate">✕</button>
          </div>
          <div style="display:flex;flex-direction:column;gap:14px">
            <p class="text-muted" style="font-size:0.85rem">
              Describe the scene for <strong>{{ generatingScene?.title }}</strong>. Its
              {{ generatingScene?.characterIds?.length || 0 }} character(s) are added
              automatically using the look from your portraits.
            </p>
            <div class="form-group">
              <label class="form-label">Describe your scene</label>
              <textarea
                v-model="sceneDescription"
                class="form-textarea"
                placeholder="e.g. Gandalf and Frodo having a picnic in a green meadow at sunset"
                style="min-height:110px"
              />
              <span v-if="generateError" class="form-error">{{ generateError }}</span>
            </div>
            <div v-if="lastGeneratedUrl" class="generated-preview">
              <img :src="resolveMediaUrl(lastGeneratedUrl)" alt="Generated scene" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" @click="closeGenerate">Close</button>
            <button class="btn btn-primary" :disabled="generateLoading" @click="handleGenerate">
              {{ generateLoading ? 'Generating…' : 'Generate' }}
            </button>
          </div>
        </div>
      </div>
    </Teleport>

    <ConfirmModal :show="showDelete" title="Delete Scene" :message="`Delete '${deletingScene?.title}'?`" :loading="deleteLoading" @confirm="handleDelete" @cancel="showDelete=false" />
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { scenesApi, charactersApi, imageGenApi } from '@/api/index'
import { resolveMediaUrl } from '@/api/client'
import { useToast } from '@/composables/useToast'
import ConfirmModal from '@/components/common/ConfirmModal.vue'

const toast = useToast()
const scenes = ref([])
const loading = ref(false)
const showForm = ref(false)
const editingScene = ref(null)
const form = ref({ title: '' })
const formError = ref('')
const formLoading = ref(false)
const showDelete = ref(false)
const deletingScene = ref(null)
const deleteLoading = ref(false)

// Character picker state
const allCharacters = ref([])
const charactersLoading = ref(false)
const characterSearch = ref('')
const selectedCharacterIds = ref([])

// Generate-image state
const showGenerate = ref(false)
const generatingScene = ref(null)
const sceneDescription = ref('')
const generateLoading = ref(false)
const generateError = ref('')
const lastGeneratedUrl = ref('')

const filteredCharacters = computed(() => {
  const q = characterSearch.value.trim().toLowerCase()
  if (!q) return allCharacters.value
  return allCharacters.value.filter(c =>
    c.name.toLowerCase().includes(q) ||
    (c.bookTitle && c.bookTitle.toLowerCase().includes(q))
  )
})

function formatDate(d) { return new Date(d).toLocaleDateString('en-US', { month:'short', day:'numeric', year:'numeric' }) }

function openGenerate(scene) {
  generatingScene.value = scene
  sceneDescription.value = ''
  generateError.value = ''
  lastGeneratedUrl.value = ''
  showGenerate.value = true
}

function closeGenerate() {
  showGenerate.value = false
  generatingScene.value = null
}

async function handleGenerate() {
  if (!sceneDescription.value?.trim()) { generateError.value = 'Please describe the scene'; return }
  generateError.value = ''
  generateLoading.value = true
  try {
    const { data } = await imageGenApi.generate({
      sceneId: generatingScene.value.sceneId,
      prompt: sceneDescription.value.trim(),
      characterIds: generatingScene.value.characterIds || [],
    })
    lastGeneratedUrl.value = data.url
    // Add the new image to the scene card immediately.
    const scene = scenes.value.find(s => s.sceneId === generatingScene.value.sceneId)
    if (scene) scene.imageUrls = [...(scene.imageUrls || []), data.url]
    toast.success('Image generated')
  } catch (e) {
    const data = e.response?.data
    generateError.value = typeof data === 'string' ? data : data?.message || 'Failed to generate. Is the image server running?'
  } finally { generateLoading.value = false }
}

async function fetchScenes() {
  loading.value = true
  try {
    const { data } = await scenesApi.getMy()
    scenes.value = Array.isArray(data) ? data : (data.items || [])
  } catch (e) {
    // The API returns 404 when the user has no scenes — treat as empty, not an error.
    if (e.response?.status === 404) {
      scenes.value = []
    } else {
      toast.error(e.response?.data || 'Failed to load scenes')
    }
  }
  finally { loading.value = false }
}

async function fetchCharacters() {
  charactersLoading.value = true
  try {
    const { data } = await charactersApi.getAll({ pageSize: 500 })
    allCharacters.value = data.items || []
  } catch (e) {
    toast.error('Failed to load characters')
  }
  finally { charactersLoading.value = false }
}

function editScene(s) {
  editingScene.value = s
  form.value = { title: s.title }
  selectedCharacterIds.value = [...(s.characterIds || [])]
  showForm.value = true
}

function closeForm() { showForm.value = false; editingScene.value = null; form.value = { title: '' }; selectedCharacterIds.value = []; characterSearch.value = ''; formError.value = '' }

async function handleSubmit() {
  if (!form.value.title?.trim()) { formError.value = 'Title is required'; return }
  formError.value = ''
  const characterIds = [...selectedCharacterIds.value]
  formLoading.value = true
  try {
    if (editingScene.value) {
      await scenesApi.update(editingScene.value.sceneId, { title: form.value.title, characterIds })
      toast.success('Scene updated')
    } else {
      await scenesApi.create({ title: form.value.title, characterIds })
      toast.success('Scene created')
    }
    closeForm(); fetchScenes()
  } catch (e) { toast.error(e.response?.data || 'Failed to save') }
  finally { formLoading.value = false }
}

function confirmDelete(s) { deletingScene.value = s; showDelete.value = true }

async function handleDelete() {
  deleteLoading.value = true
  const id = deletingScene.value.sceneId
  try {
    await scenesApi.delete(id)
    // Remove locally so the UI updates immediately, without relying on a refetch.
    scenes.value = scenes.value.filter(s => s.sceneId !== id)
    toast.success('Scene deleted')
    showDelete.value = false; deletingScene.value = null
  } catch { toast.error('Failed to delete') }
  finally { deleteLoading.value = false }
}

onMounted(() => { fetchScenes(); fetchCharacters() })
</script>

<style scoped>
.scene-card { display:flex;flex-direction:column;gap:10px; }
.scene-header { display:flex;align-items:flex-start;justify-content:space-between;gap:8px; }
.scene-title { font-family:var(--font-display);font-size:1.05rem; }
.scene-meta { display:flex;align-items:center;gap:10px;flex-wrap:wrap; }
.scene-images { display:flex;gap:8px;flex-wrap:wrap; }
.scene-img { height:80px;border-radius:var(--radius);object-fit:cover;border:1px solid var(--border); }
.scene-placeholder { display:flex;align-items:center;gap:8px;padding:16px;background:var(--bg-3);border-radius:var(--radius);border:1px dashed var(--border); }
.char-picker { margin-top:8px;max-height:220px;overflow-y:auto;border:1px solid var(--border);border-radius:var(--radius);background:var(--bg-3); }
.char-option { display:flex;align-items:center;gap:10px;padding:8px 12px;cursor:pointer;border-bottom:1px solid var(--border); }
.char-option:last-child { border-bottom:none; }
.char-option:hover { background:var(--bg-2); }
.char-option-name { color:var(--text-2); }
.char-option-book { margin-left:auto;font-size:0.78rem;color:var(--text-3);font-style:italic; }
.char-picker-empty { margin-top:8px;padding:16px;text-align:center;color:var(--text-3);font-size:0.85rem;border:1px dashed var(--border);border-radius:var(--radius); }
.generated-preview img { width:100%; border-radius:var(--radius); border:1px solid var(--border); display:block; }
</style>
