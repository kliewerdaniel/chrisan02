using ChrisCompanion.Models;

namespace ChrisCompanion.Services;

public interface IAutoModeService
{
    void SetEnabled(bool enabled);
    bool IsEnabled();
    void NotifyUserActivity();
    Task<AutoModePollResponse?> PollAsync();
}

public class AutoModeService : IAutoModeService
{
    private readonly IConversationService _conversationService;
    private readonly ILlmService _llmService;
    private readonly ITtsSidecarService _ttsService;
    private readonly IPersonaService _personaService;
    private readonly ILogger<AutoModeService> _logger;
    private readonly int _silenceThresholdSeconds;
    private bool _enabled;
    private DateTime _lastActivity = DateTime.UtcNow;
    private string? _lastAutoMessage;
    private readonly object _lock = new();

    public AutoModeService(
        IConversationService conversationService,
        ILlmService llmService,
        ITtsSidecarService ttsService,
        IPersonaService personaService,
        ILogger<AutoModeService> logger,
        IConfiguration configuration)
    {
        _conversationService = conversationService;
        _llmService = llmService;
        _ttsService = ttsService;
        _personaService = personaService;
        _logger = logger;
        _silenceThresholdSeconds = int.Parse(configuration["AutoMode:SilenceThresholdSeconds"] ?? "4");
    }

    public void SetEnabled(bool enabled)
    {
        lock (_lock)
        {
            _enabled = enabled;
            if (enabled)
                _lastActivity = DateTime.UtcNow;
        }
    }

    public bool IsEnabled()
    {
        lock (_lock)
        {
            return _enabled;
        }
    }

    public void NotifyUserActivity()
    {
        lock (_lock)
        {
            _lastActivity = DateTime.UtcNow;
        }
    }

    public async Task<AutoModePollResponse?> PollAsync()
    {
        if (!_enabled)
            return new AutoModePollResponse { Message = null };

        lock (_lock)
        {
            if ((DateTime.UtcNow - _lastActivity).TotalSeconds < _silenceThresholdSeconds)
                return new AutoModePollResponse { Message = null };
        }

        try
        {
            var messages = await _conversationService.GetMessagesAsync();
            if (messages.Count == 0)
                return new AutoModePollResponse { Message = null };

            var lastMessage = messages.Last();
            if (lastMessage.Role != "assistant")
                return new AutoModePollResponse { Message = null };

            var continueTopic = new Random().NextDouble() < 0.5;
            var prompt = _conversationService.BuildAutoModePrompt(messages, continueTopic);
            var systemPrompt = _personaService.BuildSystemPrompt();
            var fullPrompt = LlmService.BuildGemmaPrompt(systemPrompt, 
                messages.Select(m => (m.Role, m.Content)).ToList(), 3072);
            fullPrompt += $"\n\n{prompt}\n\n<start_of_turn>model\n";

            var response = await _llmService.GetCompletionAsync(fullPrompt, temperature: 0.85f, maxTokens: 120);

            if (string.IsNullOrEmpty(response) || response == _lastAutoMessage)
                return new AutoModePollResponse { Message = null };

            _lastAutoMessage = response;

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            await _conversationService.SaveMessageAsync("assistant", response);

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
                _logger.LogError(ex, "Failed to generate audio for auto mode message");
            }

            lock (_lock)
            {
                _lastActivity = DateTime.UtcNow;
            }

            return new AutoModePollResponse
            {
                Message = response,
                AudioUrl = audioUrl
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auto mode poll failed");
            return new AutoModePollResponse { Message = null };
        }
    }
}
