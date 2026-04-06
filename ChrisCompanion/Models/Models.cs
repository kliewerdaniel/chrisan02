using System.Text.Json.Serialization;

namespace ChrisCompanion.Models;

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
}

public class ChatResponse
{
    public string Text { get; set; } = string.Empty;
    [JsonPropertyName("audio_url")]
    public string? AudioUrl { get; set; }
    public ContextInfo? Context { get; set; }
}

public class ContextInfo
{
    public int Used { get; set; }
    public int Max { get; set; }
    public double Pct { get; set; }
    public string Level { get; set; } = string.Empty;
}

public class MemoryUpdate
{
    public Dictionary<string, string> Memories { get; set; } = new();
}

public class PersonaUpdate
{
    public Persona Persona { get; set; } = new();
}

public class AutoModeRequest
{
    public bool Enabled { get; set; }
}

public class HealthStatus
{
    public string Status { get; set; } = string.Empty;
    public int Memories { get; set; }
    public int Messages { get; set; }
    [JsonPropertyName("llama_reachable")]
    public bool LlamaReachable { get; set; }
    [JsonPropertyName("voice_file_present")]
    public bool VoiceFilePresent { get; set; }
}

public class Message
{
    public long Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public double Timestamp { get; set; }
    [JsonPropertyName("session_id")]
    public string SessionId { get; set; } = "default";
}

public class Persona
{
    public string Name { get; set; } = "Chris";
    [JsonPropertyName("personality_traits")]
    public List<string> PersonalityTraits { get; set; } = new() { "warm", "thoughtful", "calm" };
    public string Background { get; set; } = "A close friend who listens deeply.";
    [JsonPropertyName("speaking_rules")]
    public List<string> SpeakingRules { get; set; } = new() { "Keep responses conversational", "Ask follow-up questions naturally" };
    [JsonPropertyName("example_phrases")]
    public List<string> ExamplePhrases { get; set; } = new() { "That makes sense", "Tell me more about that" };
}

public class TtsResponse
{
    public string? File { get; set; }
    public string? Error { get; set; }
}

public class AutoModePollResponse
{
    public string? Message { get; set; }
    [JsonPropertyName("audio_url")]
    public string? AudioUrl { get; set; }
}
