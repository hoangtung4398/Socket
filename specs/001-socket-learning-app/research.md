# Technical Research: Socket Learning Application

**Feature Branch**: `001-socket-learning-app`  
**Created**: October 30, 2025  
**Status**: Complete

This document captures the technical research and decisions made for implementing the Socket Learning Application with Vue.js 3 frontend and C# ASP.NET Core backend.

## 1. ASP.NET Core WebSocket Implementation

### Decision
Use ASP.NET Core's built-in WebSocket middleware with a connection manager pattern for handling multiple simultaneous client connections.

### Rationale
- **Native Support**: WebSocket middleware is built into ASP.NET Core 8.0, no external dependencies needed
- **Performance**: Direct access to System.Net.WebSockets provides excellent performance
- **Integration**: Seamlessly integrates with ASP.NET Core's dependency injection and middleware pipeline
- **Simplicity**: Straightforward API compared to higher-level abstractions like SignalR

### Implementation Pattern
```csharp
// WebSocket middleware in Program.cs
app.UseWebSockets(new WebSocketOptions 
{
    KeepAliveInterval = TimeSpan.FromSeconds(120)
});

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ws")
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            await HandleWebSocketConnection(webSocket, context);
        }
        else
        {
            context.Response.StatusCode = 400;
        }
    }
    else
    {
        await next();
    }
});
```

### Connection Manager Pattern
```csharp
public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<string, WebSocket> _connections = new();
    
    public string AddConnection(WebSocket socket)
    {
        var connectionId = Guid.NewGuid().ToString();
        _connections.TryAdd(connectionId, socket);
        return connectionId;
    }
    
    public async Task SendMessageAsync(string connectionId, string message)
    {
        if (_connections.TryGetValue(connectionId, out var socket))
        {
            var buffer = Encoding.UTF8.GetBytes(message);
            await socket.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }
    }
    
    public async Task BroadcastAsync(string message)
    {
        var tasks = _connections.Values.Select(socket => 
            SendToSocketAsync(socket, message)
        );
        await Task.WhenAll(tasks);
    }
}
```

### Alternatives Considered
1. **SignalR**: Rejected - adds unnecessary complexity and hides raw WebSocket concepts that learners should understand
2. **Fleck**: Rejected - third-party library, less integration with ASP.NET Core ecosystem
3. **WebSocketSharp**: Rejected - not maintained, not cross-platform friendly

---

## 2. Vue 3 Composition API Patterns

### Decision
Use Composition API with composables pattern for WebSocket management and reusable logic.

### Rationale
- **Reusability**: Composables are highly reusable across components
- **Type Safety**: Better TypeScript support than Options API
- **Modern**: Composition API is the recommended approach for Vue 3
- **Testability**: Logic is extracted from components, easier to test in isolation

### WebSocket Composable Pattern
```typescript
// composables/useWebSocket.ts
import { ref, onMounted, onUnmounted } from 'vue'

export function useWebSocket(url: string) {
  const socket = ref<WebSocket | null>(null)
  const isConnected = ref(false)
  const messages = ref<any[]>([])
  const error = ref<string | null>(null)
  
  const connect = () => {
    socket.value = new WebSocket(url)
    
    socket.value.onopen = () => {
      isConnected.value = true
      error.value = null
    }
    
    socket.value.onmessage = (event) => {
      const data = JSON.parse(event.data)
      messages.value.push(data)
    }
    
    socket.value.onerror = () => {
      error.value = 'WebSocket connection error'
    }
    
    socket.value.onclose = () => {
      isConnected.value = false
    }
  }
  
  const send = (data: any) => {
    if (socket.value && isConnected.value) {
      socket.value.send(JSON.stringify(data))
    }
  }
  
  const disconnect = () => {
    if (socket.value) {
      socket.value.close()
    }
  }
  
  onMounted(() => {
    connect()
  })
  
  onUnmounted(() => {
    disconnect()
  })
  
  return {
    isConnected,
    messages,
    error,
    send,
    connect,
    disconnect
  }
}
```

### State Management with Pinia
```typescript
// stores/socket.ts
import { defineStore } from 'pinia'

export const useSocketStore = defineStore('socket', {
  state: () => ({
    isServerRunning: false,
    serverPort: 8888,
    connectedClients: [] as ClientSession[],
    messageHistory: [] as Message[]
  }),
  
  actions: {
    startServer(port: number) {
      // Send WebSocket command to backend
      this.serverPort = port
      this.isServerRunning = true
    },
    
    stopServer() {
      this.isServerRunning = false
      this.connectedClients = []
    },
    
    addMessage(message: Message) {
      this.messageHistory.push(message)
    }
  }
})
```

### Alternatives Considered
1. **Options API**: Rejected - less composable, weaker TypeScript support
2. **Vuex**: Rejected - legacy, Pinia is the official Vue 3 state management solution
3. **Plain reactive()**: Rejected - Pinia provides better DevTools integration and plugin ecosystem

---

## 3. TailwindCSS + Headless UI Integration

### Decision
Use TailwindCSS for styling with Headless UI for accessible component primitives.

### Rationale
- **Utility-First**: Rapid development without writing custom CSS
- **Customization**: Easy to customize via tailwind.config.js
- **Accessibility**: Headless UI components are ARIA-compliant out of the box
- **Performance**: PurgeCSS integration removes unused styles in production
- **Learning Curve**: TailwindCSS is widely adopted and well-documented

### Setup Configuration
```javascript
// tailwind.config.js
export default {
  content: [
    "./index.html",
    "./src/**/*.{vue,js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        primary: {
          50: '#f0f9ff',
          100: '#e0f2fe',
          // ... color scale
          900: '#0c4a6e'
        }
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif'],
        mono: ['Fira Code', 'monospace']
      }
    },
  },
  plugins: [
    require('@tailwindcss/forms'),
    require('@tailwindcss/typography')
  ],
}
```

### Headless UI Component Example
```vue
<!-- Using Headless UI Menu component -->
<template>
  <Menu as="div" class="relative inline-block text-left">
    <MenuButton class="inline-flex justify-center w-full px-4 py-2 text-sm font-medium text-white bg-blue-600 rounded-md hover:bg-blue-700">
      Options
    </MenuButton>
    
    <MenuItems class="absolute right-0 w-56 mt-2 origin-top-right bg-white divide-y divide-gray-100 rounded-md shadow-lg ring-1 ring-black ring-opacity-5 focus:outline-none">
      <div class="px-1 py-1">
        <MenuItem v-slot="{ active }">
          <button :class="[active ? 'bg-blue-500 text-white' : 'text-gray-900', 'group flex rounded-md items-center w-full px-2 py-2 text-sm']">
            Start Server
          </button>
        </MenuItem>
      </div>
    </MenuItems>
  </Menu>
</template>

<script setup lang="ts">
import { Menu, MenuButton, MenuItems, MenuItem } from '@headlessui/vue'
</script>
```

### Alternatives Considered
1. **Vuetify**: Rejected - heavier bundle size, Material Design might not fit educational context
2. **Element Plus**: Rejected - more opinionated styling, less flexibility
3. **Custom CSS**: Rejected - too time-consuming for rapid prototyping
4. **Bootstrap**: Rejected - less modern, larger bundle, jQuery legacy

---

## 4. TCP Socket Lifecycle Management

### Decision
Use async/await pattern with TcpListener and TcpClient from System.Net.Sockets with thread-safe client management.

### Rationale
- **Native .NET**: No external dependencies required
- **Async I/O**: Scalable for multiple concurrent connections
- **Buffer Management**: Direct control over buffer sizes and encoding
- **Educational**: Exposes the fundamental socket APIs learners should understand

### Server Implementation Pattern
```csharp
public class TcpSocketServer
{
    private TcpListener? _listener;
    private readonly ConcurrentDictionary<string, TcpClient> _clients = new();
    private CancellationTokenSource? _cts;
    private bool _isRunning;
    
    public event EventHandler<ClientConnectedEventArgs>? ClientConnected;
    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;
    
    public async Task StartAsync(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        _isRunning = true;
        _cts = new CancellationTokenSource();
        
        await AcceptClientsAsync(_cts.Token);
    }
    
    private async Task AcceptClientsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var client = await _listener!.AcceptTcpClientAsync(cancellationToken);
                var clientId = Guid.NewGuid().ToString();
                _clients.TryAdd(clientId, client);
                
                ClientConnected?.Invoke(this, new ClientConnectedEventArgs(clientId));
                
                _ = HandleClientAsync(clientId, client, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
    
    private async Task HandleClientAsync(string clientId, TcpClient client, CancellationToken cancellationToken)
    {
        using var stream = client.GetStream();
        var buffer = new byte[4096];
        
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                if (bytesRead == 0) break;
                
                var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                MessageReceived?.Invoke(this, new MessageReceivedEventArgs(clientId, message.Trim()));
            }
        }
        catch (Exception ex)
        {
            // Log error
        }
        finally
        {
            _clients.TryRemove(clientId, out _);
            client.Close();
        }
    }
    
    public async Task SendMessageAsync(string clientId, string message)
    {
        if (_clients.TryGetValue(clientId, out var client))
        {
            var buffer = Encoding.UTF8.GetBytes(message + "\n");
            await client.GetStream().WriteAsync(buffer, 0, buffer.Length);
        }
    }
    
    public async Task BroadcastAsync(string message)
    {
        var buffer = Encoding.UTF8.GetBytes(message + "\n");
        var tasks = _clients.Values.Select(client => 
            client.GetStream().WriteAsync(buffer, 0, buffer.Length)
        );
        await Task.WhenAll(tasks);
    }
    
    public void Stop()
    {
        _isRunning = false;
        _cts?.Cancel();
        _listener?.Stop();
        
        foreach (var client in _clients.Values)
        {
            client.Close();
        }
        _clients.Clear();
    }
}
```

### Buffer Management Strategy
- **Buffer Size**: 4096 bytes (4KB) - balances memory usage and message size
- **Encoding**: UTF-8 for text messages
- **Framing**: Newline-delimited messages (`\n`) for simple parsing
- **Large Messages**: Messages exceeding buffer size will be handled in chunks

### Alternatives Considered
1. **Socket class**: Rejected - lower level, more boilerplate than TcpListener/TcpClient
2. **Task-per-request**: Rejected - less scalable than async/await pattern
3. **Thread pool**: Rejected - async I/O is more efficient than thread-per-client

---

## 5. Message Protocol Design

### Decision
JSON-based protocol for WebSocket communication, newline-delimited UTF-8 text for TCP socket learning.

### Rationale
- **Human-Readable**: JSON is easy to debug and understand
- **Schema Validation**: TypeScript interfaces provide compile-time validation
- **Extensibility**: Easy to add new message types without breaking existing clients
- **Separation**: WebSocket uses JSON (application protocol), TCP uses simple text (teaching protocol)

### WebSocket Message Format
```typescript
// Base message structure
interface WebSocketMessage {
  type: 'command' | 'event' | 'response' | 'error'
  timestamp: string // ISO 8601
  data: any
}

// Command message (frontend -> backend)
interface CommandMessage extends WebSocketMessage {
  type: 'command'
  data: {
    action: 'start-server' | 'stop-server' | 'connect-client' | 'send-message' | 'disconnect-client'
    params: Record<string, any>
  }
}

// Event message (backend -> frontend)
interface EventMessage extends WebSocketMessage {
  type: 'event'
  data: {
    event: 'server-started' | 'server-stopped' | 'client-connected' | 'client-disconnected' | 'message-received'
    payload: Record<string, any>
  }
}

// Response message (backend -> frontend)
interface ResponseMessage extends WebSocketMessage {
  type: 'response'
  data: {
    commandId: string
    success: boolean
    result?: any
    error?: string
  }
}

// Error message (backend -> frontend)
interface ErrorMessage extends WebSocketMessage {
  type: 'error'
  data: {
    code: string
    message: string
    details?: string
  }
}
```

### TCP Socket Message Format
```
// Simple newline-delimited text format for learning exercises
MESSAGE := TEXT + "\n"
TEXT := [UTF-8 characters]

Examples:
"Hello from client\n"
"Server received your message\n"
"SYSTEM: Client connected\n"
```

### Message Types
1. **WebSocket Commands**: Frontend controls backend TCP server/client
2. **WebSocket Events**: Backend notifies frontend of TCP socket events
3. **TCP Messages**: Simple text for learning exercises

### Alternatives Considered
1. **Protocol Buffers**: Rejected - overkill for this application, less human-readable
2. **MessagePack**: Rejected - binary format not needed, harder to debug
3. **Custom binary protocol**: Rejected - unnecessary complexity for educational app
4. **Length-prefixed**: Rejected for TCP - newlines are simpler for learners

---

## 6. Exercise Validation Architecture

### Decision
Rule-based validation engine with JSON exercise definitions and progressive feedback.

### Rationale
- **Declarative**: Exercise definitions are data, not code
- **Flexible**: Easy to add new exercises without code changes
- **Progressive**: Can provide hints and incremental feedback
- **Testable**: Validation logic is isolated and unit-testable

### Exercise JSON Schema
```json
{
  "id": "01-basic-connection",
  "title": "Basic Socket Connection",
  "difficulty": "beginner",
  "description": "Learn how to establish a basic TCP socket connection",
  "objectives": [
    "Start a TCP server on port 8888",
    "Connect a client to the server",
    "Observe the connection established event"
  ],
  "instructions": "1. Click 'Start Server'\n2. Set port to 8888\n3. Click 'Connect Client'\n4. Observe connection status",
  "validation": {
    "type": "state-based",
    "rules": [
      {
        "condition": "server.isRunning",
        "message": "✓ Server is running",
        "points": 30
      },
      {
        "condition": "server.port === 8888",
        "message": "✓ Server listening on correct port",
        "points": 20
      },
      {
        "condition": "client.isConnected",
        "message": "✓ Client connected successfully",
        "points": 50
      }
    ],
    "passingScore": 100
  },
  "hints": [
    {
      "condition": "!server.isRunning && timeElapsed > 30",
      "message": "Try clicking the 'Start Server' button"
    },
    {
      "condition": "server.isRunning && !client.isConnected && timeElapsed > 60",
      "message": "Now try connecting a client to the server"
    }
  ],
  "codeExample": {
    "language": "csharp",
    "code": "// Server code\nvar listener = new TcpListener(IPAddress.Any, 8888);\nlistener.Start();\n\n// Client code\nvar client = new TcpClient();\nawait client.ConnectAsync(\"localhost\", 8888);"
  }
}
```

### Validation Engine
```csharp
public class ExerciseValidator
{
    public ValidationResult Validate(Exercise exercise, AppState currentState)
    {
        var result = new ValidationResult
        {
            ExerciseId = exercise.Id,
            CompletedRules = new List<ValidationRule>(),
            TotalScore = 0,
            MaxScore = exercise.Validation.PassingScore
        };
        
        foreach (var rule in exercise.Validation.Rules)
        {
            if (EvaluateCondition(rule.Condition, currentState))
            {
                result.CompletedRules.Add(rule);
                result.TotalScore += rule.Points;
            }
        }
        
        result.IsComplete = result.TotalScore >= result.MaxScore;
        result.Hints = GetApplicableHints(exercise, currentState, result);
        
        return result;
    }
    
    private bool EvaluateCondition(string condition, AppState state)
    {
        // Simple expression evaluator for conditions like "server.isRunning"
        // Could use a library like NCalc or custom parser
        var parts = condition.Split('.');
        // ... evaluate against state object
        return true; // placeholder
    }
}
```

### Progress Tracking
```typescript
// stores/exercises.ts
export const useExercisesStore = defineStore('exercises', {
  state: () => ({
    exercises: [] as Exercise[],
    progress: new Map<string, ExerciseProgress>()
  }),
  
  actions: {
    async loadExercises() {
      // Load from backend
      const response = await fetch('/api/exercises')
      this.exercises = await response.json()
    },
    
    updateProgress(exerciseId: string, validationResult: ValidationResult) {
      this.progress.set(exerciseId, {
        exerciseId,
        completedAt: validationResult.isComplete ? new Date().toISOString() : null,
        score: validationResult.totalScore,
        attempts: (this.progress.get(exerciseId)?.attempts || 0) + 1
      })
    }
  }
})
```

### Alternatives Considered
1. **Code execution sandbox**: Rejected - too complex, security concerns
2. **Manual verification**: Rejected - not scalable, less interactive
3. **Hardcoded validation**: Rejected - not flexible, requires code changes for new exercises

---

## 7. Development Workflow

### Decision
Concurrent development with Vite dev server (frontend) and dotnet watch (backend), CORS enabled for localhost.

### Rationale
- **Hot Reload**: Instant feedback for both frontend and backend changes
- **Separation**: Independent processes mirror production architecture
- **Debugging**: Each stack has its own debugging tools
- **Cross-Origin**: CORS properly configured for security best practices

### Development Setup

**Frontend** (Terminal 1):
```bash
cd src/frontend
npm install
npm run dev
# Runs on http://localhost:5173
```

**Backend** (Terminal 2):
```bash
cd src/backend
dotnet restore
dotnet watch run --project SocketLearning.Api
# Runs on http://localhost:5000
```

### CORS Configuration
```csharp
// Program.cs
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevelopmentCors", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevelopmentCors");
}
```

### Environment Configuration

**Frontend** (.env.development):
```
VITE_API_URL=http://localhost:5000
VITE_WS_URL=ws://localhost:5000/ws
```

**Backend** (appsettings.Development.json):
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedOrigins": [
    "http://localhost:5173"
  ],
  "DefaultTcpPort": 8888
}
```

### Alternatives Considered
1. **Single process**: Rejected - doesn't reflect real-world architecture
2. **Docker Compose**: Rejected - unnecessary complexity for local development
3. **Proxy in Vite**: Considered but rejected - direct CORS is clearer for learners

---

## 8. Educational Content Strategy

### Decision
Markdown for educational docs with Shiki for syntax highlighting, rendered in Vue components.

### Rationale
- **Markdown**: Easy to write and edit, widely understood format
- **Shiki**: Accurate syntax highlighting using VS Code's TextMate grammars
- **Performance**: Shiki can run at build time or runtime
- **Theme Support**: Consistent with code editor themes

### Markdown Rendering
```vue
<!-- components/MarkdownContent.vue -->
<template>
  <div class="prose prose-lg max-w-none" v-html="html"></div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { marked } from 'marked'

const props = defineProps<{
  content: string
}>()

const html = ref('')

onMounted(() => {
  html.value = marked.parse(props.content)
})
</script>
```

### Code Syntax Highlighting with Shiki
```typescript
// utils/highlighter.ts
import { getHighlighter } from 'shiki'

let highlighter: Awaited<ReturnType<typeof getHighlighter>> | null = null

export async function initHighlighter() {
  if (!highlighter) {
    highlighter = await getHighlighter({
      themes: ['github-dark', 'github-light'],
      langs: ['csharp', 'typescript', 'javascript', 'json']
    })
  }
  return highlighter
}

export async function highlightCode(code: string, lang: string, theme: string = 'github-dark') {
  const hl = await initHighlighter()
  return hl.codeToHtml(code, { lang, theme })
}
```

```vue
<!-- components/CodeViewer.vue -->
<template>
  <div class="code-viewer bg-gray-900 rounded-lg p-4 overflow-x-auto">
    <div v-html="highlightedCode"></div>
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue'
import { highlightCode } from '@/utils/highlighter'

const props = defineProps<{
  code: string
  language: string
}>()

const highlightedCode = ref('')

watch(() => props.code, async (newCode) => {
  highlightedCode.value = await highlightCode(newCode, props.language)
}, { immediate: true })
</script>
```

### Content Organization
```
content/
├── docs/
│   ├── 01-what-is-socket.md          # Introduction to sockets
│   ├── 02-client-server-model.md     # Architecture overview
│   ├── 03-tcp-vs-udp.md              # Protocol comparison
│   ├── 04-connection-lifecycle.md    # Connection states
│   └── 05-message-framing.md         # How to structure messages
└── exercises/
    ├── 01-basic-connection.json
    ├── 02-send-receive.json
    └── 03-multi-client.json
```

### Progressive Disclosure
```vue
<!-- views/LearnView.vue -->
<template>
  <div class="learn-view">
    <nav class="sidebar">
      <ul>
        <li v-for="doc in docs" :key="doc.slug">
          <a @click="loadDoc(doc.slug)" :class="{ active: currentDoc === doc.slug }">
            {{ doc.title }}
          </a>
        </li>
      </ul>
    </nav>
    
    <main class="content">
      <MarkdownContent v-if="content" :content="content" />
      
      <div v-if="hasExercise" class="exercise-prompt">
        <h3>Ready to practice?</h3>
        <router-link :to="`/exercises/${relatedExercise}`" class="btn-primary">
          Try Exercise: {{ exerciseTitle }}
        </router-link>
      </div>
    </main>
  </div>
</template>
```

### Alternatives Considered
1. **Prism.js**: Rejected - Shiki provides better accuracy and theme support
2. **Highlight.js**: Rejected - less accurate than Shiki for C#
3. **MDX**: Rejected - unnecessary complexity, plain Markdown is sufficient
4. **Rich text editor**: Rejected - Markdown files are easier to version control

---

## Summary of Decisions

| Research Area | Decision | Key Benefit |
|---------------|----------|-------------|
| WebSocket | ASP.NET Core built-in | Native, performant, no external deps |
| Vue Patterns | Composition API + Composables | Reusable, type-safe, testable |
| Styling | TailwindCSS + Headless UI | Rapid development, accessible |
| TCP Sockets | TcpListener/TcpClient + async/await | Native .NET, scalable, educational |
| Message Protocol | JSON (WebSocket), newline-delimited (TCP) | Human-readable, debuggable |
| Exercise Validation | JSON-defined rules + validation engine | Declarative, flexible, extensible |
| Development | Concurrent Vite + dotnet watch + CORS | Hot reload, mirrors production |
| Content | Markdown + Shiki | Easy to edit, accurate highlighting |

All research tasks complete. Ready for Phase 1 (Design & Contracts).
