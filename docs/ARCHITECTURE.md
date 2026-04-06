# Full System Architecture

This document describes every layer of the system in precise detail.

## Layer 1: Angular 18+ Frontend

### Characteristics
- Standalone components only (no NgModules)
- SCSS styling
- Client-side rendering only (SSR disabled)
- Runs on port 4200 in development
- Built output placed in .NET wwwroot/ folder for production

### Responsibilities
- Render conversation UI
- Handle user input
- Manage audio playback queue
- Poll for auto mode messages
- Display memory and persona management panels
- Show system health and context usage status

### Deployment
- **Development**: `ng serve` runs separate dev server with hot reload
- **Production**: Static files served directly from ASP.NET Core

---

## Layer 2: ASP.NET Core Web API (.NET 8)

### Core Services
| Service | Responsibilities |
|---------|------------------|
| `ChatController` | Handle chat requests, build prompts, call LLM |
| `MemoryController` | Load, save, delete memories |
| `PersonaController` | Load and update persona configuration |
| `AutoModeController` | Manage auto mode state and polling |
| `HealthController` | System health checks |
| `ConversationService` | Message history, summarization logic, context management |
| `MemoryService` | Memory extraction, validation, persistence |
| `PersonaService` | System prompt building |
| `LlmService` | HTTP client for llama.cpp, prompt assembly |
| `TtsSidecarService` | Process management, IPC with Python sidecar |
| `AutoModeService` | Proactive message generation logic |
| `DatabaseService` | SQLite operations via Dapper |

### Hosted Services
- `TtsSidecarService` implements `IHostedService` - starts on app launch, stops cleanly on shutdown
- Manages lifetime of Python child process

---

## Layer 3: Python TTS Sidecar

### Communication Protocol
- **Transport**: Standard input / standard output (stdin/stdout)
- **Format**: Newline-delimited JSON (one JSON object per line)
- **Concurrency**: Single-threaded, one request at a time

### Request Format
```json
{ "text": "The text to speak" }
```

### Response Format
```json
{ "file": "/absolute/path/to/output.wav" }
```

### Error Format
```json
{ "error": "Description of what went wrong" }
```

### Exit Command
```json
{ "exit": true }
```

### Implementation Rules
✅ Sidecar runs for entire lifetime of the .NET process
✅ No HTTP server, no network sockets
✅ All logging output goes exclusively to stderr
✅ stdout is reserved ONLY for JSON response lines
✅ Processes requests sequentially, one at a time

---

## Layer 4: Persistence

### SQLite Database
- **ORM**: Dapper (micro ORM for simplicity and performance)
- **Database File**: `companion.db` in application root
- **Table Schema**: Exact match with original Python implementation
- **Concurrency**: Proper connection management with using statements

### JSON Files
- `memories.json` - Key/value store of extracted facts
- `persona.json` - Personality configuration
- Both files use atomic write pattern (write to .tmp then rename)
- Files are read/written directly by .NET backend using System.Text.Json

### Static Files
- `audio_outputs/` directory contains generated WAV files
- Served by .NET backend at `/audio/{filename}` route
- Maximum 10 audio files kept, older files automatically cleaned up

---

## Cross-Cutting Concerns

### CORS Configuration
- Development: Allow origins from http://localhost:4200
- Production: No CORS required (Angular served from same origin)

### Logging
- Serilog configured for structured logging
- All exceptions properly caught and logged
- TTS sidecar stderr output redirected to .NET logs

### Error Handling
- All endpoints return appropriate HTTP status codes
- Graceful degradation: system continues operating if TTS or LLM is unavailable
- Fallback responses provided when external services fail