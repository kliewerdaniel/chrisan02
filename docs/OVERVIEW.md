# System Overview

## What is this?
This is a fully local, privacy-focused voice companion application. It runs entirely on your own hardware with no cloud dependencies. The system maintains conversation context, remembers facts about you, speaks with a cloned voice, and can initiate conversations on its own when idle.

## Architecture
```
┌─────────────────┐     ┌────────────────────────┐     ┌──────────────────────┐
│  Angular 18+    │◄────►   ASP.NET Core (.NET 8)  │◄────►  llama.cpp Server   │
│  Frontend       │     │         Backend          │     │  (localhost:8080)   │
└─────────────────┘     └───────────┬──────────────┘     └──────────────────────┘
                                    │
                                    ▼
                          ┌──────────────────────┐
                          │  Python TTS Sidecar  │
                          │  (mlx-audio / Qwen3) │
                          └──────────────────────┘
```

### Two Process Architecture
This system uses a two-process backend architecture:
1. **ASP.NET Core (.NET 8)** - Primary web server handling all API requests, conversation logic, memory management, database operations, and business logic
2. **Python TTS Sidecar** - Separate long-running child process exclusively for speech generation

### Why separate TTS process?
mlx-audio (Apple Silicon optimized TTS library) cannot be hosted or run inside .NET runtime. The only reliable way to integrate it is to run it as a separate Python process and communicate over standard input/output using newline-delimited JSON.

### Communication Flow
1. Angular frontend makes HTTP requests to .NET API on port 5000
2. .NET API handles all business logic, calls llama.cpp at localhost:8080 for LLM completions
3. When speech generation is required, .NET API sends JSON request to Python sidecar via stdin
4. Python sidecar generates audio using mlx-audio, writes WAV file to audio_outputs/ directory
5. Python sidecar returns JSON response with file path via stdout
6. .NET API returns response to Angular with audio URL
7. Angular frontend plays audio sequentially through browser audio API

### Unchanged Components
The following components remain exactly as implemented in the original Python version:
✅ TTS system (mlx-audio + Qwen3-TTS + chris.wav voice reference)
✅ LLM integration (local llama.cpp HTTP server at localhost:8080)
✅ SQLite database schema
✅ memories.json file format and location
✅ persona.json file format and location
✅ All behavioral logic, memory extraction rules, auto mode behavior, and conversation flow