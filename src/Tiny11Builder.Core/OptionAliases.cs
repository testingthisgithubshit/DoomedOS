namespace Tiny11Builder.Core;

/// <summary>
/// Option ids that were merged into another option so every change appears once. Old recipes, profiles and
/// command lines keep working: the old id is replaced by the option(s) that now own its changes.
/// </summary>
public static class OptionAliases
{
    public static IReadOnlyDictionary<string, string[]> Map { get; } = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["remove-speech-files"] = ["language-extras"],
        ["gs-widgets-app"] = ["widgets"],
        ["gs-crossdevice"] = ["phone"],
        ["gs-start-web"] = ["search"],
        ["t11-telemetry-tasks"] = ["t11-telemetry"],
        ["copilot"] = ["copilot-app", "recall-feature"],
    };

    /// <summary>Replaces merged ids. Ordinary ids pass through unchanged (duplicates are still rejected by validation).</summary>
    public static string[] Normalize(IEnumerable<string>? ids)
    {
        var source = (ids ?? []).ToArray();
        if (!source.Any(Map.ContainsKey)) return source;
        var result = new List<string>();
        foreach (var id in source)
            if (Map.TryGetValue(id, out var replacement)) result.AddRange(replacement.Where(r => !result.Contains(r) && !source.Contains(r)));
            else result.Add(id);
        return result.ToArray();
    }
}
