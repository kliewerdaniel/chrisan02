using ChrisCompanion.Models;
using System.Text;
using System.Text.Json;

namespace ChrisCompanion.Services;

public interface IConversationService
{
    Task<List<Message>> GetMessagesAsync();
    Task SaveMessageAsync(string role, string content);
    Task ClearMessagesAsync();
    Task<string> BuildPromptAsync(string userMessage, string systemPrompt);
    Task<string> SummarizeIfNeededAsync(string systemPrompt, ILlmService llmService);
    ContextInfo GetContextInfo();
    int GetTurnCount();
    void IncrementTurnCount();
    string BuildAutoModePrompt(List<Message> messages, bool continueTopic);
}

public class ConversationService : IConversationService
{
    private readonly DatabaseService _db;
    private readonly ILogger<ConversationService> _logger;
    private int _turnCount = 0;
    private string? _summary;
    private const int MaxTokens = 3072;

    public ConversationService(DatabaseService db, ILogger<ConversationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<Message>> GetMessagesAsync()
    {
        return await _db.GetMessagesAsync();
    }

    public async Task SaveMessageAsync(string role, string content)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        await _db.SaveMessageAsync(role, content, timestamp);
    }

    public async Task ClearMessagesAsync()
    {
        await _db.ClearMessagesAsync();
        _turnCount = 0;
        _summary = null;
    }

    public async Task<string> BuildPromptAsync(string userMessage, string systemPrompt)
    {
        var messages = await GetMessagesAsync();
        var sb = new StringBuilder();

        sb.AppendLine($"<start_of_turn>user\n{systemPrompt}\n\nConversation history:<end_of_turn>");

        var recentMessages = messages.TakeLast(20).ToList();

        foreach (var msg in recentMessages)
        {
            var role = msg.Role == "user" ? "user" : "model";
            sb.AppendLine($"\n<start_of_turn>{role}\n{msg.Content}<end_of_turn>");
        }

        sb.AppendLine($"\n<start_of_turn>user\n{userMessage}<end_of_turn>");
        sb.Append("\n<start_of_turn>model\n");

        var prompt = sb.ToString();
        var estimatedTokens = LlmService.EstimateTokenCount(prompt);

        if (estimatedTokens > MaxTokens)
        {
            var targetLength = MaxTokens * 4;
            if (prompt.Length > targetLength)
            {
                prompt = prompt.Substring(prompt.Length - targetLength);
                var firstNewline = prompt.IndexOf('\n');
                if (firstNewline > 0)
                    prompt = prompt.Substring(firstNewline + 1);
            }
        }

        return prompt;
    }

    public async Task<string> SummarizeIfNeededAsync(string systemPrompt, ILlmService llmService)
    {
        var messages = await GetMessagesAsync();
        var messageCount = messages.Count;

        if (messageCount > 20 && _turnCount % 10 == 0 && _turnCount > 0)
        {
            return await SummarizeAsync(messages, systemPrompt, llmService);
        }

        var contextInfo = GetContextInfo();
        if (contextInfo.Level == "high")
        {
            return await SummarizeAsync(messages, systemPrompt, llmService);
        }

        return string.Empty;
    }

    private async Task<string> SummarizeAsync(List<Message> messages, string systemPrompt, ILlmService llmService)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Summarize the key facts and context from this conversation. Be concise.");
            sb.AppendLine();
            foreach (var msg in messages.Take(10))
            {
                sb.AppendLine($"{msg.Role}: {msg.Content}");
            }

            var summary = await llmService.GetCompletionAsync(sb.ToString(), temperature: 0.3f, maxTokens: 200);
            if (!string.IsNullOrEmpty(summary))
            {
                _summary = summary;
                _logger.LogInformation("Conversation summarized");
            }

            return summary;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Summarization failed");
            return string.Empty;
        }
    }

    public ContextInfo GetContextInfo()
    {
        var messages = GetMessagesAsync().Result;
        var sb = new StringBuilder();
        foreach (var msg in messages.TakeLast(20))
        {
            sb.AppendLine($"{msg.Role}: {msg.Content}");
        }

        var used = LlmService.EstimateTokenCount(sb.ToString());
        var pct = Math.Min(100.0, (double)used / MaxTokens * 100);
        var level = pct < 60 ? "low" : pct < 85 ? "medium" : "high";

        return new ContextInfo
        {
            Used = used,
            Max = MaxTokens,
            Pct = Math.Round(pct, 1),
            Level = level
        };
    }

    public int GetTurnCount() => _turnCount;

    public void IncrementTurnCount() => _turnCount++;

    public string BuildAutoModePrompt(List<Message> messages, bool continueTopic)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are in auto mode. The user hasn't messaged in a while. Send a natural, warm, proactive message.");

        if (continueTopic && messages.Count > 0)
        {
            var lastMessages = messages.TakeLast(4);
            sb.AppendLine();
            sb.AppendLine("Continue the previous conversation topic naturally:");
            foreach (var msg in lastMessages)
            {
                sb.AppendLine($"{msg.Role}: {msg.Content}");
            }
        }
        else
        {
            var modes = new[]
            {
                "Ask how their day is going in a warm way",
                "Share a brief thoughtful observation",
                "Ask about something they mentioned caring about",
                "Send a gentle check-in message",
                "Share a short encouraging message",
                "Ask if they want to continue a previous topic",
                "Send a warm, casual greeting"
            };
            var random = new Random();
            sb.AppendLine($"Mode: {modes[random.Next(modes.Length)]}");
        }

        sb.AppendLine("\nKeep it under 120 characters. Be natural and conversational. No need for a response.");
        return sb.ToString();
    }
}
