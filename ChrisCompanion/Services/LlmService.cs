using System.Text;
using System.Text.Json;

namespace ChrisCompanion.Services;

public interface ILlmService
{
    Task<string> GetCompletionAsync(string prompt, float temperature = 0.7f, int maxTokens = 3072, CancellationToken ct = default);
}

public class LlmService : ILlmService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LlmService> _logger;
    private readonly string _endpoint;
    private readonly int _maxTokens;

    public LlmService(HttpClient httpClient, ILogger<LlmService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _endpoint = configuration["LlamaCpp:Endpoint"] ?? "http://localhost:8080/completion";
        _maxTokens = int.Parse(configuration["LlamaCpp:MaxTokens"] ?? "3072");
    }

    public async Task<string> GetCompletionAsync(string prompt, float temperature = 0.7f, int maxTokens = 3072, CancellationToken ct = default)
    {
        try
        {
            var requestBody = new
            {
                prompt = prompt,
                n_predict = Math.Min(maxTokens, _maxTokens),
                temperature = temperature,
                stop = new[] { "<end_of_turn>", "<start_of_turn>" },
                cache_prompt = true
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var timeoutSeconds = int.Parse(_httpClient.Timeout.TotalSeconds.ToString());
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            var response = await _httpClient.PostAsync(_endpoint, content, cts.Token);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cts.Token);
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("content", out var contentProp))
            {
                var result = contentProp.GetString() ?? string.Empty;
                _logger.LogInformation("LLM response generated ({length} chars)", result.Length);
                return result.Trim();
            }

            _logger.LogWarning("LLM response missing 'content' field");
            return string.Empty;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("LLM request timed out");
            return string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "LLM request failed");
            return string.Empty;
        }
    }

    public static int EstimateTokenCount(string text)
    {
        return text.Length / 4;
    }

    public static string BuildGemmaPrompt(string systemPrompt, List<(string Role, string Content)> messages, int maxTokens = 3072)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<start_of_turn>user\n{systemPrompt}\n\nConversation history:<end_of_turn>");

        var budget = maxTokens;
        var recentMessages = messages.TakeLast(20).ToList();

        for (int i = 0; i < recentMessages.Count; i++)
        {
            var msg = recentMessages[i];
            var role = msg.Role == "user" ? "user" : "model";
            sb.AppendLine($"\n<start_of_turn>{role}\n{msg.Content}<end_of_turn>");
        }

        sb.Append("\n<start_of_turn>model\n");

        var estimatedTokens = EstimateTokenCount(sb.ToString());
        if (estimatedTokens > budget)
        {
            var trimmed = sb.ToString();
            var targetLength = (budget * 4);
            if (trimmed.Length > targetLength)
            {
                trimmed = trimmed.Substring(trimmed.Length - targetLength);
                var firstNewline = trimmed.IndexOf('\n');
                if (firstNewline > 0)
                    trimmed = trimmed.Substring(firstNewline + 1);
                return trimmed;
            }
        }

        return sb.ToString();
    }
}
