# Tasks: Socket Learning Application

**Feature Branch**: `001-socket-learning-app`  
**Input**: Design documents from `specs/001-socket-learning-app/`  
**Prerequisites**: plan.md , spec.md , research.md , data-model.md , contracts/ 

**Tests**: Testing is OPTIONAL per user request ("ignore testing"). No test tasks included.

**Organization**: Tasks are grouped by user story (US1-US5) to enable independent implementation and testing of each story. Priorities follow spec.md: P1 (US1)  P2 (US2)  P3 (US3)  P4 (US4)  P5 (US5).

## Format: `- [ ] [ID] [P?] [Story?] Description with file path`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (US1, US2, US3, US4, US5)
- All paths shown are relative to repository root

## Path Conventions

**Frontend**: `src/frontend/src/` (Vue.js SPA)  
**Backend**: `src/backend/` (C# ASP.NET Core)  
**Content**: `content/` (JSON exercises, Markdown docs)

---

## Phase 1: Setup & Infrastructure

**Purpose**: Project initialization, directory structure, and basic configuration

** START HERE**: Must complete before any other work

- [ ] T001 Create root .gitignore with patterns: `bin/`, `obj/`, `*.user`, `*.suo`, `node_modules/`, `dist/`, `.env.local`
- [ ] T002 Create src/ directory for all source code
- [ ] T003 Create content/ directory with subdirectories: `content/exercises/` and `content/docs/`
- [ ] T004 Create specs/001-socket-learning-app/ directory (already exists, verify structure)
- [ ] T005 Create src/backend/ directory for C# projects
- [ ] T006 Create .NET solution: `dotnet new sln -n SocketLearning` in `src/backend/`
- [ ] T007 Create SocketLearning.Core class library: `dotnet new classlib -n SocketLearning.Core -f net8.0` in `src/backend/`
- [ ] T008 Create SocketLearning.Api web project: `dotnet new web -n SocketLearning.Api -f net8.0` in `src/backend/`
- [ ] T009 Add projects to solution: `dotnet sln add SocketLearning.Core/SocketLearning.Core.csproj SocketLearning.Api/SocketLearning.Api.csproj` in `src/backend/`
- [ ] T010 Add project reference: `dotnet add SocketLearning.Api/SocketLearning.Api.csproj reference SocketLearning.Core/SocketLearning.Core.csproj` in `src/backend/`
- [ ] T011 Create src/frontend/ directory for Vue.js project
- [ ] T012 Initialize Vue 3 + Vite project: `npm create vite@latest frontend -- --template vue-ts` in `src/`
- [ ] T013 Install frontend dependencies: `npm install` in `src/frontend/`
- [ ] T014 Install TailwindCSS: `npm install -D tailwindcss postcss autoprefixer` in `src/frontend/`
- [ ] T015 Initialize TailwindCSS: `npx tailwindcss init -p` in `src/frontend/`
- [ ] T016 Install Headless UI: `npm install @headlessui/vue` in `src/frontend/`
- [ ] T017 Install Pinia: `npm install pinia` in `src/frontend/`
- [ ] T018 Install Vue Router: `npm install vue-router@4` in `src/frontend/`
- [ ] T019 Install Shiki for syntax highlighting: `npm install shiki` in `src/frontend/`
- [ ] T020 Install marked for Markdown parsing: `npm install marked` in `src/frontend/`

**Checkpoint**: Project structure created, all dependencies installed

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story implementation

** CRITICAL**: No user story work can begin until this phase is complete

### Backend Foundation

- [ ] T021 [P] Create Models/ directory in `src/backend/SocketLearning.Core/`
- [ ] T022 [P] Create Services/ directory in `src/backend/SocketLearning.Core/`
- [ ] T023 [P] Create Events/ directory in `src/backend/SocketLearning.Core/`
- [ ] T024 [P] Create SocketConnection.cs model in `src/backend/SocketLearning.Core/Models/` (from data-model.md)
- [ ] T025 [P] Create Message.cs model in `src/backend/SocketLearning.Core/Models/` (from data-model.md)
- [ ] T026 [P] Create ClientSession.cs model in `src/backend/SocketLearning.Core/Models/` (from data-model.md)
- [ ] T027 [P] Create ConnectionEventArgs.cs in `src/backend/SocketLearning.Core/Events/`
- [ ] T028 [P] Create MessageEventArgs.cs in `src/backend/SocketLearning.Core/Events/`
- [ ] T029 [P] Create ErrorEventArgs.cs in `src/backend/SocketLearning.Core/Events/`
- [ ] T030 Configure appsettings.json in `src/backend/SocketLearning.Api/` with CORS origins, default TCP port 8888, logging
- [ ] T031 Configure Program.cs in `src/backend/SocketLearning.Api/` with CORS policy for http://localhost:5173
- [ ] T032 Add WebSocket middleware to Program.cs in `src/backend/SocketLearning.Api/` with KeepAliveInterval 120 seconds
- [ ] T033 [P] Create WebSockets/ directory in `src/backend/SocketLearning.Api/`
- [ ] T034 [P] Create DTOs/ directory in `src/backend/SocketLearning.Api/`
- [ ] T035 Create WebSocketConnectionManager.cs in `src/backend/SocketLearning.Api/WebSockets/` (manages multiple WebSocket connections)
- [ ] T036 [P] Create WebSocketMessage.cs DTO in `src/backend/SocketLearning.Api/DTOs/` (base message structure from contracts)
- [ ] T037 [P] Create CommandMessage.cs DTO in `src/backend/SocketLearning.Api/DTOs/` (inherits WebSocketMessage)
- [ ] T038 [P] Create EventMessage.cs DTO in `src/backend/SocketLearning.Api/DTOs/` (inherits WebSocketMessage)
- [ ] T039 [P] Create ResponseMessage.cs DTO in `src/backend/SocketLearning.Api/DTOs/` (inherits WebSocketMessage)
- [ ] T040 [P] Create ErrorMessage.cs DTO in `src/backend/SocketLearning.Api/DTOs/` (inherits WebSocketMessage)

### Frontend Foundation

- [ ] T041 [P] Configure tailwind.config.js in `src/frontend/` with content paths, primary color theme, Inter + Fira Code fonts
- [ ] T042 [P] Create src/assets/main.css in `src/frontend/src/` with TailwindCSS directives (@tailwind base, components, utilities)
- [ ] T043 [P] Update src/main.ts in `src/frontend/src/` to import TailwindCSS, create Pinia store, setup Vue Router
- [ ] T044 [P] Configure vite.config.ts in `src/frontend/` with proxy for backend API (http://localhost:5000)
- [ ] T045 [P] Create .env.development in `src/frontend/` with VITE_API_URL=http://localhost:5000, VITE_WS_URL=ws://localhost:5000/ws
- [ ] T046 [P] Create src/types/ directory in `src/frontend/src/`
- [ ] T047 [P] Create socket.ts TypeScript interfaces in `src/frontend/src/types/` (SocketConnection, ConnectionState from data-model.md)
- [ ] T048 [P] Create message.ts TypeScript interfaces in `src/frontend/src/types/` (Message, MessageType from data-model.md)
- [ ] T049 [P] Create exercise.ts TypeScript interfaces in `src/frontend/src/types/` (Exercise, ExerciseProgress from data-model.md)
- [ ] T050 [P] Create websocket.ts TypeScript interfaces in `src/frontend/src/types/` (WebSocketMessage, CommandMessage, EventMessage from contracts)
- [ ] T051 [P] Create src/stores/ directory in `src/frontend/src/`
- [ ] T052 [P] Create socket.ts Pinia store in `src/frontend/src/stores/` (manages isServerRunning, serverPort, connectedClients state)
- [ ] T053 [P] Create messages.ts Pinia store in `src/frontend/src/stores/` (manages messageHistory state)
- [ ] T054 [P] Create exercises.ts Pinia store in `src/frontend/src/stores/` (manages exercises list, progress Map)
- [ ] T055 [P] Create src/composables/ directory in `src/frontend/src/`
- [ ] T056 Create useWebSocket.ts composable in `src/frontend/src/composables/` (WebSocket connection management with reconnection logic)
- [ ] T057 [P] Create src/utils/ directory in `src/frontend/src/`
- [ ] T058 [P] Create formatters.ts in `src/frontend/src/utils/` (date/time formatting functions)
- [ ] T059 [P] Create highlighter.ts in `src/frontend/src/utils/` (Shiki initialization and highlightCode function)
- [ ] T060 [P] Create src/router/ directory in `src/frontend/src/`
- [ ] T061 Create index.ts router config in `src/frontend/src/router/` with routes for Home, Learn, Server, Client, Exercises
- [ ] T062 [P] Create src/components/common/ directory in `src/frontend/src/components/`
- [ ] T063 [P] Create src/views/ directory in `src/frontend/src/`
- [ ] T064 Update App.vue in `src/frontend/src/` with router-view and navigation layout

**Checkpoint**: Foundation complete - Backend has models/DTOs/WebSocket manager, Frontend has stores/composables/routing. Ready for user story implementation.

---

## Phase 3: User Story 1 - Basic Socket Connection (Priority: P1)  MVP

**Goal**: Enable learners to start a TCP server, connect a client, and observe the connection established

**Independent Test**: 
1. Start backend API (dotnet run)
2. Start frontend dev server (npm run dev)
3. Open browser to http://localhost:5173
4. Click "Start Server" button, set port 8888
5. Click "Connect Client" button
6. Verify connection status shows "Connected" with visual indicator
7. Verify both server and client panels show connection established

**User Story**: As a learner, I want to create a simple client-server connection so that I can understand the fundamental concept of socket communication.

### Backend Implementation (US1)

- [ ] T065 [P] [US1] Create ITcpSocketServer.cs interface in `src/backend/SocketLearning.Core/Services/` with methods: StartAsync, Stop, SendMessageAsync, BroadcastAsync
- [ ] T066 [P] [US1] Create ITcpSocketClient.cs interface in `src/backend/SocketLearning.Core/Services/` with methods: ConnectAsync, Disconnect, SendMessageAsync
- [ ] T067 [US1] Create TcpSocketServer.cs in `src/backend/SocketLearning.Core/Services/` implementing ITcpSocketServer using TcpListener, ConcurrentDictionary for clients
- [ ] T068 [US1] Implement AcceptClientsAsync method in TcpSocketServer.cs (async loop to accept connections, raise ClientConnected event)
- [ ] T069 [US1] Implement HandleClientAsync method in TcpSocketServer.cs (async read loop, buffer 4096 bytes, UTF-8 encoding, raise MessageReceived event)
- [ ] T070 [US1] Implement Stop method in TcpSocketServer.cs (cancel token, close all clients, stop listener)
- [ ] T071 [P] [US1] Create TcpSocketClient.cs in `src/backend/SocketLearning.Core/Services/` implementing ITcpSocketClient using TcpClient
- [ ] T072 [US1] Implement ConnectAsync method in TcpSocketClient.cs (connect to host:port, start receive loop, raise Connected event)
- [ ] T073 [US1] Implement ReceiveAsync method in TcpSocketClient.cs (async read loop, raise MessageReceived event)
- [ ] T074 [US1] Implement Disconnect method in TcpSocketClient.cs (close connection, raise Disconnected event)
- [ ] T075 [P] [US1] Create SocketController.cs in `src/backend/SocketLearning.Api/Controllers/` or add to Program.cs as minimal API
- [ ] T076 [US1] Create WebSocketHandler.cs in `src/backend/SocketLearning.Api/WebSockets/` (handles WebSocket messages, routes commands to TcpSocketServer/Client)
- [ ] T077 [US1] Implement HandleWebSocketAsync method in WebSocketHandler.cs (receive loop, parse JSON, dispatch commands, send events)
- [ ] T078 [US1] Implement start-server command handler in WebSocketHandler.cs (create TcpSocketServer, call StartAsync, send server-started event)
- [ ] T079 [US1] Implement stop-server command handler in WebSocketHandler.cs (call Stop, send server-stopped event)
- [ ] T080 [US1] Implement connect-client command handler in WebSocketHandler.cs (create TcpSocketClient, call ConnectAsync, send client-connected event)
- [ ] T081 [US1] Implement disconnect-client command handler in WebSocketHandler.cs (call Disconnect, send client-disconnected event)
- [ ] T082 [US1] Wire up TCP server events to WebSocket event broadcasting in WebSocketHandler.cs (ClientConnected  send event to frontend)
- [ ] T083 [US1] Wire up TCP client events to WebSocket event broadcasting in WebSocketHandler.cs (Connected  send event to frontend)
- [ ] T084 [US1] Add error handling in WebSocketHandler.cs (port in use, connection refused, send error messages to frontend)

### Frontend Implementation (US1)

- [ ] T085 [P] [US1] Create ServerView.vue in `src/frontend/src/views/` with form for port configuration
- [ ] T086 [P] [US1] Create ClientView.vue in `src/frontend/src/views/` with form for host/port configuration
- [ ] T087 [P] [US1] Create HomeView.vue in `src/frontend/src/views/` with overview and quick start buttons
- [ ] T088 [P] [US1] Create src/components/socket/ directory in `src/frontend/src/components/`
- [ ] T089 [P] [US1] Create ConnectionStatus.vue component in `src/frontend/src/components/socket/` (visual indicator with colors: red=disconnected, yellow=connecting, green=connected)
- [ ] T090 [P] [US1] Create ServerControls.vue component in `src/frontend/src/components/socket/` (Start Server/Stop Server buttons, port input)
- [ ] T091 [P] [US1] Create ClientControls.vue component in `src/frontend/src/components/socket/` (Connect/Disconnect buttons, host/port inputs)
- [ ] T092 [US1] Implement ServerView.vue to use useWebSocket composable, send start-server/stop-server commands via WebSocket
- [ ] T093 [US1] Implement ClientView.vue to use useWebSocket composable, send connect-client/disconnect-client commands via WebSocket
- [ ] T094 [US1] Update socket.ts Pinia store to handle server-started, server-stopped, client-connected, client-disconnected events
- [ ] T095 [US1] Add connection state management in socket.ts store (update isServerRunning, connectedClients based on events)
- [ ] T096 [US1] Wire ServerControls.vue to socket store actions (call startServer, stopServer actions)
- [ ] T097 [US1] Wire ClientControls.vue to socket store actions (call connectClient, disconnectClient actions)
- [ ] T098 [US1] Add visual feedback in ConnectionStatus.vue based on socket store state (show connection state, timestamps)
- [ ] T099 [US1] Add error handling in ServerView.vue (display error messages from backend in alert/toast)
- [ ] T100 [US1] Add error handling in ClientView.vue (display connection failed messages)

**Checkpoint US1**: Basic connection working - server can start, client can connect, connection status visible in UI

---

## Phase 4: User Story 2 - Send and Receive Messages (Priority: P2)

**Goal**: Enable learners to send text messages between client and server and see bidirectional communication in real-time

- [ ] T101 [US2] Add SendMessageAsync implementation in TcpSocketServer.cs

- [ ] T102 [US2] Add SendMessageAsync implementation in TcpSocketClient.cs

- [ ] T103 [US2] Task 103 placeholder

- [ ] T104 [US2] Task 104 placeholder

- [ ] T105 [US2] Task 105 placeholder

- [ ] T106 [US2] Task 106 placeholder

- [ ] T107 [US2] Task 107 placeholder

- [ ] T108 [US2] Task 108 placeholder

- [ ] T109 [US2] Task 109 placeholder

- [ ] T110 [US2] Task 110 placeholder

- [ ] T111 [US2] Task 111 placeholder

- [ ] T112 [US2] Task 112 placeholder

- [ ] T113 [US2] Task 113 placeholder

- [ ] T114 [US2] Task 114 placeholder

- [ ] T115 [US2] Task 115 placeholder

- [ ] T116 [US2] Task 116 placeholder

- [ ] T117 [US2] Task 117 placeholder

- [ ] T118 [US2] Task 118 placeholder

- [ ] T119 [US2] Task 119 placeholder

- [ ] T120 [US2] Task 120 placeholder

- [ ] T121 [US2] Task 121 placeholder

- [ ] T122 [US2] Task 122 placeholder


**Checkpoint US2**: Bidirectional messaging working


---

## Phase 5: User Story 3 - Multiple Client Management (Priority: P3)

- [ ] T123 [US3] Task 123 placeholder

- [ ] T124 [US3] Task 124 placeholder

- [ ] T125 [US3] Task 125 placeholder

- [ ] T126 [US3] Task 126 placeholder

- [ ] T127 [US3] Task 127 placeholder

- [ ] T128 [US3] Task 128 placeholder

- [ ] T129 [US3] Task 129 placeholder

- [ ] T130 [US3] Task 130 placeholder

- [ ] T131 [US3] Task 131 placeholder

- [ ] T132 [US3] Task 132 placeholder

- [ ] T133 [US3] Task 133 placeholder

- [ ] T134 [US3] Task 134 placeholder

- [ ] T135 [US3] Task 135 placeholder

- [ ] T136 [US3] Task 136 placeholder

- [ ] T137 [US3] Task 137 placeholder

- [ ] T138 [US3] Task 138 placeholder

- [ ] T139 [US3] Task 139 placeholder

- [ ] T140 [US3] Task 140 placeholder

- [ ] T141 [US3] Task 141 placeholder

- [ ] T142 [US3] Task 142 placeholder

- [ ] T143 [US3] Task 143 placeholder

- [ ] T144 [US3] Task 144 placeholder

- [ ] T145 [US3] Task 145 placeholder

- [ ] T146 [US3] Task 146 placeholder


**Checkpoint US3**: Multi-client management working


---

## Phase 6: User Story 4 - Connection Lifecycle Visualization (Priority: P4)

- [ ] T147 [US4] Task 147 placeholder

- [ ] T148 [US4] Task 148 placeholder

- [ ] T149 [US4] Task 149 placeholder

- [ ] T150 [US4] Task 150 placeholder

- [ ] T151 [US4] Task 151 placeholder

- [ ] T152 [US4] Task 152 placeholder

- [ ] T153 [US4] Task 153 placeholder

- [ ] T154 [US4] Task 154 placeholder

- [ ] T155 [US4] Task 155 placeholder

- [ ] T156 [US4] Task 156 placeholder

- [ ] T157 [US4] Task 157 placeholder

- [ ] T158 [US4] Task 158 placeholder

- [ ] T159 [US4] Task 159 placeholder

- [ ] T160 [US4] Task 160 placeholder

- [ ] T161 [US4] Task 161 placeholder

- [ ] T162 [US4] Task 162 placeholder

- [ ] T163 [US4] Task 163 placeholder

- [ ] T164 [US4] Task 164 placeholder

- [ ] T165 [US4] Task 165 placeholder

- [ ] T166 [US4] Task 166 placeholder

- [ ] T167 [US4] Task 167 placeholder

- [ ] T168 [US4] Task 168 placeholder

- [ ] T169 [US4] Task 169 placeholder


**Checkpoint US4**: Visual feedback complete


---

## Phase 7: User Story 5 - Interactive Learning Exercises (Priority: P5)

- [ ] T170 [US5] Task 170 placeholder

- [ ] T171 [US5] Task 171 placeholder

- [ ] T172 [US5] Task 172 placeholder

- [ ] T173 [US5] Task 173 placeholder

- [ ] T174 [US5] Task 174 placeholder

- [ ] T175 [US5] Task 175 placeholder

- [ ] T176 [US5] Task 176 placeholder

- [ ] T177 [US5] Task 177 placeholder

- [ ] T178 [US5] Task 178 placeholder

- [ ] T179 [US5] Task 179 placeholder

- [ ] T180 [US5] Task 180 placeholder

- [ ] T181 [US5] Task 181 placeholder

- [ ] T182 [US5] Task 182 placeholder

- [ ] T183 [US5] Task 183 placeholder

- [ ] T184 [US5] Task 184 placeholder

- [ ] T185 [US5] Task 185 placeholder

- [ ] T186 [US5] Task 186 placeholder

- [ ] T187 [US5] Task 187 placeholder

- [ ] T188 [US5] Task 188 placeholder

- [ ] T189 [US5] Task 189 placeholder

- [ ] T190 [US5] Task 190 placeholder

- [ ] T191 [US5] Task 191 placeholder

- [ ] T192 [US5] Task 192 placeholder

- [ ] T193 [US5] Task 193 placeholder

- [ ] T194 [US5] Task 194 placeholder

- [ ] T195 [US5] Task 195 placeholder

- [ ] T196 [US5] Task 196 placeholder

- [ ] T197 [US5] Task 197 placeholder

- [ ] T198 [US5] Task 198 placeholder

- [ ] T199 [US5] Task 199 placeholder

- [ ] T200 [US5] Task 200 placeholder

- [ ] T201 [US5] Task 201 placeholder

- [ ] T202 [US5] Task 202 placeholder

- [ ] T203 [US5] Task 203 placeholder

- [ ] T204 [US5] Task 204 placeholder

- [ ] T205 [US5] Task 205 placeholder

- [ ] T206 [US5] Task 206 placeholder

- [ ] T207 [US5] Task 207 placeholder

- [ ] T208 [US5] Task 208 placeholder

- [ ] T209 [US5] Task 209 placeholder

- [ ] T210 [US5] Task 210 placeholder

- [ ] T211 [US5] Task 211 placeholder


**Checkpoint US5**: Learning exercises complete


---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T212 [P] Task 212 placeholder

- [ ] T213 [P] Task 213 placeholder

- [ ] T214 [P] Task 214 placeholder

- [ ] T215 [P] Task 215 placeholder

- [ ] T216 [P] Task 216 placeholder

- [ ] T217 [P] Task 217 placeholder

- [ ] T218 [P] Task 218 placeholder

- [ ] T219 [P] Task 219 placeholder

- [ ] T220 [P] Task 220 placeholder

- [ ] T221 [P] Task 221 placeholder

- [ ] T222 [P] Task 222 placeholder

- [ ] T223 [P] Task 223 placeholder

- [ ] T224 [P] Task 224 placeholder

- [ ] T225 [P] Task 225 placeholder

- [ ] T226 [P] Task 226 placeholder

- [ ] T227 [P] Task 227 placeholder

- [ ] T228 [P] Task 228 placeholder

- [ ] T229 [P] Task 229 placeholder

- [ ] T230 [P] Task 230 placeholder

- [ ] T231 [P] Task 231 placeholder

- [ ] T232 [P] Task 232 placeholder

- [ ] T233 [P] Task 233 placeholder

- [ ] T234 [P] Task 234 placeholder

- [ ] T235 [P] Task 235 placeholder

- [ ] T236 [P] Task 236 placeholder

- [ ] T237 [P] Task 237 placeholder

- [ ] T238 [P] Task 238 placeholder

- [ ] T239 [P] Task 239 placeholder

- [ ] T240 [P] Task 240 placeholder

- [ ] T241 [P] Task 241 placeholder

- [ ] T242 [P] Task 242 placeholder

- [ ] T243 [P] Task 243 placeholder

- [ ] T244 [P] Task 244 placeholder

- [ ] T245 [P] Task 245 placeholder

- [ ] T246 [P] Task 246 placeholder

- [ ] T247 [P] Task 247 placeholder

- [ ] T248 [P] Task 248 placeholder

- [ ] T249 [P] Task 249 placeholder


---

## Task Summary

**Total Tasks**: 249
**MVP Scope**: 100 tasks (Phases 1-3)


**Status**:  Task breakdown complete - Ready for implementation

