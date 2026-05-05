using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using WebSocketChat.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ChatHub>();

const string CorsPolicy = "AllowVueClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors(CorsPolicy);

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.MapGet("/", () => Results.Ok(new
{
    name = "WebSocketChat.Server",
    websocketEndpoint = "/ws?username=YOUR_NAME"
}));

app.MapGet("/ws", async (HttpContext context, ChatHub hub, string? username) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("Expected a WebSocket request.");
        return;
    }

    var name = string.IsNullOrWhiteSpace(username) ? "Anonymous" : username.Trim();
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await hub.HandleClientAsync(socket, name, context.RequestAborted);
});

app.Run();

namespace WebSocketChat.Server
{
    public sealed record ChatMessage(string Type, string User, string Content, DateTimeOffset SentAt);

    public sealed class ChatHub
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, ChatClient> _clients = new();
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(ILogger<ChatHub> logger)
        {
            _logger = logger;
        }

        public async Task HandleClientAsync(WebSocket socket, string username, CancellationToken cancellationToken)
        {
            var client = new ChatClient(Guid.NewGuid(), username, socket);
            _clients[client.Id] = client;
            _logger.LogInformation("Client {Id} ({User}) connected. Total: {Count}", client.Id, username, _clients.Count);

            await BroadcastAsync(new ChatMessage("system", "system", $"{username} joined the chat", DateTimeOffset.UtcNow), cancellationToken);

            var buffer = new byte[4096];
            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    using var stream = new MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(buffer, cancellationToken);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            break;
                        }
                        stream.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }

                    if (result.MessageType != WebSocketMessageType.Text)
                    {
                        continue;
                    }

                    var text = Encoding.UTF8.GetString(stream.ToArray());
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        continue;
                    }

                    var message = new ChatMessage("chat", username, text, DateTimeOffset.UtcNow);
                    await BroadcastAsync(message, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (WebSocketException ex)
            {
                _logger.LogWarning(ex, "WebSocket error for client {Id}", client.Id);
            }
            finally
            {
                _clients.TryRemove(client.Id, out _);
                _logger.LogInformation("Client {Id} ({User}) disconnected. Total: {Count}", client.Id, username, _clients.Count);

                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                {
                    try
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
                    }
                    catch
                    {
                    }
                }

                await BroadcastAsync(new ChatMessage("system", "system", $"{username} left the chat", DateTimeOffset.UtcNow), CancellationToken.None);
            }
        }

        private async Task BroadcastAsync(ChatMessage message, CancellationToken cancellationToken)
        {
            var payload = JsonSerializer.SerializeToUtf8Bytes(message, ChatJson.Options);
            var segment = new ArraySegment<byte>(payload);

            var tasks = new List<Task>(_clients.Count);
            foreach (var client in _clients.Values)
            {
                if (client.Socket.State != WebSocketState.Open)
                {
                    continue;
                }

                tasks.Add(SendSafelyAsync(client, segment, cancellationToken));
            }

            await Task.WhenAll(tasks);
        }

        private async Task SendSafelyAsync(ChatClient client, ArraySegment<byte> payload, CancellationToken cancellationToken)
        {
            try
            {
                await client.SendLock.WaitAsync(cancellationToken);
                try
                {
                    await client.Socket.SendAsync(payload, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
                }
                finally
                {
                    client.SendLock.Release();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send to client {Id}", client.Id);
            }
        }
    }

    internal sealed class ChatClient
    {
        public ChatClient(Guid id, string username, WebSocket socket)
        {
            Id = id;
            Username = username;
            Socket = socket;
        }

        public Guid Id { get; }
        public string Username { get; }
        public WebSocket Socket { get; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);
    }

    internal static class ChatJson
    {
        public static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }
}
