using System.Text;
using System.Text.Json;
using ChrisCompanion.Models;

namespace ChrisCompanion.Services;

public interface IMemoryService
{
    Dictionary<string, string> GetMemories();
    Task SaveMemoriesAsync(Dictionary<string, string> memories);
    Task ClearMemoriesAsync();
    void ExtractAndSaveMemories(string userMessage, string assistantResponse);
    string FormatMemoriesForPrompt();
}

public class MemoryService : IMemoryService
{
    private readonly string _filePath;
    private readonly ILogger<MemoryService> _logger;
    private static readonly HashSet<string> AllowedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "NAME", "NICKNAME", "AGE", "BIRTHDAY", "GENDER", "PRONOUNS", "NATIONALITY", "ETHNICITY",
        "CITY", "TOWN", "NEIGHBORHOOD", "STATE", "COUNTRY", "LOCATION", "HOMETOWN", "TIMEZONE",
        "JOB", "OCCUPATION", "PROFESSION", "ROLE", "COMPANY", "EMPLOYER", "INDUSTRY", "FIELD",
        "SCHOOL", "UNIVERSITY", "COLLEGE", "DEGREE", "MAJOR", "GRADUATION_YEAR",
        "CAREER_GOAL", "WORK_STYLE", "WORK_HOURS", "REMOTE", "COWORKER", "BOSS",
        "PARTNER", "SPOUSE", "BOYFRIEND", "GIRLFRIEND", "RELATIONSHIP_STATUS",
        "KIDS", "CHILDREN", "CHILD_NAME", "CHILD_AGE",
        "PARENT", "MOM", "DAD", "SIBLING", "SIBLINGS", "BROTHER", "SISTER",
        "GRANDPARENT", "FRIEND", "BEST_FRIEND", "FAMILY", "LIVING_WITH",
        "PET", "PETS", "DOG", "CAT", "PET_NAME", "PET_BREED",
        "HOBBY", "HOBBIES", "INTEREST", "INTERESTS", "PASSION", "PASTIME",
        "SPORT", "SPORTS_TEAM", "EXERCISE", "FITNESS", "WORKOUT",
        "MUSIC", "MUSIC_GENRE", "FAVORITE_BAND", "FAVORITE_ARTIST", "INSTRUMENT",
        "BOOK", "FAVORITE_BOOK", "FAVORITE_AUTHOR", "GENRE",
        "MOVIE", "FAVORITE_MOVIE", "FAVORITE_SHOW", "TV_SHOW",
        "GAME", "VIDEO_GAME", "BOARD_GAME",
        "TRAVEL", "FAVORITE_PLACE", "BUCKET_LIST", "VISITED",
        "CREATIVE", "ART", "WRITING", "PHOTOGRAPHY", "COOKING", "CRAFTS",
        "COLLECTION", "VOLUNTEERING", "CAUSE",
        "FOOD", "FAVORITE_FOOD", "CUISINE", "DIETARY", "DIET", "ALLERGY", "VEGETARIAN",
        "VEGAN", "DRINK", "COFFEE", "ALCOHOL",
        "PERSONALITY", "VALUE", "VALUES", "BELIEF", "RELIGION", "POLITICS",
        "STRENGTH", "WEAKNESS", "FEAR", "DREAM", "GOAL", "AMBITION",
        "LOVE_LANGUAGE", "COMMUNICATION_STYLE", "INTROVERT", "EXTROVERT",
        "HEALTH", "CONDITION", "MEDICATION", "THERAPY", "MENTAL_HEALTH",
        "SLEEP", "SLEEP_SCHEDULE", "ENERGY", "STRESS", "MOOD", "EMOTION",
        "LIVING_SITUATION", "HOME", "RENT", "OWN", "ROOMMATE",
        "INCOME", "FINANCIAL_GOAL", "DEBT", "SAVINGS",
        "CAR", "TRANSPORT", "COMMUTE",
        "LANGUAGE", "LANGUAGES_SPOKEN",
        "CURRENT_PROJECT", "CURRENT_CHALLENGE", "CURRENT_GOAL", "RECENT_EVENT",
        "UPCOMING_EVENT", "ANNIVERSARY", "WEDDING", "MOVING", "NEW_JOB",
        "LAST_SEEN", "FIRST_CONVERSATION", "NOTE"
    };

    private static readonly string[] SentenceMarkers = {
        "I ", "my ", "me ", "we ", "our ", "you ", "your ", "he ", "she ", "they ",
        "is a", "are a", "was a", "Actually", "Well", "So", "But"
    };

    public MemoryService(ILogger<MemoryService> logger)
    {
        _logger = logger;
        _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "memories.json");
    }

    public Dictionary<string, string> GetMemories()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new Dictionary<string, string>();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read memories");
            return new Dictionary<string, string>();
        }
    }

    public async Task SaveMemoriesAsync(Dictionary<string, string> memories)
    {
        try
        {
            var normalized = new Dictionary<string, string>();
            foreach (var kvp in memories)
            {
                var key = NormalizeKey(kvp.Key);
                if (AllowedKeys.Contains(key) && IsValidValue(kvp.Value))
                {
                    normalized[key] = kvp.Value;
                }
            }

            if (normalized.Count > 100)
            {
                var coreKeys = new HashSet<string> { "NAME", "LAST_SEEN" };
                var nonCore = normalized.Where(k => !coreKeys.Contains(k.Key)).ToList();
                var toRemove = nonCore.Count - 100;
                for (int i = 0; i < toRemove && i < nonCore.Count; i++)
                {
                    normalized.Remove(nonCore[i].Key);
                }
            }

            var tmpPath = _filePath + ".tmp";
            var json = JsonSerializer.Serialize(normalized, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(tmpPath, json);
            File.Move(tmpPath, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save memories");
        }
    }

    public async Task ClearMemoriesAsync()
    {
        try
        {
            var tmpPath = _filePath + ".tmp";
            await File.WriteAllTextAsync(tmpPath, "{}");
            File.Move(tmpPath, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear memories");
        }
    }

    public void ExtractAndSaveMemories(string userMessage, string assistantResponse)
    {
        try
        {
            var memories = GetMemories();
            var extracted = ExtractFromMessage(userMessage);
            foreach (var kvp in extracted)
            {
                memories[kvp.Key] = kvp.Value;
            }

            if (extracted.Count > 0)
            {
                _ = SaveMemoriesAsync(memories);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract memories");
        }
    }

    public string FormatMemoriesForPrompt()
    {
        var memories = GetMemories();
        if (memories.Count == 0)
            return string.Empty;

        var lines = memories.Select(kvp => $"- {kvp.Key}: {kvp.Value}").ToList();
        var sb = new StringBuilder();
        var maxChars = 800;

        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i] + "\n";
            if (sb.Length + line.Length > maxChars)
                break;
            sb.Insert(0, line);
        }

        return sb.ToString().TrimEnd();
    }

    private static string NormalizeKey(string key)
    {
        key = key.Trim()
            .Replace(' ', '_')
            .Replace('-', '_')
            .ToUpperInvariant();
        return new string(key.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
    }

    private static bool IsValidValue(string value)
    {
        if (value.Length < 1 || value.Length > 80)
            return false;

        if (SentenceMarkers.Any(m => value.Contains(m, StringComparison.OrdinalIgnoreCase)))
            return false;

        if (value.Count(c => c == ',') >= 2)
            return false;

        if (value.Length > 20 && value.EndsWith("."))
            return false;

        return true;
    }

    private Dictionary<string, string> ExtractFromMessage(string message)
    {
        var extracted = new Dictionary<string, string>();
        var lower = message.ToLowerInvariant();

        var patterns = new (System.Text.RegularExpressions.Regex Regex, string Key)[]
        {
            (new System.Text.RegularExpressions.Regex(@"my name(?:'s| is) ([A-Za-z]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "NAME"),
            (new System.Text.RegularExpressions.Regex(@"(?:call me|i'm called|i go by) ([A-Za-z]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "NAME"),
            (new System.Text.RegularExpressions.Regex(@"\bi(?:'m| am) (\d{1,3})(?: years? old)?", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "AGE"),
            (new System.Text.RegularExpressions.Regex(@"i live(?:d)? in ([A-Z][a-zA-Z\s]{1,30}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "CITY"),
            (new System.Text.RegularExpressions.Regex(@"(?:grew up in|raised in|my hometown is|originally from) ([A-Z][a-zA-Z\s]{1,30}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "HOMETOWN"),
            (new System.Text.RegularExpressions.Regex(@"my (?:wife|husband|spouse|partner|girlfriend|boyfriend)(?:'s name)? is ([A-Za-z]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "PARTNER"),
            (new System.Text.RegularExpressions.Regex(@"my (?:dog|cat|rabbit|hamster|fish|bird|turtle|snake|lizard|guinea pig)(?:'s name)? is ([A-Za-z]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "PET_NAME"),
            (new System.Text.RegularExpressions.Regex(@"(?:i love|i enjoy|i like|i'm into|i'm passionate about) ([\w\s]{2,30}?)(?:\.|,|$| and | but )", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "HOBBY"),
            (new System.Text.RegularExpressions.Regex(@"my favorite food is ([\w\s]{2,25}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "FOOD"),
            (new System.Text.RegularExpressions.Regex(@"i (?:play|played) ([\w\s]{2,20}?)(?:\.|,|$| (?:competitively|recreationally|for fun|in a league|on a team))", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "SPORT"),
            (new System.Text.RegularExpressions.Regex(@"(?:my goal is|i want to|i'm trying to|i hope to|i dream of|i'd love to) ([\w\s]{3,40}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "GOAL"),
            (new System.Text.RegularExpressions.Regex(@"(?:i(?:'m| am) afraid of|i fear|my biggest fear is) ([\w\s]{2,30}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "FEAR"),
            (new System.Text.RegularExpressions.Regex(@"i(?:'m| am) (?:feeling |really |so |pretty |quite )?(stressed|anxious|depressed|happy|excited|bored|lonely|overwhelmed|burnt out|exhausted|nervous|worried|sad|angry|frustrated|content|grateful|proud|motivated)(?:\b)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "MOOD"),
            (new System.Text.RegularExpressions.Regex(@"i(?:'m| am) (?:dealing with|struggling with|managing|living with) ([\w\s]{2,30}?)(?:\.|,|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "HEALTH"),
        };

        foreach (var (regex, key) in patterns)
        {
            var match = regex.Match(message);
            if (match.Success && match.Groups.Count > 1)
            {
                var value = match.Groups[1].Value.Trim();
                if (IsValidValue(value))
                {
                    extracted[key] = value;
                }
            }
        }

        return extracted;
    }
}
