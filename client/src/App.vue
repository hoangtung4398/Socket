<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { useChat } from './composables/useChat'

const username = ref('')
const draft = ref('')
const messageList = ref<HTMLDivElement | null>(null)

const { status, messages, error, connect, disconnect, send } = useChat()

const connected = computed(() => status.value === 'open')
const statusLabel = computed(() => {
  switch (status.value) {
    case 'idle':
      return 'Chưa kết nối'
    case 'connecting':
      return 'Đang kết nối...'
    case 'open':
      return 'Đã kết nối'
    case 'closing':
      return 'Đang đóng...'
    case 'closed':
      return 'Đã ngắt kết nối'
  }
  return ''
})

function onJoin() {
  const name = username.value.trim()
  if (!name) return
  connect(name)
}

function onSend() {
  const content = draft.value.trim()
  if (!content) return
  if (send(content)) {
    draft.value = ''
  }
}

function formatTime(iso: string): string {
  const date = new Date(iso)
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

watch(
  messages,
  async () => {
    await nextTick()
    const el = messageList.value
    if (el) el.scrollTop = el.scrollHeight
  },
  { deep: true }
)
</script>

<template>
  <div class="chat-shell">
    <header class="chat-header">
      <h1>WebSocket Chat Demo</h1>
      <p class="subtitle">
        Vue 3 client + ASP.NET Core server (raw <code>System.Net.WebSockets</code>)
      </p>
      <div class="status-row">
        <span class="status-dot" :class="status"></span>
        <span>{{ statusLabel }}</span>
        <span v-if="connected" class="user-tag">@{{ username }}</span>
      </div>
    </header>

    <section v-if="!connected && status !== 'connecting'" class="login-card">
      <label for="username">Tên hiển thị</label>
      <input
        id="username"
        v-model="username"
        placeholder="VD: hoang"
        autocomplete="off"
        @keyup.enter="onJoin"
      />
      <button :disabled="!username.trim()" @click="onJoin">Tham gia phòng chat</button>
      <p v-if="error" class="error">{{ error }}</p>
    </section>

    <section v-else class="chat-card">
      <div ref="messageList" class="messages">
        <div
          v-for="(msg, index) in messages"
          :key="index"
          class="message"
          :class="{
            system: msg.type === 'system',
            mine: msg.type === 'chat' && msg.user === username,
          }"
        >
          <template v-if="msg.type === 'system'">
            <span class="system-text">{{ msg.content }}</span>
          </template>
          <template v-else>
            <div class="bubble">
              <div class="meta">
                <span class="user">{{ msg.user }}</span>
                <span class="time">{{ formatTime(msg.sentAt) }}</span>
              </div>
              <div class="content">{{ msg.content }}</div>
            </div>
          </template>
        </div>
        <p v-if="messages.length === 0" class="hint">
          Chưa có tin nhắn nào. Hãy là người gửi đầu tiên!
        </p>
      </div>

      <form class="composer" @submit.prevent="onSend">
        <input
          v-model="draft"
          placeholder="Nhập tin nhắn rồi Enter..."
          autocomplete="off"
          :disabled="!connected"
        />
        <button type="submit" :disabled="!connected || !draft.trim()">Gửi</button>
        <button type="button" class="secondary" @click="disconnect">Rời phòng</button>
      </form>
      <p v-if="error" class="error">{{ error }}</p>
    </section>

    <footer class="footer">
      Endpoint: <code>ws://localhost:5062/ws?username=&lt;name&gt;</code>
    </footer>
  </div>
</template>

<style scoped>
.chat-shell {
  max-width: 720px;
  margin: 0 auto;
  padding: 32px 16px 64px;
  display: flex;
  flex-direction: column;
  gap: 16px;
  text-align: left;
}

.chat-header h1 {
  font-size: 28px;
  margin: 0;
  letter-spacing: -0.4px;
}

.subtitle {
  color: var(--text);
  margin: 6px 0 12px;
  font-size: 14px;
}

.status-row {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
  color: var(--text);
}

.status-dot {
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background: #9ca3af;
  display: inline-block;
}

.status-dot.connecting {
  background: #f59e0b;
  animation: pulse 1.2s infinite;
}
.status-dot.open {
  background: #10b981;
}
.status-dot.closing,
.status-dot.closed {
  background: #ef4444;
}

@keyframes pulse {
  0%,
  100% {
    opacity: 0.6;
  }
  50% {
    opacity: 1;
  }
}

.user-tag {
  margin-left: auto;
  font-weight: 500;
  color: var(--text-h);
}

.login-card,
.chat-card {
  border: 1px solid var(--border);
  border-radius: 12px;
  padding: 20px;
  background: var(--bg);
  box-shadow: var(--shadow);
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.login-card label {
  font-weight: 500;
  color: var(--text-h);
}

input {
  flex: 1;
  border: 1px solid var(--border);
  border-radius: 8px;
  padding: 10px 12px;
  font: inherit;
  background: var(--bg);
  color: var(--text-h);
}

input:focus {
  outline: 2px solid var(--accent);
  outline-offset: 1px;
  border-color: transparent;
}

button {
  border: none;
  border-radius: 8px;
  padding: 10px 16px;
  background: var(--accent);
  color: white;
  font: inherit;
  font-weight: 500;
  cursor: pointer;
  transition: opacity 0.15s;
}

button:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

button.secondary {
  background: transparent;
  color: var(--text);
  border: 1px solid var(--border);
}

.chat-card {
  height: 70vh;
  min-height: 420px;
}

.messages {
  flex: 1;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 8px;
}

.hint {
  color: var(--text);
  font-size: 14px;
  text-align: center;
  margin: auto;
}

.message {
  display: flex;
}

.message.mine {
  justify-content: flex-end;
}

.message.system {
  justify-content: center;
}

.system-text {
  font-size: 12px;
  color: var(--text);
  background: var(--code-bg);
  padding: 4px 10px;
  border-radius: 999px;
}

.bubble {
  background: var(--code-bg);
  padding: 8px 12px;
  border-radius: 12px;
  max-width: 70%;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.message.mine .bubble {
  background: var(--accent-bg);
  border: 1px solid var(--accent-border);
}

.meta {
  display: flex;
  gap: 8px;
  font-size: 12px;
  color: var(--text);
}

.meta .user {
  font-weight: 600;
  color: var(--text-h);
}

.content {
  white-space: pre-wrap;
  word-break: break-word;
  color: var(--text-h);
}

.composer {
  display: flex;
  gap: 8px;
  align-items: center;
}

.error {
  color: #ef4444;
  font-size: 14px;
  margin: 0;
}

.footer {
  font-size: 13px;
  color: var(--text);
}
</style>
