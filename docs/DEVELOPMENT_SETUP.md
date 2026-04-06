# Development Setup Guide

Step-by-step guide to get the full system running locally for development.

## Prerequisites

Install these first:

1. **.NET 8 SDK**
   ```bash
   # Verify installation
   dotnet --version
   ```

2. **Python 3.11+**
   ```bash
   # Verify installation
   python3 --version
   ```

3. **Node.js 20+**
   ```bash
   # Verify installation
   node --version
   ```

4. **llama.cpp server**
   Running locally at `localhost:8080` with a Gemma chat format model loaded.

---

## Step 1: Clone Repository

```bash
git clone <repository-url>
cd chris04
```

---

## Step 2: Install Python Dependencies (for TTS sidecar)

```bash
pip install mlx-audio soundfile numpy
```

**Note**: mlx-audio only works on Apple Silicon macOS.

---

## Step 3: Voice Reference File

Place your 10-30 second voice reference file named `chris.wav` in the repository root.

If you don't have a voice file:
- The system will automatically use Qwen3-TTS default voice
- Voice cloning features will be disabled
- Everything else works exactly the same

---

## Step 4: Run llama.cpp Server

Start your local llama.cpp server on port 8080:

```bash
./server -m models/gemma-2-9b-it-Q4_K_M.gguf -c 4096
```

**Requirements**:
- Gemma chat format model
- 4096 context window
- Server running at http://localhost:8080

---

## Step 5: Run ASP.NET Core Backend

```bash
cd ChrisCompanion
dotnet restore
dotnet run
```

✅ Backend starts on `http://localhost:5000`
✅ Automatically spawns Python TTS sidecar process
✅ Initializes SQLite database
✅ Creates `audio_outputs/` directory if missing

---

## Step 6: Run Angular Frontend

```bash
cd chris-companion
npm install
ng serve
```

✅ Frontend starts on `http://localhost:4200`
✅ Hot reload enabled for development
✅ CORS configured automatically for port 4200

---

## Verify Everything is Working

1. Open `http://localhost:4200` in your browser
2. Check the health indicator in the top right corner:
   - ✅ Green = All systems operational
   - 🟡 Yellow = Partial functionality
   - 🔴 Red = Critical issues

3. Send a test message. You should receive:
   - Text response
   - Audio playback starts automatically
   - System remembers facts you tell it

---

## Production Build

To build for production deployment:

```bash
# Build Angular frontend
cd chris-companion
ng build --configuration production --output-path ../ChrisCompanion/wwwroot

# Run .NET backend
cd ../ChrisCompanion
dotnet run --configuration Release
```

✅ Full application runs on `http://localhost:5000`
✅ No separate frontend server required
✅ All static files served directly from .NET

---

## Troubleshooting

### Common Issues

| Issue | Solution |
|-------|----------|
| TTS not working | Check Python dependencies, ensure you're on Apple Silicon |
| No LLM responses | Verify llama.cpp server is running on port 8080 |
| CORS errors | Check Program.cs CORS configuration for development |
| Database errors | Delete `companion.db` file, it will be recreated automatically |
| Memory extraction not working | Verify regex patterns are correctly ported |
| Auto mode not sending messages | Ensure auto mode is enabled and you wait 4+ seconds |

### Logs
- All backend logs available in console output
- TTS sidecar logs are redirected to .NET logs
- LLM request logs show prompt size and generation time

---

## Ports Reference

| Service | Port |
|---------|------|
| Angular Dev Server | 4200 |
| ASP.NET Core API | 5000 |
| llama.cpp Server | 8080 |