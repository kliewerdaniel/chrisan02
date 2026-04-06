using Microsoft.AspNetCore.Mvc;
using ChrisCompanion.Models;
using ChrisCompanion.Services;
using System.Text;

namespace ChrisCompanion.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    private readonly DatabaseService _db;
    private readonly IMemoryService _memoryService;
    private readonly IConversationService _conversationService;
    private readonly IConfiguration _configuration;

    public HealthController(
        DatabaseService db,
        IMemoryService memoryService,
        IConversationService conversationService,
        IConfiguration configuration)
    {
        _db = db;
        _memoryService = memoryService;
        _conversationService = conversationService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealth()
    {
        var llamaEndpoint = _configuration["LlamaCpp:Endpoint"] ?? "http://localhost:8080/completion";
        bool llamaReachable;
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var response = await client.GetAsync(llamaEndpoint.Replace("/completion", ""));
            llamaReachable = response.IsSuccessStatusCode;
        }
        catch
        {
            llamaReachable = false;
        }

        var voiceFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "chris.wav");
        var voicePresent = System.IO.File.Exists(voiceFile);

        var messages = await _db.GetMessageCountAsync();
        var memories = _memoryService.GetMemories().Count;

        return Ok(new HealthStatus
        {
            Status = (llamaReachable) ? "ok" : "degraded",
            Memories = memories,
            Messages = messages,
            LlamaReachable = llamaReachable,
            VoiceFilePresent = voicePresent
        });
    }

    [HttpGet("context")]
    public IActionResult GetContext()
    {
        var context = _conversationService.GetContextInfo();
        return Ok(context);
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportConversation()
    {
        var messages = await _db.GetMessagesAsync();
        var sb = new StringBuilder();

        foreach (var msg in messages)
        {
            var timestamp = DateTimeOffset.FromUnixTimeSeconds((long)msg.Timestamp).LocalDateTime.ToString("HH:mm");
            var role = msg.Role == "user" ? "User" : "Assistant";
            sb.AppendLine($"[{timestamp}] {role}: {msg.Content}");
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return base.File(bytes, "text/plain", "conversation.txt");
    }

    [HttpDelete("reset")]
    public async Task<IActionResult> Reset()
    {
        await _conversationService.ClearMessagesAsync();
        return Ok(new { status = "ok" });
    }
}
