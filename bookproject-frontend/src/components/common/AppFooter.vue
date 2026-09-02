<template>
  <footer class="site-footer">
    <div class="site-footer-inner">
      <RouterLink to="/" class="foot-brand">
        <svg class="foot-mark" viewBox="0 0 48 48" aria-hidden="true">
          <g stroke="var(--amber)" stroke-width="2.4" fill="none" stroke-linecap="square">
            <path d="M8 22 V8 H22" />
            <path d="M40 26 V40 H26" />
            <line x1="18" y1="24" x2="30" y2="24" />
          </g>
        </svg>
        <span class="foot-title">Storyframe</span>
      </RouterLink>

      <nav class="foot-links">
        <RouterLink to="/books">Books</RouterLink>
        <RouterLink to="/characters">Characters</RouterLink>
        <RouterLink to="/scenes">Scenes</RouterLink>
        <RouterLink to="/explore">Explore</RouterLink>
      </nav>

    </div>
  </footer>
</template>

<script setup>
</script>

<style scoped>
.site-footer { border-top: 1px solid var(--rule); background: var(--bg); }
.site-footer-inner {
  max-width: var(--shell-max);
  margin: 0 auto;
  padding: 26px 40px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  flex-wrap: wrap;
}

.foot-brand { display: inline-flex; align-items: center; gap: 10px; }
.foot-mark { width: 26px; height: 26px; flex: none; display: block; }
.foot-title { font-family: var(--font-display); font-weight: 800; font-size: 1.05rem; color: var(--text); letter-spacing: -0.01em; }

.foot-links { display: inline-flex; align-items: center; gap: 22px; flex-wrap: wrap; }
.foot-links a {
  font-family: var(--font-mono); font-size: 0.68rem; text-transform: uppercase; letter-spacing: 0.14em;
  color: var(--text-2); transition: color var(--transition);
}
.foot-links a:hover { color: var(--amber); }

.foot-colophon { font-family: var(--font-mono); font-size: 0.62rem; text-transform: uppercase; letter-spacing: 0.16em; color: var(--text-3); }

@media (max-width: 720px) {
  .site-footer-inner { padding: 24px 20px; gap: 18px; }
}
</style>
