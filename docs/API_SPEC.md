# API Specification

This document defines every HTTP endpoint implemented by the ASP.NET Core API. The request/response shapes are **exactly identical** to the original Python implementation to ensure the frontend works without modifications.

---

## Common Headers
All request and response bodies use `Content-Type: application/json` unless otherwise specified.

---

## POST /chat
Process a user message and return assistant response with audio URL.

**Request Body:**
```json
{
  "message": "User message text here"
}
```

**Success Response (200 OK):**
```json
{
  "text": "Assistant response text",
  "audio_url": "/audio/abc123def.wav",
  "context": {
    "used": 1245,
    "max": 3072,
    "pct": 40.5,
    "level": "low"
  }
}
```

**Error Responses:**
- `400 Bad Request` - Empty message provided
- `500 Internal Server Error` - Server processing error

**Behavior Notes:**
- Saves user and assistant messages to database
- Runs memory extraction logic on conversation
- Generates audio asynchronously
- Automatically triggers conversation summarization every 10 turns or when context pressure is high
- Retries with strict prompt if LLM returns invalid formatted response

---

## GET /memories
Retrieve all stored memories.

**Success Response (200 OK):**
```json
{
  "NAME": "Daniel",
  "AGE": "32",
  "CITY": "Chicago",
  "JOB": "Software Engineer"
}
```

Returns empty object `{}` if no memories exist or file is corrupted.

---

## PUT /memories
Replace all memories with provided object.

**Request Body:**
```json
{
  "memories": {
    "KEY1": "value1",
    "KEY2": "value2"
  }
}
```

**Success Response (200 OK):**
```json
{ "status": "ok" }
```

---

## DELETE /memories
Clear all stored memories.

**Success Response (200 OK):**
```json
{ "status": "ok" }
```

---

## GET /persona
Retrieve current persona configuration.

**Success Response (200 OK):**
```json
{
  "name": "Chris",
  "personality_traits": ["warm", "thoughtful", "calm"],
  "background": "A close friend who listens deeply.",
  "speaking_rules": ["rule 1", "rule 2"],
  "example_phrases": ["example 1", "example 2"]
}
```

---

## PUT /persona
Update persona configuration.

**Request Body:**
```json
{
  "persona": {
    "name": "Chris",
    "personality_traits": [],
    "background": "",
    "speaking_rules": [],
    "example_phrases": []
  }
}
```

**Success Response (200 OK):**
```json
{ "status": "ok" }
```

**Behavior Notes:**
- Rebuilds system prompt immediately after update
- Uses atomic write pattern for file storage

---

## DELETE /reset
Reset conversation state.

**Success Response (200 OK):**
```json
{ "status": "ok" }
```

**Behavior:**
- Deletes all messages from database
- Clears cached conversation summary
- Resets turn counter to 0

---

## GET /export
Download full conversation history as plain text file.

**Success Response (200 OK):**
- `Content-Type: text/plain`
- `Content-Disposition: attachment; filename=conversation.txt`
- Body contains timestamped conversation lines:
  ```
  [14:32] User: Hello
  [14:32] Assistant: Hi there!
  ```

---

## GET /health
System health status.

**Success Response (200 OK):**
```json
{
  "status": "ok",
  "memories": 42,
  "messages": 127,
  "llama_reachable": true,
  "voice_file_present": true
}
```

---

## GET /context
Current context window usage.

**Success Response (200 OK):**
```json
{
  "used": 1823,
  "max": 3072,
  "pct": 59.4,
  "level": "medium"
}
```

**Context Levels:**
- `low` - < 60% full
- `medium` - 60% - 85% full
- `high` - > 85% full

---

## POST /auto-mode
Enable or disable auto mode.

**Request Body:**
```json
{
  "enabled": true
}
```

**Success Response (200 OK):**
```json
{
  "enabled": true
}
```

---

## GET /auto-mode/poll
Poll for auto mode proactive messages.

**Success Response (200 OK):**
```json
{
  "message": "How was your meeting today?",
  "audio_url": "/audio/def456ghi.wav"
}
```

Returns `{"message": null}` if:
- Auto mode is disabled
- Less than 4 seconds have passed since last message
- No proactive message was generated

**Behavior Notes:**
- Only returns message after 4 seconds of silence
- 50% chance to continue previous conversation topic
- 7 different proactive modes selected randomly
- Generated message is saved to conversation history

---

## GET /audio/{filename}
Static file serving for generated audio files.

**Success Response (200 OK):**
- Returns WAV audio file
- `Content-Type: audio/wav`
- `Accept-Ranges: bytes`

---

## Endpoint Summary Table

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/chat` | Send user message |
| GET | `/memories` | Get all memories |
| PUT | `/memories` | Update all memories |
| DELETE | `/memories` | Clear all memories |
| GET | `/persona` | Get persona config |
| PUT | `/persona` | Update persona config |
| DELETE | `/reset` | Reset conversation |
| GET | `/export` | Download conversation |
| GET | `/health` | System health status |
| GET | `/context` | Context usage |
| POST | `/auto-mode` | Toggle auto mode |
| GET | `/auto-mode/poll` | Poll for auto messages |
| GET | `/audio/{filename}` | Serve audio files |