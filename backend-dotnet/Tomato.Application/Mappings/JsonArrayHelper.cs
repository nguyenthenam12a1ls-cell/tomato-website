using System.Text.Json;

namespace Tomato.Application.Mappings;

public static class JsonArrayHelper
{
    public static IReadOnlyList<string> ParseStringList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(raw);
            if (parsed is not null)
            {
                return parsed.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
            }
        }
        catch
        {
            // Fallback to comma-separated text just like safeJsonArray in Node.js
        }

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static string SerializeStringList(IEnumerable<string>? items)
    {
        if (items is null)
        {
            return "[]";
        }
        var cleaned = items.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        return JsonSerializer.Serialize(cleaned);
    }

    public static string NormalizeTagStorageString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "[]";
        }
        var parsed = ParseStringList(raw);
        return SerializeStringList(parsed);
    }
}
