using Microsoft.AspNetCore.Mvc;
using ChrisCompanion.Models;
using ChrisCompanion.Services;

namespace ChrisCompanion.Controllers;

[ApiController]
[Route("[controller]")]
public class ChatController : ControllerBase
{
    private readonly IConversationService _conversationService;
    private readonly ILlmService _llmService;
    private readonly ITtsSidecarService _ttsService;
    private readonly IMemoryService _memoryService;
    private readonly IPersonaService _personaService;
    private readonly IAutoModeService _autoModeService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IConversationService conversationService,
        ILlmService llmService,
        ITtsSidecarService ttsService,
        IMemoryService memoryService,
        IPersonaService personaService,
        IAutoModeService autoModeService,
        ILogger<ChatController> logger)
    {
        _conversationService = conversationService;
        _llmService = llmService;
        _ttsService = ttsService;
        _memoryService = memoryService;
        _personaService = personaService;
        _autoModeService = autoModeService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> ProcessChat([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message cannot be empty" });

        try
        {
            await _conversationService.SaveMessageAsync("user", request.Message);
            _autoModeService.NotifyUserActivity();

            var systemPrompt = _personaService.BuildSystemPrompt();
            var messages = await _conversationService.GetMessagesAsync();
            var messageList = messages.Select(m => (m.Role, m.Content)).ToList();
            var prompt = LlmService.BuildGemmaPrompt(systemPrompt, messageList, 3072);

            var response = await _llmService.GetCompletionAsync(prompt);

            if (string.IsNullOrEmpty(response))
                response = "I'm sorry, I couldn't process that right now.";

            await _conversationService.SaveMessageAsync("assistant", response);
            _memoryService.ExtractAndSaveMemories(request.Message, response);
            _conversationService.IncrementTurnCount();

            _ = _conversationService.SummarizeIfNeededAsync(systemPrompt, _llmService);

            string? audioUrl = null;
            try
            {
                var audioPath = await _ttsService.GenerateSpeechAsync(response);
                if (!string.IsNullOrEmpty(audioPath))
                {
                    var filename = Path.GetFileName(audioPath);
                    audioUrl = $"/audio/{filename}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate audio");
            }

            var contextInfo = _conversationService.GetContextInfo();

            return Ok(new ChatResponse
            {
                Text = response,
                AudioUrl = audioUrl,
                Context = contextInfo
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat processing failed");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}
