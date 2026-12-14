<script setup lang="ts">
import { onMounted, ref } from 'vue'

type Sub = { id: number; name: string; category: string; price: number; yearly: boolean; active: boolean }
type Summary = { user: string; monthly: number; yearly: number; count: number; categories: { name: string; monthly: number }[] }

const empty = () => ({ id: 0, name: '', category: '', price: 0, yearly: false, active: true })
const subs = ref<Sub[]>([])
const summary = ref<Summary>({ user: '', monthly: 0, yearly: 0, count: 0, categories: [] })
const form = ref<Sub>(empty())
const error = ref('')
const logout = `https://${location.hostname.replace(/^subs\./, 'auth.')}/logout`
const euro = (n: number) => n.toLocaleString('nl-BE', { style: 'currency', currency: 'EUR' })

async function api(path = '', method = 'GET', body?: Sub) {
  const res = await fetch('/api/subscriptions' + path, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: body && JSON.stringify(body),
  })
  if (!res.ok) throw new Error(res.status === 400 ? await res.json() : `Request failed (${res.status})`)
  return res.status === 204 ? null : res.json()
}

// Runs an action, reloads the data and shows any error
async function run(action?: () => Promise<unknown>) {
  error.value = ''
  try {
    await action?.()
    ;[subs.value, summary.value] = await Promise.all([api(), api('/summary')])
  } catch (e) {
    error.value = (e as Error).message
  }
}

const save = () =>
  run(async () => {
    const f = form.value
    await api(f.id ? `/${f.id}` : '', f.id ? 'PUT' : 'POST', f)
    form.value = empty()
  })
const toggle = (s: Sub) => run(() => api(`/${s.id}`, 'PUT', { ...s, active: !s.active }))
const remove = (s: Sub) => {
  if (confirm(`Delete ${s.name}?`)) run(() => api(`/${s.id}`, 'DELETE'))
}

onMounted(() => run())
</script>

<template>
  <main>
    <h1>Subscription tracker</h1>
    <p v-if="summary.user">Logged in as <strong>{{ summary.user }}</strong> · <a :href="logout">Log out</a></p>

    <section class="cards">
      <div><small>Per month</small><strong>{{ euro(summary.monthly) }}</strong></div>
      <div><small>Per year</small><strong>{{ euro(summary.yearly) }}</strong></div>
      <div><small>Active</small><strong>{{ summary.count }}</strong></div>
    </section>
    <p v-if="summary.categories.length">
      <span v-for="c in summary.categories" :key="c.name" class="tag">{{ c.name }}: {{ euro(c.monthly) }}/month</span>
    </p>

    <form @submit.prevent="save">
      <input v-model="form.name" placeholder="Name" maxlength="100" required />
      <input v-model="form.category" placeholder="Category" maxlength="50" />
      <input v-model.number="form.price" type="number" step="0.01" min="0" max="100000" aria-label="Price" required />
      <select v-model="form.yearly" aria-label="Billing">
        <option :value="false">monthly</option>
        <option :value="true">yearly</option>
      </select>
      <button>{{ form.id ? 'Save' : 'Add' }}</button>
      <button v-if="form.id" type="button" @click="form = empty()">Cancel</button>
    </form>
    <p v-if="error" class="error">{{ error }}</p>

    <p v-if="!subs.length">No subscriptions yet.</p>
    <table v-else>
      <tbody>
      <tr v-for="s in subs" :key="s.id" :class="{ paused: !s.active }">
        <td>{{ s.name }}<br /><small>{{ s.category }}</small></td>
        <td>{{ euro(s.price) }}<br /><small>{{ s.yearly ? 'yearly' : 'monthly' }}</small></td>
        <td class="actions">
          <button @click="form = { ...s }">Edit</button>
          <button @click="toggle(s)">{{ s.active ? 'Pause' : 'Resume' }}</button>
          <button @click="remove(s)">Delete</button>
        </td>
      </tr>
      </tbody>
    </table>
  </main>
</template>

<style>
:root { color-scheme: light dark; font-family: system-ui, sans-serif; }
main { max-width: 42rem; margin: 2rem auto; padding: 0 1rem; }
.cards { display: flex; gap: 1rem; flex-wrap: wrap; }
.cards div { flex: 1; border: 1px solid #8885; border-radius: 8px; padding: 0.75rem; }
.cards strong { display: block; font-size: 1.4rem; }
.tag { display: inline-block; margin: 0 0.5rem 0.5rem 0; padding: 0.2rem 0.6rem; border: 1px solid #8885; border-radius: 99px; }
form { display: flex; gap: 0.5rem; flex-wrap: wrap; margin: 1rem 0; }
input, select, button { font: inherit; padding: 0.4rem 0.6rem; }
table { width: 100%; border-collapse: collapse; }
td { padding: 0.6rem 0.25rem; border-top: 1px solid #8885; }
.actions { text-align: right; }
.paused td:not(.actions) { opacity: 0.45; }
.error { color: #d33; }
</style>
