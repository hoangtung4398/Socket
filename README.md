# Socket Learning — Vue + .NET WebSocket Chat Demo

Một demo chat đơn giản để học **WebSocket**. Tin nhắn từ một client sẽ được server broadcast đến **tất cả** client đang kết nối — tức là một phòng chat chung.

- **Server**: ASP.NET Core (.NET 8), dùng trực tiếp `System.Net.WebSockets` (không dùng SignalR để dễ thấy bản chất WebSocket).
- **Client**: Vue 3 + Vite + TypeScript, dùng `WebSocket` API native của trình duyệt.

> **Ghi chú**: Repo này còn chứa thư mục [`specs/001-socket-learning-app`](specs/001-socket-learning-app/) — bản spec lớn hơn cho ứng dụng "Socket Learning" đầy đủ (multiple exercises, checkpoints, server stats…). Demo trong `client/` + `server/` ở đây là **bản tối giản** dành riêng để hiểu cơ chế WebSocket trước khi bắt tay vào spec lớn.

```
┌──────────────┐       WebSocket frames       ┌────────────────────┐
│  Vue Client  │ ◀──────────────────────────▶ │ ASP.NET Core /ws    │
│  (port 5173) │   ws://localhost:5062/ws     │ ChatHub broadcast   │
└──────────────┘                              └────────────────────┘
```

## Cấu trúc thư mục

```
websocket-chat-demo/
├── server/                       # ASP.NET Core WebSocket server
│   ├── Program.cs                # Endpoint /ws + ChatHub
│   ├── WebSocketChat.Server.csproj
│   └── ...
├── client/                       # Vue 3 client
│   ├── src/
│   │   ├── App.vue               # UI chính
│   │   └── composables/useChat.ts# Logic WebSocket gói gọn
│   └── ...
└── WebSocketChat.sln
```

## Yêu cầu

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/) và npm

## Cách chạy

### 1. Server (.NET)

```bash
cd server
dotnet run
```

Server sẽ lắng nghe ở `http://localhost:5062`. Endpoint WebSocket là `ws://localhost:5062/ws?username=<tên>`.

Test nhanh bằng curl (chỉ check endpoint hoạt động):

```bash
curl http://localhost:5062/
# {"name":"WebSocketChat.Server","websocketEndpoint":"/ws?username=YOUR_NAME"}
```

### 2. Client (Vue)

Mở terminal khác:

```bash
cd client
npm install
npm run dev
```

Mở `http://localhost:5173` — nhập tên rồi bắt đầu chat. Mở thêm nhiều tab/khác trình duyệt với tên khác để thấy broadcast hoạt động.

## Cơ chế WebSocket trong demo này

### Handshake (nâng cấp HTTP → WebSocket)

WebSocket bắt đầu bằng một request HTTP **GET** có header `Upgrade: websocket`. Server đồng ý bằng status `101 Switching Protocols`. Sau đó, kết nối TCP được giữ mở và 2 bên gửi/nhận **frame** thay vì request/response.

Ví dụ request mà trình duyệt gửi:

```
GET /ws?username=hoang HTTP/1.1
Host: localhost:5062
Upgrade: websocket
Connection: Upgrade
Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==
Sec-WebSocket-Version: 13
```

Trong code, ASP.NET Core xử lý handshake bằng `app.UseWebSockets()` + `context.WebSockets.AcceptWebSocketAsync()`. Phía client, chỉ cần `new WebSocket("ws://...")` là trình duyệt làm hết.

### Gửi và nhận message

- **Client → Server**: trong `useChat.ts`, hàm `send(content)` gọi `socket.send(content)` — gửi 1 text frame chứa nội dung tin nhắn.
- **Server nhận**: trong `ChatHub.HandleClientAsync`, vòng `while` đọc `WebSocketReceiveResult`. Một message có thể chia thành **nhiều frame** (`EndOfMessage = false` cho frame chưa cuối), nên ta dùng `MemoryStream` ghép lại.
- **Server broadcast**: Sau khi đọc xong message, server tạo object `ChatMessage { type, user, content, sentAt }`, serialize sang JSON, rồi gửi đến **toàn bộ** client trong `ConcurrentDictionary` đang track.
- **Client nhận**: `socket.addEventListener('message', ...)` nhận mỗi frame text, parse JSON, push vào `messages.value` — Vue tự render lại UI.

### Đóng kết nối

- Client đóng: gọi `socket.close(1000, "client closing")` → server thấy `WebSocketMessageType.Close` trong `ReceiveAsync`, thoát vòng lặp, gửi message hệ thống "X left the chat" cho mọi người còn lại.
- Server đóng: gọi `socket.CloseAsync(...)` ở khối `finally`.

### Concurrency

- `ConcurrentDictionary<Guid, ChatClient>` lưu danh sách kết nối — an toàn khi nhiều task add/remove cùng lúc.
- Mỗi `ChatClient` có 1 `SemaphoreSlim` riêng để serialize việc gửi: WebSocket **không cho phép** 2 task gọi `SendAsync` đồng thời lên cùng socket. Khi broadcast, ta lấy semaphore của từng client trước khi gửi.

### Keep-alive

Server cấu hình `KeepAliveInterval = 30s` — ASP.NET Core sẽ tự gửi PING frame định kỳ để giữ kết nối qua proxy/load balancer.

## So sánh với SignalR

SignalR là 1 thư viện .NET cao cấp hơn:
- Tự fallback sang Server-Sent Events / Long polling nếu WebSocket không khả dụng.
- Hỗ trợ "groups", "users", reconnect tự động, gọi method từ client như RPC.
- Trừu tượng hoá frame/handshake — bạn không "thấy" WebSocket nữa.

Demo này cố tình dùng raw WebSocket để bạn thấy rõ cơ chế dưới lớp đó.

## Tuỳ chỉnh URL server

Mặc định client kết nối tới `ws://localhost:5062/ws`. Để đổi, tạo file `client/.env.local`:

```
VITE_WS_URL=ws://your-host:5062/ws
```

## Mở rộng tiếp

- Thêm danh sách user online (gửi event `user_list_changed` khi join/leave).
- Lưu lịch sử chat vào `IMemoryCache` hoặc DB rồi gửi 50 tin gần nhất khi user mới join.
- Phòng chat riêng (`?room=abc`) — tách dictionary thành dict-of-dict theo room.
- Authentication: dùng JWT trong query string, xác thực trước khi `AcceptWebSocketAsync`.
- Compression: bật permessage-deflate để giảm băng thông cho tin nhắn dài.
