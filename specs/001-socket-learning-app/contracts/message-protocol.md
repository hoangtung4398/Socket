# Message Protocol Contract

**Version**: 1.0.0  
**Protocol**: TCP with UTF-8 text encoding  
**Transport**: Text-based with newline delimiters

## Overview

This document defines the wire protocol for communication between Socket Learning Application clients and servers. The protocol is intentionally simple and human-readable to support educational goals.

---

## Connection Lifecycle

### 1. Connection Establishment

**Client → Server: TCP Connect**
```
TCP SYN to server:port
```

**Server → Client: Connection Accepted**
```
CONNECT:OK:server-version:session-id\n
```

**Example**:
```
CONNECT:OK:1.0.0:abc-123-def-456\n
```

### 2. Handshake (Optional)

**Client → Server: Identification**
```
IDENTIFY:display-name\n
```

**Server → Client: Welcome**
```
WELCOME:display-name:connected-clients-count\n
```

**Example**:
```
Client: IDENTIFY:Learner1\n
Server: WELCOME:Learner1:3\n
```

### 3. Connection Termination

**Either → Other: Disconnect Notice**
```
DISCONNECT:reason\n
```

**Examples**:
```
DISCONNECT:user-requested\n
DISCONNECT:idle-timeout\n
DISCONNECT:error\n
```

---

## Message Types

### 1. Text Messages

**Format**: `MSG:sender:content\n`

**Client → Server**:
```
MSG:client:Hello server!\n
```

**Server → Client** (from another client):
```
MSG:client-abc123:Hello from Client 1\n
```

**Server → Client** (from server):
```
MSG:server:Welcome to the learning server\n
```

**Constraints**:
- Content maximum length: 8KB
- Content cannot contain newline characters (must be escaped as `\n`)
- Sender field is automatically set by the sending component

### 2. System Messages

**Format**: `SYS:event-type:details\n`

**Server → Client** (client joined):
```
SYS:client-joined:Client 'Learner2' has connected\n
```

**Server → Client** (client left):
```
SYS:client-left:Client 'Learner2' has disconnected\n
```

**Server → All** (broadcast):
```
SYS:broadcast:Server is shutting down in 30 seconds\n
```

**Server → Client** (error):
```
SYS:error:Message too large (max 8KB)\n
```

### 3. Exercise Commands

**Format**: `EXERCISE:command:exercise-id[:data]\n`

**Client → Server: Start Exercise**
```
EXERCISE:start:01-basic-connection\n
```

**Server → Client: Exercise Started**
```
EXERCISE:started:01-basic-connection:3-checkpoints\n
```

**Client → Server: Submit Checkpoint**
```
EXERCISE:checkpoint:server-listening:true\n
```

**Server → Client: Checkpoint Result**
```
EXERCISE:checkpoint-result:server-listening:passed\n
```

**Server → Client: Exercise Complete**
```
EXERCISE:complete:01-basic-connection:10-minutes\n
```

**Client → Server: Get Exercise List**
```
EXERCISE:list\n
```

**Server → Client: Exercise List**
```
EXERCISE:list:3:01-basic-connection,02-message-exchange,03-multi-client\n
```

### 4. Command Messages

**Format**: `CMD:command[:parameters]\n`

**Client → Server: List Connected Clients**
```
CMD:list-clients\n
```

**Server → Client: Client List**
```
CMD:client-list:3:abc123:Learner1,def456:Learner2,ghi789:Anonymous\n
```

**Client → Server: Get Server Stats**
```
CMD:stats\n
```

**Server → Client: Server Statistics**
```
CMD:stats:uptime=1800,clients=3,messages=47,bytes-sent=12480\n
```

**Client → Server: Ping**
```
CMD:ping:timestamp\n
```

**Server → Client: Pong**
```
CMD:pong:timestamp\n
```

### 5. Error Messages

**Format**: `ERR:error-code:user-friendly-message[:technical-details]\n`

**Server → Client: Connection Limit**
```
ERR:max-clients:Server is at maximum capacity (50 clients):Try again later\n
```

**Server → Client: Invalid Message**
```
ERR:invalid-format:Message format is incorrect:Expected MSG:sender:content\n
```

**Server → Client: Timeout**
```
ERR:timeout:Connection idle for too long:No activity for 300 seconds\n
```

---

## Protocol Rules

### Message Format

1. **All messages end with newline** (`\n`)
2. **Fields separated by colon** (`:`)
3. **UTF-8 encoding** required
4. **Maximum message length**: 8,192 bytes (8KB)
5. **Case-sensitive** message types

### Field Escaping

If a field value contains a colon or newline, it must be escaped:
- Colon: `\:` becomes `\\:`
- Newline: `\n` becomes `\\n`
- Backslash: `\` becomes `\\`

**Example**:
```
MSG:client:This message has a colon\\: and continues here\n
```

### Message Ordering

- Messages are processed **in order of arrival**
- No guaranteed delivery (TCP handles reliability, but application-level failures possible)
- Clients should implement timeouts for responses

### Connection Requirements

- **TCP only** (no UDP in this version)
- **Keep-alive**: Recommended every 60 seconds
- **Idle timeout**: 300 seconds (5 minutes) of no activity
- **Connection timeout**: 30 seconds for initial connection

---

## Example Message Flows

### Basic Conversation

```
# Connection
Client → Server: [TCP Connect]
Server → Client: CONNECT:OK:1.0.0:abc123\n
Client → Server: IDENTIFY:Learner1\n
Server → Client: WELCOME:Learner1:1\n

# Messaging
Client → Server: MSG:client:Hello!\n
Server → Client: MSG:server:Hello Learner1! Welcome to the learning server.\n
Client → Server: MSG:client:Testing 123\n
Server → Client: MSG:server:Message received\n

# Disconnection
Client → Server: DISCONNECT:user-requested\n
Server → Client: DISCONNECT:goodbye\n
[TCP Close]
```

### Multi-Client Scenario

```
# Client 1 connects
Client1 → Server: [TCP Connect]
Server → Client1: CONNECT:OK:1.0.0:c1\n
Client1 → Server: IDENTIFY:Alice\n
Server → Client1: WELCOME:Alice:1\n

# Client 2 connects
Client2 → Server: [TCP Connect]
Server → Client2: CONNECT:OK:1.0.0:c2\n
Server → Client1: SYS:client-joined:Client 'Anonymous' has connected\n
Client2 → Server: IDENTIFY:Bob\n
Server → Client2: WELCOME:Bob:2\n
Server → Client1: SYS:client-updated:Client 'Anonymous' is now 'Bob'\n

# Client 1 broadcasts message
Client1 → Server: MSG:client:Hello everyone!\n
Server → Client2: MSG:c1:Hello everyone!\n
Server → Client1: MSG:server:Message sent to 1 client(s)\n

# Client 2 disconnects
Client2 → Server: DISCONNECT:user-requested\n
Server → Client1: SYS:client-left:Client 'Bob' has disconnected\n
```

### Exercise Flow

```
# Start exercise
Client → Server: EXERCISE:list\n
Server → Client: EXERCISE:list:3:01-basic-connection,02-message-exchange,03-multi-client\n
Client → Server: EXERCISE:start:01-basic-connection\n
Server → Client: EXERCISE:started:01-basic-connection:3-checkpoints\n

# Complete checkpoints
Client → Server: EXERCISE:checkpoint:server-listening:true\n
Server → Client: EXERCISE:checkpoint-result:server-listening:passed\n
Client → Server: EXERCISE:checkpoint:client-connected:true\n
Server → Client: EXERCISE:checkpoint-result:client-connected:passed\n
Client → Server: EXERCISE:checkpoint:handshake-complete:true\n
Server → Client: EXERCISE:checkpoint-result:handshake-complete:passed\n

# Exercise complete
Server → Client: EXERCISE:complete:01-basic-connection:08-minutes\n
```

---

## Error Handling

### Connection Errors

| Situation | Server Response | Client Action |
|-----------|----------------|---------------|
| Max clients reached | `ERR:max-clients:...` | Display error, retry later |
| Invalid protocol | `ERR:invalid-protocol:...` | Display error, check version |
| Timeout | `ERR:timeout:...` | Reconnect or exit |

### Message Errors

| Situation | Server Response | Client Action |
|-----------|----------------|---------------|
| Message too large | `ERR:msg-too-large:...` | Split message or reduce size |
| Invalid format | `ERR:invalid-format:...` | Fix format and resend |
| Unknown command | `ERR:unknown-cmd:...` | Check command syntax |

### Exercise Errors

| Situation | Server Response | Client Action |
|-----------|----------------|---------------|
| Exercise not found | `ERR:exercise-not-found:...` | Display error, show available |
| Prerequisites not met | `ERR:prerequisites:...` | Complete prerequisites first |
| Invalid checkpoint | `ERR:invalid-checkpoint:...` | Check exercise requirements |

---

## Versioning

**Current Version**: 1.0.0

**Version Format**: `MAJOR.MINOR.PATCH`

- **MAJOR**: Incompatible protocol changes
- **MINOR**: Backward-compatible new features
- **PATCH**: Bug fixes and clarifications

**Compatibility**: Clients and servers must have matching MAJOR versions. MINOR/PATCH differences are backward-compatible.

---

## Implementation Notes

### For Server Implementers

1. Use `StreamReader.ReadLineAsync()` for receiving messages
2. Use `StreamWriter.WriteLineAsync()` for sending messages
3. Enable `AutoFlush = true` on StreamWriter for immediate sending
4. Implement message queue for high-frequency scenarios
5. Use `CancellationToken` for graceful shutdown

### For Client Implementers

1. Always append `\n` to messages before sending
2. Set up separate read/write tasks for non-blocking I/O
3. Implement timeout for server responses (recommended: 10 seconds)
4. Handle unexpected disconnections gracefully
5. Validate message format before parsing

### Security Considerations

**This is an educational protocol. NOT for production use.**

- No authentication or authorization
- No encryption (plain text)
- No message signing or validation
- Vulnerable to message injection
- Suitable for trusted networks only (localhost/LAN)

For production applications, consider:
- TLS/SSL for encryption
- Authentication mechanisms
- Message signing and validation
- Rate limiting and DDoS protection
- Input sanitization

---

## Testing Protocol Compliance

### Manual Testing

```bash
# Start server
dotnet run -- server start --port 5000

# Connect with telnet
telnet localhost 5000

# Send messages manually
MSG:client:Test message
EXERCISE:list
CMD:stats
DISCONNECT:done
```

### Automated Testing

Test cases should verify:
1. Correct message format parsing
2. Proper newline termination
3. Field escaping/unescaping
4. Error handling for malformed messages
5. Timeout behavior
6. Multi-client message routing
7. Exercise checkpoint validation

---

## Message Type Summary

| Prefix | Purpose | Direction | Example |
|--------|---------|-----------|---------|
| `CONNECT` | Connection established | Server → Client | `CONNECT:OK:1.0.0:abc123` |
| `IDENTIFY` | Client identification | Client → Server | `IDENTIFY:Learner1` |
| `WELCOME` | Welcome message | Server → Client | `WELCOME:Learner1:3` |
| `MSG` | Text message | Both | `MSG:sender:content` |
| `SYS` | System notification | Server → Client | `SYS:client-joined:details` |
| `EXERCISE` | Exercise operations | Both | `EXERCISE:start:01-basic` |
| `CMD` | Control commands | Both | `CMD:stats` |
| `ERR` | Error message | Server → Client | `ERR:code:message` |
| `DISCONNECT` | Connection closing | Both | `DISCONNECT:reason` |

---

## References

- See `data-model.md` for C# model definitions
- See `quickstart.md` for implementation examples
- See `research.md` for protocol design decisions
