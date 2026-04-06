# ASP.NET Core Project Specification

Complete step-by-step setup for the .NET 8 backend project.

## Project Creation

```bash
dotnet new webapi -n ChrisCompanion --framework net8.0
cd ChrisCompanion
```

## Required NuGet Packages

```bash
dotnet add package Dapper
dotnet add package Microsoft.Data.Sqlite
dotnet add package Serilog.AspNetCore
```

## Project Structure

```
ChrisCompanion/
├── Controllers/
│   ├── ChatController.cs
│   ├── MemoryController.cs
│   ├── PersonaController.cs
│   ├── AutoModeController.cs
│   └── HealthController.cs
├── Services/
│   ├── IConversationService.cs
│   ├── ConversationService.cs
│   ├── IMemoryService.cs
│   ├── MemoryService.cs
│   ├── IPersonaService.cs
│   ├── PersonaService.cs
│   ├── ILlmService.cs
│   ├── LlmService.cs
│   ├── ITtsSidecarService.cs
│   ├── TtsSidecarService.cs
│   ├── IAutoModeService.cs
│   ├── AutoModeService.cs
│   └── DatabaseService.cs
├── Models/
│   ├── ChatRequest.cs
│   ├── ChatResponse.cs
│   ├── ContextInfo.cs
│   ├── MemoryUpdate.cs
│   ├── PersonaUpdate.cs
│   ├── AutoModeRequest.cs
│   ├── HealthStatus.cs
│   ├── Message.cs
│   └── Persona.cs
├── wwwroot/
│   └── (Angular build output goes here)
├── Program.cs
├── appsettings.json
└── ChrisCompanion.csproj
```

## Class / Interface List

✅ **Controllers**
- `ChatController` - /chat endpoint
- `MemoryController` - /memories endpoints
- `PersonaController` - /persona endpoints
- `AutoModeController` - /auto-mode endpoints
- `HealthController` - /health, /context, /export, /reset endpoints

✅ **Services**
- `ConversationService` - Message history, summarization, context management
- `MemoryService` - Memory extraction, validation, persistence
- `PersonaService` - System prompt building
- `LlmService` - llama.cpp HTTP client, prompt assembly
- `TtsSidecarService` - IHostedService managing Python child process
- `AutoModeService` - Proactive message generation logic
- `DatabaseService` - SQLite operations via Dapper

✅ **Models / DTOs**
- All request/response types matching API spec
- Domain entities for messages, persona, memories

---

## TtsSidecarService Implementation

Implement as `IHostedService`:

```csharp
public class TtsSidecarService : IHostedService, IDisposable
{
    private Process _process;
    private StreamWriter _stdin;
    private StreamReader _stdout;
    private SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = "../tts_sidecar.py",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        _process = Process.Start(startInfo);
        
        _stdin = _process.StandardInput;
        _stdout = _process.StandardOutput;

        _process.ErrorDataReceived += (sender, e) => 
        {
            if (!string.IsNullOrEmpty(e.Data))
                _logger.LogInformation("[TTS] {Data}", e.Data);
        };
        _process.BeginErrorReadLine();
    }

    public async Task<string> GenerateSpeechAsync(string text)
    {
        await _semaphore.WaitAsync();
        try
        {
            var request = JsonSerializer.Serialize(new { text });
            await _stdin.WriteLineAsync(request);
            await _stdin.FlushAsync();

            var responseLine = await _stdout.ReadLineAsync();
            var response = JsonSerializer.Deserialize<TtsResponse>(responseLine);

            return response.File ?? response.Error;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stdin.WriteLineAsync(JsonSerializer.Serialize(new { exit = true }));
        await _stdin.FlushAsync();
        
        if (!_process.WaitForExit(5000))
            _process.Kill();
    }
}
```

✅ Uses `SemaphoreSlim` to queue requests one at a time
✅ Handles process lifetime
✅ Redirects stderr to .NET logging
✅ Clean shutdown with exit command

---

## LlmService Implementation

✅ POST to `http://localhost:8080/completion`
✅ Exact same payload format as llm.py
✅ Same stop tokens: `<end_of_turn>`, `<start_of_turn>`
✅ Same `build_prompt()` logic with Gemma chat format
✅ Same token counting logic (len(text) // 4)
✅ Same 3072 token budget
✅ Same context pressure calculation

---

## ConversationService Implementation

✅ Summarization trigger: every 10 turns when > 20 messages
✅ Summarization trigger: when context level is "high"
✅ Keep most recent 10 messages when summarizing older history
✅ Same retry logic with strict prompt if LLM returns invalid response
✅ Same validate_speech() validation logic

---

## AutoModeService Implementation

✅ 4 second silence threshold
✅ Exact same 7 proactive modes
✅ 50% chance to continue previous conversation topic
✅ Same temperature settings (0.85 for auto mode)
✅ Same maximum token limit (120 tokens for auto messages)

---

## Database Schema (Dapper)

```sql
CREATE TABLE IF NOT EXISTS conversations (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    role TEXT NOT NULL,
    content TEXT NOT NULL,
    timestamp REAL NOT NULL,
    session_id TEXT NOT NULL DEFAULT 'default'
)
```

✅ Same exact schema as original db.py
✅ Same queries for get_messages, save_message, clear_messages

---

## Program.cs Setup

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS for Angular development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Register all services
builder.Services.AddSingleton<TtsSidecarService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<TtsSidecarService>());
builder.Services.AddSingleton<ILlmService, LlmService>();
builder.Services.AddSingleton<IMemoryService, MemoryService>();
builder.Services.AddSingleton<IPersonaService, PersonaService>();
builder.Services.AddSingleton<IConversationService, ConversationService>();
builder.Services.AddSingleton<IAutoModeService, AutoModeService>();
builder.Services.AddSingleton<DatabaseService>();

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("AllowAngularDev");
}

app.UseHttpsRedirection();

// Static files for Angular and audio
app.UseDefaultFiles();
app.UseStaticFiles(); // Serves wwwroot/ (Angular)

// Serve audio files
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(Directory.GetCurrentDirectory(), "../audio_outputs")),
    RequestPath = "/audio"
});

app.UseAuthorization();
app.MapControllers();

// Fallback to index.html for Angular SPA routing
app.MapFallbackToFile("index.html");

app.Run();
```

---

## appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Urls": "http://localhost:5000",
  "LlamaCpp": {
    "Endpoint": "http://localhost:8080/completion",
    "MaxTokens": 3072,
    "TimeoutSeconds": 30
  },
  "Tts": {
    "SidecarPath": "../tts_sidecar.py",
    "TimeoutSeconds": 25
  },
  "AutoMode": {
    "SilenceThresholdSeconds": 4,
    "PollIntervalSeconds": 4
  }
}
```

---

## Critical Implementation Notes

✅ All JSON serialization uses System.Text.Json
✅ All file operations use atomic write pattern (write to .tmp then rename)
✅ All external calls have proper timeouts
✅ All exceptions are caught and logged
✅ Same exact behavior as original Python implementation
✅ No behavioral changes, no improvements, no optimizations