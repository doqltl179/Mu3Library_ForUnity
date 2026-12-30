---
id: vue
title: Vue
kind: framework
applies_to: ["**/*.vue"]
related: [typescript]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://vuejs.org/guide/introduction.html", "https://pinia.vuejs.org/", "https://vuex.vuejs.org/", "https://router.vuejs.org/guide/migration/v4-to-v5.html", "https://v3-migration.vuejs.org/", "https://blog.vuejs.org/"]
---

# Vue

## Detect
- `vue` major in `package.json`: 2.x or 3.x. Vue 2.7 backports the Composition API and `<script setup>`; 2.6 and older have neither.
- Store: Pinia (`defineStore`) or Vuex (`createStore`, `new Vuex.Store`). Router: `vue-router` 5 or 4 for Vue 3, 3 for Vue 2. File-based routes come from `vue-router/vite` (5) or `unplugin-vue-router` (4).

## Pitfalls
- Vue 2: adding a new property or assigning an array element by index is not reactive; use `Vue.set`, `splice`, or declare the property up front.

## Version Notes
- Vue 2 reached end of life on 2023-12-31; Pinia is the recommended store and Vuex 3 and 4 are maintained but unlikely to get new features (as of 2026-12, per blog.vuejs.org and vuex.vuejs.org).
- `vue-router` 5 is the current major and merges `unplugin-vue-router`. Moving from 4 needs Vue 3.5.34+ and, where the project uses them, Vite 7.3+ and Pinia 3.0.4+, or npm stops with a peer dependency conflict. It needs no code changes, except in a project that uses that plugin (imports move to `vue-router/vite`, `vue-router/unplugin`, and `vue-router/experimental`) or loads the IIFE build, which no longer bundles `@vue/devtools-api` (as of 2026-12, per router.vuejs.org/guide/migration/v4-to-v5 and the `vue-router` 5.7.6 package).
- `defineModel` is stable from Vue 3.4. Vue 3.5 made props destructured from `defineProps` reactive in `<script setup>` and added `useTemplateRef`, `useId`, and `onWatcherCleanup` (as of 2026-12, per blog.vuejs.org). Check the installed minor before using them.
