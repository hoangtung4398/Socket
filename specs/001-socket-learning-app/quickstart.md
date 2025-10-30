# Quickstart Guide: Socket Learning Application

**Version**: 1.0.0  
**Last Updated**: October 30, 2025  
**Target Audience**: Developers implementing the Socket Learning Application

## Overview

This guide provides practical examples and patterns for implementing the Socket Learning Application. Follow the examples to build a working educational socket application in C#.

---

## Prerequisites

- **.NET 8.0 SDK** or later
- **Visual Studio 2022** or **Visual Studio Code** with C# extension
- Basic understanding of async/await in C#
- Familiarity with TCP/IP concepts

---

## Project Setup

### 1. Create Solution Structure

```bash
# Create solution
dotnet new sln -n SocketLearning

# Create core library
dotnet new classlib -n SocketLearning.Core -f net8.0
dotnet sln add SocketLearning.Core/SocketLearning.Core.csproj

# Create CLI application
dotnet new console -n SocketLearning.CLI -f net8.0
dotnet sln add SocketLearning.CLI/SocketLearning.CLI.csproj

# Create test project
dotnet new xunit -n SocketLearning.Core.Tests -f net8.0
dotnet sln add SocketLearning.Core.Tests/SocketLearning.Core.Tests.csproj

# Add project references
cd SocketLearning.CLI
dotnet add reference ../SocketLearning.Core/SocketLearning.Core.csproj

cd ../SocketLearning.Core.Tests
dotnet add reference ../SocketLearning.Core/SocketLearning.Core.csproj
```

### 2. Install Dependencies

```bash
# In SocketLearning.CLI
dotnet add package Spectre.Console

# In SocketLearning.Core.Tests
dotnet add package FluentAssertions
dotnet add package Microsoft.NET.Test.Sdk
```

---

## Core Implementation Examples

### 1. Basic Server Implementation

```csharp
// SocketLearning.Core/Services/SocketServer.cs
using System.Net;
using System.Net.Sockets;
using System.Collections.Concurrent;

namespace SocketLearning.Core.Services;

public class SocketServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly ConcurrentDictionary<string, ClientSession> _clients = new();
    private readonly CancellationTokenSource _cts = new();
    private Task? _listenTask;

    public event EventHandler<ConnectionEvent>? ConnectionChanged;
    public event EventHandler<MessageEvent>? MessageReceived;
    
    public int Port { get; }
    public bool IsListening { get; private set; }
    public int ClientCount => _clients.Count;

    public SocketServer(int port = 5000)
    {
        Port = port;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (IsListening)
            throw new InvalidOperationException("Server is already running");

        _listener.Start();
        IsListening = true;
        
        Console.WriteLine($"Server listening on port {Port}");
        
        // Start accepting clients
        _listenTask = Task.Run(() => AcceptClientsAsync(_cts.Token), cancellationToken);
    }

    private async Task AcceptClientsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken);
                _ = Task.Run(() => HandleClientAsync(tcpClient, cancellationToken), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error accepting client: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken cancellationToken)
    {
        var sessionId = Guid.NewGuid().ToString();
        var session = new ClientSession
        {
            SessionId = sessionId,
            Connection = new SocketConnection
            {
                ConnectionId = sessionId,
                State = ConnectionState.Connected,
                RemoteEndPoint = tcpClient.Client.RemoteEndPoint?.ToString() ?? "unknown",
                LocalEndPoint = tcpClient.Client.LocalEndPoint?.ToString() ?? "unknown",
                EstablishedAt = DateTime.UtcNow
            }
        };

        _clients.TryAdd(sessionId, session);
        OnConnectionChanged(sessionId, ConnectionState.Disconnected, ConnectionState.Connected);

        try
        {
            using var stream = tcpClient.GetStream();
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            using var writer = new StreamWriter(stream, System.Text.Encoding.UTF8) { AutoFlush = true };

            // Send welcome message
            await writer.WriteLineAsync($"CONNECT:OK:1.0.0:{sessionId}");

            // Read messages
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (line == null) break; // Client disconnected

                var message = ParseMessage(line, sessionId);
                if (message != null)
                {
                    OnMessageReceived(message);
                    await ProcessMessageAsync(message, writer, cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Client {sessionId} error: {ex.Message}");
        }
        finally
        {
            _clients.TryRemove(sessionId, out _);
            tcpClient.Close();
            OnConnectionChanged(sessionId, ConnectionState.Connected, ConnectionState.Disconnected);
        }
    }

    private Message? ParseMessage(string line, string sessionId)
    {
        var parts = line.Split(':', 3);
        if (parts.Length < 2) return null;

        var messageType = parts[0] switch
        {
            "MSG" => MessageType.Text,
            "EXERCISE" => MessageType.Exercise,
            "CMD" => MessageType.Command,
            "DISCONNECT" => MessageType.Command,
            _ => MessageType.Text
        };

        return new Message
        {
            Content = parts.Length > 2 ? parts[2] : parts[1],
            SenderId = sessionId,
            Type = messageType,
            ConnectionId = sessionId
        };
    }

    private async Task ProcessMessageAsync(Message message, StreamWriter writer, CancellationToken cancellationToken)
    {
        // Echo message back for now
        await writer.WriteLineAsync($"MSG:server:Received: {message.Content}");
        
        // Broadcast to other clients
        await BroadcastAsync(message, excludeSessionId: message.SenderId);
    }

    public async Task BroadcastAsync(Message message, string? excludeSessionId = null)
    {
        var tasks = _clients.Values
            .Where(s => s.SessionId != excludeSessionId)
            .Select(s => SendToClientAsync(s, message));
        
        await Task.WhenAll(tasks);
    }

    private Task SendToClientAsync(ClientSession session, Message message)
    {
        // Implementation would write to client's stream
        // Simplified for example
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        _cts.Cancel();
        _listener.Stop();
        IsListening = false;
        
        if (_listenTask != null)
            await _listenTask;
    }

    private void OnConnectionChanged(string connectionId, ConnectionState oldState, ConnectionState newState)
    {
        ConnectionChanged?.Invoke(this, new ConnectionEvent
        {
            ConnectionId = connectionId,
            OldState = oldState,
            NewState = newState
        });
    }

    private void OnMessageReceived(Message message)
    {
        MessageReceived?.Invoke(this, new MessageEvent
        {
            Message = message,
            EventType = MessageEventType.Received
        });
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _listener.Stop();
    }
}
```

### 2. Basic Client Implementation

```csharp
// SocketLearning.Core/Services/SocketClient.cs
using System.Net.Sockets;

namespace SocketLearning.Core.Services;

public class SocketClient : IDisposable
{
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private Task? _receiveTask;
    private readonly CancellationTokenSource _cts = new();

    public event EventHandler<ConnectionEvent>? ConnectionChanged;
    public event EventHandler<MessageEvent>? MessageReceived;
    
    public bool IsConnected => _tcpClient?.Connected ?? false;
    public string? SessionId { get; private set; }

    public async Task ConnectAsync(string host, int port, CancellationToken cancellationToken = default)
    {
        if (IsConnected)
            throw new InvalidOperationException("Already connected");

        _tcpClient = new TcpClient();
        
        OnConnectionChanged(ConnectionState.Disconnected, ConnectionState.Connecting);
        
        try
        {
            await _tcpClient.ConnectAsync(host, port, cancellationToken);
            
            var stream = _tcpClient.GetStream();
            _reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            _writer = new StreamWriter(stream, System.Text.Encoding.UTF8) { AutoFlush = true };

            // Read welcome message
            var welcome = await _reader.ReadLineAsync(cancellationToken);
            if (welcome?.StartsWith("CONNECT:OK") == true)
            {
                var parts = welcome.Split(':');
                SessionId = parts.Length > 3 ? parts[3] : null;
                
                OnConnectionChanged(ConnectionState.Connecting, ConnectionState.Connected);
                
                // Start receiving messages
                _receiveTask = Task.Run(() => ReceiveMessagesAsync(_cts.Token), cancellationToken);
            }
            else
            {
                throw new InvalidOperationException("Invalid server response");
            }
        }
        catch
        {
            OnConnectionChanged(ConnectionState.Connecting, ConnectionState.Error);
            throw;
        }
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && _reader != null)
            {
                var line = await _reader.ReadLineAsync(cancellationToken);
                if (line == null) break;

                var message = ParseMessage(line);
                if (message != null)
                {
                    OnMessageReceived(message);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Receive error: {ex.Message}");
        }
        finally
        {
            OnConnectionChanged(ConnectionState.Connected, ConnectionState.Disconnected);
        }
    }

    public async Task SendMessageAsync(string content, CancellationToken cancellationToken = default)
    {
        if (!IsConnected || _writer == null)
            throw new InvalidOperationException("Not connected");

        var message = $"MSG:client:{content}";
        await _writer.WriteLineAsync(message);
    }

    private Message? ParseMessage(string line)
    {
        var parts = line.Split(':', 3);
        if (parts.Length < 2) return null;

        return new Message
        {
            Content = parts.Length > 2 ? parts[2] : parts[1],
            SenderId = parts.Length > 1 ? parts[1] : "unknown",
            Type = parts[0] switch
            {
                "MSG" => MessageType.Text,
                "SYS" => MessageType.System,
                "ERR" => MessageType.Error,
                _ => MessageType.Text
            }
        };
    }

    public async Task DisconnectAsync()
    {
        if (_writer != null)
        {
            await _writer.WriteLineAsync("DISCONNECT:user-requested");
        }

        _cts.Cancel();
        
        if (_receiveTask != null)
            await _receiveTask;

        _reader?.Dispose();
        _writer?.Dispose();
        _tcpClient?.Close();
        _tcpClient?.Dispose();
    }

    private void OnConnectionChanged(ConnectionState oldState, ConnectionState newState)
    {
        ConnectionChanged?.Invoke(this, new ConnectionEvent
        {
            ConnectionId = SessionId ?? "unknown",
            OldState = oldState,
            NewState = newState
        });
    }

    private void OnMessageReceived(Message message)
    {
        MessageReceived?.Invoke(this, new MessageEvent
        {
            Message = message,
            EventType = MessageEventType.Received
        });
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _reader?.Dispose();
        _writer?.Dispose();
        _tcpClient?.Dispose();
    }
}
```

### 3. CLI Command Example (using Spectre.Console)

```csharp
// SocketLearning.CLI/Commands/ServerCommand.cs
using Spectre.Console;
using SocketLearning.Core.Services;

namespace SocketLearning.CLI.Commands;

public class ServerCommand
{
    public async Task ExecuteAsync(int port = 5000)
    {
        using var server = new SocketServer(port);
        
        // Subscribe to events
        server.ConnectionChanged += (sender, e) =>
        {
            var color = e.NewState == ConnectionState.Connected ? "green" : "red";
            AnsiConsole.MarkupLine($"[{color}]{e.NewState}[/]: {e.ConnectionId}");
        };

        server.MessageReceived += (sender, e) =>
        {
            AnsiConsole.MarkupLine($"[cyan]MSG[/] from {e.Message.SenderId}: {e.Message.Content}");
        };

        await AnsiConsole.Status()
            .StartAsync("Starting server...", async ctx =>
            {
                await server.StartAsync();
                ctx.Status($"Server running on port {port}");
                ctx.SuccessStatus();
            });

        // Display live status
        await AnsiConsole.Live(CreateStatusTable(server))
            .StartAsync(async ctx =>
            {
                while (true)
                {
                    ctx.UpdateTarget(CreateStatusTable(server));
                    await Task.Delay(1000);
                }
            });
    }

    private static Table CreateStatusTable(SocketServer server)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Property")
            .AddColumn("Value");

        table.AddRow("Status", server.IsListening ? "[green]Listening[/]" : "[red]Stopped[/]");
        table.AddRow("Port", server.Port.ToString());
        table.AddRow("Clients", server.ClientCount.ToString());

        return table;
    }
}
```

---

## Testing Examples

### Unit Test Example

```csharp
// SocketLearning.Core.Tests/Unit/MessageHandlerTests.cs
using FluentAssertions;
using Xunit;

namespace SocketLearning.Core.Tests.Unit;

public class MessageHandlerTests
{
    [Fact]
    public void ParseMessage_ValidTextMessage_ReturnsMessage()
    {
        // Arrange
        var input = "MSG:client:Hello World";
        
        // Act
        var message = MessageParser.Parse(input);
        
        // Assert
        message.Should().NotBeNull();
        message!.Type.Should().Be(MessageType.Text);
        message.Content.Should().Be("Hello World");
        message.SenderId.Should().Be("client");
    }

    [Theory]
    [InlineData("MSG:client:")]
    [InlineData("MSG:client:A")]
    [InlineData("MSG:client:Short message")]
    public void ValidateMessage_ValidContent_ReturnsTrue(string input)
    {
        // Arrange
        var message = MessageParser.Parse(input);
        
        // Act
        var isValid = MessageValidator.Validate(message!);
        
        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateMessage_ContentTooLarge_ReturnsFalse()
    {
        // Arrange
        var largeContent = new string('A', 10000); // 10KB > 8KB limit
        var message = new Message { Content = largeContent };
        
        // Act
        var isValid = MessageValidator.Validate(message);
        
        // Assert
        isValid.Should().BeFalse();
    }
}
```

### Integration Test Example

```csharp
// SocketLearning.Core.Tests/Integration/ClientServerTests.cs
using FluentAssertions;
using Xunit;

namespace SocketLearning.Core.Tests.Integration;

public class ClientServerTests : IAsyncLifetime
{
    private SocketServer? _server;
    private SocketClient? _client;
    private const int TestPort = 5555;

    public async Task InitializeAsync()
    {
        _server = new SocketServer(TestPort);
        await _server.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_client != null)
            await _client.DisconnectAsync();
        
        if (_server != null)
            await _server.StopAsync();
        
        _client?.Dispose();
        _server?.Dispose();
    }

    [Fact]
    public async Task ClientCanConnectToServer()
    {
        // Arrange
        _client = new SocketClient();
        
        // Act
        await _client.ConnectAsync("localhost", TestPort);
        
        // Assert
        _client.IsConnected.Should().BeTrue();
        _client.SessionId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ClientCanSendMessageToServer()
    {
        // Arrange
        _client = new SocketClient();
        await _client.ConnectAsync("localhost", TestPort);
        
        var messageReceived = false;
        _client.MessageReceived += (sender, e) =>
        {
            if (e.Message.Content.Contains("Received"))
                messageReceived = true;
        };
        
        // Act
        await _client.SendMessageAsync("Test message");
        await Task.Delay(100); // Give time for response
        
        // Assert
        messageReceived.Should().BeTrue();
    }

    [Fact]
    public async Task ServerHandlesMultipleClients()
    {
        // Arrange
        var client1 = new SocketClient();
        var client2 = new SocketClient();
        
        // Act
        await client1.ConnectAsync("localhost", TestPort);
        await client2.ConnectAsync("localhost", TestPort);
        
        // Assert
        _server!.ClientCount.Should().Be(2);
        
        // Cleanup
        await client1.DisconnectAsync();
        await client2.DisconnectAsync();
        client1.Dispose();
        client2.Dispose();
    }
}
```

---

## Running the Application

### Start Server

```bash
dotnet run --project SocketLearning.CLI -- server start --port 5000
```

### Connect Client

```bash
dotnet run --project SocketLearning.CLI -- client connect localhost 5000
```

### Run Tests

```bash
dotnet test
```

---

## Common Patterns

### 1. Error Handling Pattern

```csharp
try
{
    await client.ConnectAsync(host, port);
}
catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
{
    AnsiConsole.MarkupLine("[red]Server not responding. Is it running?[/]");
}
catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
{
    AnsiConsole.MarkupLine("[red]Port already in use. Try a different port.[/]");
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine($"[red]Connection error: {ex.Message}[/]");
}
```

### 2. Graceful Shutdown Pattern

```csharp
Console.CancelKeyPress += async (sender, e) =>
{
    e.Cancel = true;
    AnsiConsole.MarkupLine("[yellow]Shutting down gracefully...[/]");
    await server.StopAsync();
};
```

### 3. Message Display Pattern

```csharp
var table = new Table()
    .AddColumn("Time")
    .AddColumn("Sender")
    .AddColumn("Message");

foreach (var msg in messages)
{
    var time = msg.Timestamp.ToString("HH:mm:ss");
    var sender = msg.SenderId == "server" ? "[blue]Server[/]" : "[green]Client[/]";
    table.AddRow(time, sender, msg.Content);
}

AnsiConsole.Write(table);
```

---

## Next Steps

1. **Implement Models**: Create all classes from `data-model.md`
2. **Build Core Services**: Implement SocketServer and SocketClient
3. **Add CLI Commands**: Create interactive commands with Spectre.Console
4. **Write Tests**: Add unit and integration tests
5. **Create Exercises**: Define exercise JSON files in `content/exercises/`
6. **Add Documentation**: Create educational content in `content/docs/`

---

## Resources

- [.NET Socket Programming Guide](https://learn.microsoft.com/en-us/dotnet/api/system.net.sockets)
- [Spectre.Console Documentation](https://spectreconsole.net/)
- [xUnit Documentation](https://xunit.net/)
- [FluentAssertions Documentation](https://fluentassertions.com/)

---

## Troubleshooting

### Common Issues

**Issue**: "Address already in use"
**Solution**: Another application is using the port. Choose a different port or stop the conflicting application.

**Issue**: "Connection refused"
**Solution**: Server is not running. Start the server before connecting clients.

**Issue**: "Tests failing with timeout"
**Solution**: Increase test timeouts or use `IAsyncLifetime` for proper async setup/cleanup.

**Issue**: "Messages not appearing"
**Solution**: Ensure `AutoFlush = true` on StreamWriter or call `FlushAsync()` after writing.

---

For more detailed implementation guidance, see:
- `data-model.md` - Complete model definitions
- `contracts/message-protocol.md` - Message protocol specification
- `research.md` - Architecture decisions and rationale
