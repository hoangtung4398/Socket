# Data Model: Socket Learning Application

**Date**: October 30, 2025  
**Phase**: 1 - Design & Contracts  
**Status**: Complete

## Overview

This document defines the core data models for the Socket Learning Application. All models are designed to be serializable for logging, JSON storage, and potential future features. Models align with the entities identified in the feature specification.

---

## Core Domain Models

### 1. SocketConnection

Represents an active TCP connection between client and server.

```csharp
public class SocketConnection
{
    /// <summary>
    /// Unique identifier for this connection
    /// </summary>
    public string ConnectionId { get; init; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// Current state of the connection
    /// </summary>
    public ConnectionState State { get; set; } = ConnectionState.Disconnected;
    
    /// <summary>
    /// Remote endpoint (IP:Port)
    /// </summary>
    public string RemoteEndPoint { get; init; } = string.Empty;
    
    /// <summary>
    /// Local endpoint (IP:Port)
    /// </summary>
    public string LocalEndPoint { get; init; } = string.Empty;
    
    /// <summary>
    /// When the connection was established (UTC)
    /// </summary>
    public DateTime? EstablishedAt { get; set; }
    
    /// <summary>
    /// When the connection was closed (UTC)
    /// </summary>
    public DateTime? ClosedAt { get; set; }
    
    /// <summary>
    /// Duration of the connection
    /// </summary>
    public TimeSpan? Duration => ClosedAt.HasValue && EstablishedAt.HasValue 
        ? ClosedAt.Value - EstablishedAt.Value 
        : EstablishedAt.HasValue 
            ? DateTime.UtcNow - EstablishedAt.Value 
            : null;
    
    /// <summary>
    /// Total bytes sent over this connection
    /// </summary>
    public long BytesSent { get; set; }
    
    /// <summary>
    /// Total bytes received over this connection
    /// </summary>
    public long BytesReceived { get; set; }
    
    /// <summary>
    /// Last error message, if any
    /// </summary>
    public string? LastError { get; set; }
}

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Listening,
    Closing,
    Error
}
```

**Validation Rules**:
- ConnectionId must be unique across the application
- EstablishedAt must be set before any messages can be sent
- RemoteEndPoint format must be "IP:Port"
- State transitions must follow valid flow: Disconnected → Connecting → Connected → Closing → Disconnected

**State Transitions**:
```
Disconnected ──connect()──> Connecting ──success──> Connected
                               │
                               └──fail──> Error ──reset──> Disconnected

Disconnected ──listen()──> Listening ──accept──> Connected
                              │
                              └──stop──> Disconnected

Connected ──disconnect()──> Closing ──complete──> Disconnected
```

---

### 2. Message

Represents a single message transmitted between endpoints.

```csharp
public class Message
{
    /// <summary>
    /// Unique identifier for this message
    /// </summary>
    public string MessageId { get; init; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// The text content of the message
    /// </summary>
    public string Content { get; init; } = string.Empty;
    
    /// <summary>
    /// Identifier of the sender (ConnectionId or "server")
    /// </summary>
    public string SenderId { get; init; } = string.Empty;
    
    /// <summary>
    /// Identifier of the recipient (ConnectionId, "server", or "broadcast")
    /// </summary>
    public string RecipientId { get; init; } = string.Empty;
    
    /// <summary>
    /// When the message was created (UTC)
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    
    /// <summary>
    /// Type of message
    /// </summary>
    public MessageType Type { get; init; } = MessageType.Text;
    
    /// <summary>
    /// Delivery status
    /// </summary>
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    
    /// <summary>
    /// Size of the message in bytes
    /// </summary>
    public int SizeBytes => System.Text.Encoding.UTF8.GetByteCount(Content);
    
    /// <summary>
    /// Connection ID this message was sent over
    /// </summary>
    public string? ConnectionId { get; init; }
}

public enum MessageType
{
    Text,           // Regular text message
    System,         // System notification
    Exercise,       // Exercise submission
    Command,        // Control command
    Error           // Error message
}

public enum DeliveryStatus
{
    Pending,        // Not yet sent
    Sent,           // Successfully sent
    Delivered,      // Acknowledged by recipient
    Failed          // Failed to send
}
```

**Validation Rules**:
- Content must not exceed 8KB (8,192 bytes)
- Content must not be empty for Text messages
- SenderId must match a valid ConnectionId or "server"
- RecipientId must match a valid ConnectionId, "server", or "broadcast"
- Timestamp must not be in the future

**Message Format Examples**:
```
Text:     "Hello from client"
System:   "Client [123abc] connected"
Exercise: "EXERCISE:01:client.ConnectAsync(\"localhost\", 5000)"
Command:  "CMD:DISCONNECT"
Error:    "ERR:Connection timeout - server not responding"
```

---

### 3. ClientSession

Represents an individual client's interaction with the server.

```csharp
public class ClientSession
{
    /// <summary>
    /// Unique session identifier
    /// </summary>
    public string SessionId { get; init; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// The underlying socket connection
    /// </summary>
    public SocketConnection Connection { get; init; } = new();
    
    /// <summary>
    /// Display name for this client (for UI purposes)
    /// </summary>
    public string DisplayName { get; set; } = "Anonymous";
    
    /// <summary>
    /// Messages sent by this client
    /// </summary>
    public List<Message> MessagesSent { get; init; } = new();
    
    /// <summary>
    /// Messages received by this client
    /// </summary>
    public List<Message> MessagesReceived { get; init; } = new();
    
    /// <summary>
    /// When the session started (UTC)
    /// </summary>
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    
    /// <summary>
    /// When the session ended (UTC)
    /// </summary>
    public DateTime? EndedAt { get; set; }
    
    /// <summary>
    /// Total number of messages exchanged
    /// </summary>
    public int TotalMessages => MessagesSent.Count + MessagesReceived.Count;
    
    /// <summary>
    /// Current exercise being worked on
    /// </summary>
    public string? CurrentExerciseId { get; set; }
    
    /// <summary>
    /// Completed exercises
    /// </summary>
    public List<string> CompletedExercises { get; init; } = new();
}
```

**Validation Rules**:
- SessionId must be unique across all active sessions
- Connection must be in Connected state for messages to be exchanged
- DisplayName must be 1-50 characters
- MessagesSent and MessagesReceived lists maintain chronological order
- CurrentExerciseId must reference a valid Exercise.Id if set

---

### 4. Exercise

Represents a learning task with validation criteria.

```csharp
public class Exercise
{
    /// <summary>
    /// Unique identifier for this exercise
    /// </summary>
    public string Id { get; init; } = string.Empty;
    
    /// <summary>
    /// Display title
    /// </summary>
    public string Title { get; init; } = string.Empty;
    
    /// <summary>
    /// Difficulty level
    /// </summary>
    public DifficultyLevel Difficulty { get; init; } = DifficultyLevel.Beginner;
    
    /// <summary>
    /// Detailed description of the exercise
    /// </summary>
    public string Description { get; init; } = string.Empty;
    
    /// <summary>
    /// Step-by-step instructions
    /// </summary>
    public List<string> Instructions { get; init; } = new();
    
    /// <summary>
    /// Validation criteria for completion
    /// </summary>
    public ExerciseValidation Validation { get; init; } = new();
    
    /// <summary>
    /// Hints to help learners
    /// </summary>
    public List<string> Hints { get; init; } = new();
    
    /// <summary>
    /// Estimated completion time
    /// </summary>
    public TimeSpan EstimatedTime { get; init; } = TimeSpan.FromMinutes(15);
    
    /// <summary>
    /// Code examples to help learners
    /// </summary>
    public List<CodeExample> CodeExamples { get; init; } = new();
    
    /// <summary>
    /// Prerequisites (other exercise IDs that should be completed first)
    /// </summary>
    public List<string> Prerequisites { get; init; } = new();
}

public enum DifficultyLevel
{
    Beginner,
    Intermediate,
    Advanced
}

public class ExerciseValidation
{
    /// <summary>
    /// Type of validation to perform
    /// </summary>
    public ValidationType Type { get; init; } = ValidationType.Manual;
    
    /// <summary>
    /// Checkpoints that must be completed
    /// </summary>
    public List<ValidationCheckpoint> Checkpoints { get; init; } = new();
    
    /// <summary>
    /// Whether all checkpoints must pass or just a minimum
    /// </summary>
    public ValidationMode Mode { get; init; } = ValidationMode.All;
    
    /// <summary>
    /// Minimum number of checkpoints required for Mode.Minimum
    /// </summary>
    public int MinimumRequired { get; init; } = 0;
}

public enum ValidationType
{
    Manual,             // User marks as complete
    ConnectionCheck,    // Verify connection established
    MessageExchange,    // Verify messages sent/received
    MultiClient,        // Verify multiple clients connected
    Automated           // Run automated validation
}

public enum ValidationMode
{
    All,        // All checkpoints must pass
    Minimum,    // Minimum number must pass
    Any         // At least one must pass
}

public class ValidationCheckpoint
{
    /// <summary>
    /// Checkpoint identifier
    /// </summary>
    public string Id { get; init; } = string.Empty;
    
    /// <summary>
    /// Description of what this checkpoint validates
    /// </summary>
    public string Description { get; init; } = string.Empty;
    
    /// <summary>
    /// Whether this checkpoint has been completed
    /// </summary>
    public bool IsCompleted { get; set; } = false;
    
    /// <summary>
    /// When this checkpoint was completed
    /// </summary>
    public DateTime? CompletedAt { get; set; }
}

public class CodeExample
{
    /// <summary>
    /// Programming language
    /// </summary>
    public string Language { get; init; } = "csharp";
    
    /// <summary>
    /// Brief description of what this code does
    /// </summary>
    public string Description { get; init; } = string.Empty;
    
    /// <summary>
    /// The actual code
    /// </summary>
    public string Code { get; init; } = string.Empty;
}
```

**Validation Rules**:
- Id must be unique across all exercises
- Title must be 5-100 characters
- Instructions list must not be empty
- EstimatedTime must be between 5 and 60 minutes
- Prerequisites must reference valid Exercise Ids
- All checkpoints must have unique Ids within an exercise

---

## Supporting Models

### 5. ServerConfiguration

Configuration settings for the server.

```csharp
public class ServerConfiguration
{
    /// <summary>
    /// Port to listen on
    /// </summary>
    public int Port { get; init; } = 5000;
    
    /// <summary>
    /// Maximum number of concurrent clients
    /// </summary>
    public int MaxClients { get; init; } = 50;
    
    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int ConnectionTimeoutSeconds { get; init; } = 30;
    
    /// <summary>
    /// Idle timeout in seconds (disconnect if no activity)
    /// </summary>
    public int IdleTimeoutSeconds { get; init; } = 300;
    
    /// <summary>
    /// Maximum message size in bytes
    /// </summary>
    public int MaxMessageSizeBytes { get; init; } = 8192;
    
    /// <summary>
    /// Whether to allow LAN connections (false = localhost only)
    /// </summary>
    public bool AllowLanConnections { get; init; } = false;
}
```

### 6. ClientConfiguration

Configuration settings for the client.

```csharp
public class ClientConfiguration
{
    /// <summary>
    /// Server host to connect to
    /// </summary>
    public string Host { get; init; } = "localhost";
    
    /// <summary>
    /// Server port to connect to
    /// </summary>
    public int Port { get; init; } = 5000;
    
    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int ConnectionTimeoutSeconds { get; init; } = 10;
    
    /// <summary>
    /// Display name for this client
    /// </summary>
    public string DisplayName { get; init; } = "Anonymous";
    
    /// <summary>
    /// Whether to automatically reconnect on disconnect
    /// </summary>
    public bool AutoReconnect { get; init; } = false;
    
    /// <summary>
    /// Reconnection delay in seconds
    /// </summary>
    public int ReconnectDelaySeconds { get; init; } = 5;
}
```

---

## Event Models

### 7. ConnectionEvent

Raised when connection state changes.

```csharp
public class ConnectionEvent
{
    public string ConnectionId { get; init; } = string.Empty;
    public ConnectionState OldState { get; init; }
    public ConnectionState NewState { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? Details { get; init; }
}
```

### 8. MessageEvent

Raised when messages are sent or received.

```csharp
public class MessageEvent
{
    public Message Message { get; init; } = new();
    public MessageEventType EventType { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public enum MessageEventType
{
    Sending,
    Sent,
    Received,
    Failed
}
```

### 9. ExerciseEvent

Raised during exercise progression.

```csharp
public class ExerciseEvent
{
    public string ExerciseId { get; init; } = string.Empty;
    public string SessionId { get; init; } = string.Empty;
    public ExerciseEventType EventType { get; init; }
    public string? CheckpointId { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? Details { get; init; }
}

public enum ExerciseEventType
{
    Started,
    CheckpointCompleted,
    Completed,
    Failed,
    Abandoned
}
```

---

## Relationships

```
SocketConnection ──1:1──> ClientSession
ClientSession ──1:N──> Message (sent)
ClientSession ──1:N──> Message (received)
ClientSession ──N:M──> Exercise (via CompletedExercises)
Exercise ──1:N──> ValidationCheckpoint
Exercise ──1:N──> CodeExample
Exercise ──N:M──> Exercise (via Prerequisites)
```

---

## JSON Serialization Examples

### Exercise JSON (stored in content/exercises/)

```json
{
  "id": "01-basic-connection",
  "title": "Basic Client-Server Connection",
  "difficulty": "Beginner",
  "description": "Learn to establish a TCP connection between client and server",
  "instructions": [
    "Start the server using 'server start --port 5000'",
    "In a new terminal, connect a client using 'client connect localhost 5000'",
    "Observe the connection success messages on both sides",
    "Type a message in the client and press Enter to send it",
    "Verify the server receives and displays your message"
  ],
  "validation": {
    "type": "ConnectionCheck",
    "mode": "All",
    "checkpoints": [
      {
        "id": "server-listening",
        "description": "Server is listening on the specified port"
      },
      {
        "id": "client-connected",
        "description": "Client successfully connected to the server"
      },
      {
        "id": "handshake-complete",
        "description": "Initial handshake message exchanged"
      }
    ]
  },
  "hints": [
    "Make sure to start the server before the client",
    "Use 'localhost' or '127.0.0.1' for the host when testing locally",
    "Check that no other application is using port 5000"
  ],
  "estimatedTime": "00:10:00",
  "codeExamples": [
    {
      "language": "csharp",
      "description": "Basic server setup",
      "code": "var listener = new TcpListener(IPAddress.Any, 5000);\nlistener.Start();\nvar client = await listener.AcceptTcpClientAsync();"
    }
  ],
  "prerequisites": []
}
```

### Session Log JSON

```json
{
  "sessionId": "abc123",
  "connection": {
    "connectionId": "conn456",
    "state": "Connected",
    "remoteEndPoint": "127.0.0.1:54321",
    "localEndPoint": "127.0.0.1:5000",
    "establishedAt": "2025-10-30T10:00:00Z",
    "bytesSent": 1024,
    "bytesReceived": 512
  },
  "displayName": "Learner1",
  "startedAt": "2025-10-30T10:00:00Z",
  "currentExerciseId": "01-basic-connection",
  "completedExercises": [],
  "totalMessages": 5
}
```

---

## Summary

This data model provides:
- **4 core domain models** (SocketConnection, Message, ClientSession, Exercise)
- **2 configuration models** (ServerConfiguration, ClientConfiguration)
- **3 event models** (ConnectionEvent, MessageEvent, ExerciseEvent)
- Clear validation rules for data integrity
- JSON serialization support for persistence
- Strong typing for educational clarity
- Extensibility for future features

All models are designed with immutability where appropriate (using `init` accessors), proper null handling, and clear domain concepts that align with the learning objectives.
