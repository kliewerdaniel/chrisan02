using ChrisCompanion.Models;
using System.Text;
using System.Text.Json;

namespace ChrisCompanion.Services;

public interface IPersonaService
{
    Persona GetPersona();
    Task SavePersonaAsync(Persona persona);
    string BuildSystemPrompt();
}

public class PersonaService : IPersonaService
{
    private readonly string _filePath;
    private readonly ILogger<PersonaService> _logger;
    private readonly IMemoryService _memoryService;

    public PersonaService(ILogger<PersonaService> logger, IMemoryService memoryService)
    {
        _logger = logger;
        _memoryService = memoryService;
        _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persona.json");
        InitializeDefaultPersona();
    }

    private void InitializeDefaultPersona()
    {
        if (!File.Exists(_filePath))
        {
            var defaultPersona = new Persona();
            var tmpPath = _filePath + ".tmp";
            var json = JsonSerializer.Serialize(defaultPersona, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, _filePath, overwrite: true);
        }
    }

    public Persona GetPersona()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new Persona();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<Persona>(json) ?? new Persona();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read persona");
            return new Persona();
        }
    }

    public async Task SavePersonaAsync(Persona persona)
    {
        try
        {
            var tmpPath = _filePath + ".tmp";
            var json = JsonSerializer.Serialize(persona, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(tmpPath, json);
            File.Move(tmpPath, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save persona");
        }
    }

    public string BuildSystemPrompt()
    {
        var persona = GetPersona();
        var memories = _memoryService.FormatMemoriesForPrompt();

        var sb = new StringBuilder();
        sb.AppendLine($"You are {persona.Name}.");
        sb.AppendLine();

        if (persona.PersonalityTraits.Count > 0)
        {
            sb.AppendLine($"Personality: {string.Join(", ", persona.PersonalityTraits)}.");
        }

        if (!string.IsNullOrEmpty(persona.Background))
        {
            sb.AppendLine($"Background: {persona.Background}");
        }

        if (persona.SpeakingRules.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Speaking rules:");
            foreach (var rule in persona.SpeakingRules)
            {
                sb.AppendLine($"- {rule}");
            }
        }

        if (persona.ExamplePhrases.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Example phrases:");
            foreach (var phrase in persona.ExamplePhrases)
            {
                sb.AppendLine($"- {phrase}");
            }
        }

        if (!string.IsNullOrEmpty(memories))
        {
            sb.AppendLine();
            sb.AppendLine("Things you know about the user:");
            sb.AppendLine(memories);
        }

        sb.AppendLine();
        sb.AppendLine("Be warm, natural, and conversational. Keep responses concise.");

        return sb.ToString();
    }
}
