import { ref, shallowRef, type Ref } from 'vue'

export type ChatMessageType = 'chat' | 'system'

export interface ChatMessage {
  type: ChatMessageType
  user: string
  content: string
  sentAt: string
}

export type ConnectionStatus = 'idle' | 'connecting' | 'open' | 'closing' | 'closed'

export interface UseChatReturn {
  status: Ref<ConnectionStatus>
  messages: Ref<ChatMessage[]>
  error: Ref<string | null>
  connect: (username: string) => void
  disconnect: () => void
  send: (content: string) => boolean
}

const DEFAULT_SERVER_URL =
  (import.meta.env.VITE_WS_URL as string | undefined) ?? 'ws://localhost:5062/ws'

export function useChat(): UseChatReturn {
  const status = ref<ConnectionStatus>('idle')
  const messages = ref<ChatMessage[]>([])
  const error = ref<string | null>(null)
  const socketRef = shallowRef<WebSocket | null>(null)

  function connect(username: string) {
    if (socketRef.value) {
      return
    }

    error.value = null
    status.value = 'connecting'

    const url = new URL(DEFAULT_SERVER_URL)
    url.searchParams.set('username', username)
    const socket = new WebSocket(url.toString())
    socketRef.value = socket

    socket.addEventListener('open', () => {
      status.value = 'open'
    })

    socket.addEventListener('message', (event) => {
      try {
        const parsed = JSON.parse(event.data) as ChatMessage
        messages.value.push(parsed)
      } catch (parseError) {
        console.error('Failed to parse message', parseError, event.data)
      }
    })

    socket.addEventListener('error', () => {
      error.value = 'Lỗi kết nối WebSocket. Kiểm tra server đã chạy chưa.'
    })

    socket.addEventListener('close', () => {
      status.value = 'closed'
      socketRef.value = null
    })
  }

  function disconnect() {
    const socket = socketRef.value
    if (!socket) return
    status.value = 'closing'
    socket.close(1000, 'client closing')
  }

  function send(content: string): boolean {
    const socket = socketRef.value
    if (!socket || socket.readyState !== WebSocket.OPEN) {
      return false
    }
    socket.send(content)
    return true
  }

  return { status, messages, error, connect, disconnect, send }
}
