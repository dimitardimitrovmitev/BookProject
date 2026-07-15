<template>
  <div class="notfound">
    <div class="notfound-icon">📕</div>
    <h1>404</h1>
    <p>This page seems to have wandered off the shelf.</p>
    <RouterLink to="/books" class="btn btn-primary">Back to Books</RouterLink>
  </div>
</template>

<script setup>
// Static 404 page — no logic needed.
</script>

<style scoped>
.notfound {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 12px;
  text-align: center;
  min-height: 60vh;
}
.notfound-icon { font-size: 3.5rem; }
.notfound h1 {
  font-family: var(--font-display);
  font-size: 3rem;
  margin: 0;
}
.notfound p { color: var(--text-3); margin-bottom: 12px; }
</style>
