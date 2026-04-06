using ChrisCompanion.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .MinimumLevel.Information()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();

// CORS for Angular development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// HTTP client for llama.cpp
builder.Services.AddHttpClient<ILlmService, LlmService>(client =>
{
    var endpoint = builder.Configuration["LlamaCpp:Endpoint"] ?? "http://localhost:8080/completion";
    var baseUri = endpoint.Replace("/completion", "");
    client.BaseAddress = new Uri(baseUri);
    client.Timeout = TimeSpan.FromSeconds(int.Parse(builder.Configuration["LlamaCpp:TimeoutSeconds"] ?? "30"));
});

// Register all services
builder.Services.AddSingleton<ITtsSidecarService, TtsSidecarService>();
builder.Services.AddHostedService(sp => (TtsSidecarService)sp.GetRequiredService<ITtsSidecarService>());
builder.Services.AddSingleton<IMemoryService, MemoryService>();
builder.Services.AddSingleton<IPersonaService, PersonaService>();
builder.Services.AddSingleton<IConversationService, ConversationService>();
builder.Services.AddSingleton<IAutoModeService, ChrisCompanion.Services.AutoModeService>();
builder.Services.AddSingleton<DatabaseService>();

var app = builder.Build();

// Ensure audio_outputs directory exists
var audioDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "audio_outputs");
Directory.CreateDirectory(audioDir);

// Configure middleware - CORS always enabled for Angular dev
app.UseCors("AllowAngularDev");

app.UseHttpsRedirection();

// Static files for Angular and audio
app.UseDefaultFiles();
app.UseStaticFiles();

// Serve audio files
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "audio_outputs")),
    RequestPath = "/audio"
});

app.UseAuthorization();
app.MapControllers();

// Fallback to index.html for Angular SPA routing
app.MapFallbackToFile("index.html");

app.Run();
