namespace Tiny11Builder.Core;

/// <summary>
/// Per-step option lists and the risk-acceptance rule, shared by the UI and the tests.
/// Risk acceptance is needed only for security-weakening options, direct payload removals and individual
/// expert removals, never for ordinary fork options or edition defaults.
/// </summary>
public static class ChoiceSteps
{
    private static readonly HashSet<string> DirectPayloads = new(StringComparer.Ordinal)
    {
        "remove-desktop-netfx", "remove-ime-files", "remove-speech-files", "remove-print-drivers", "remove-extra-media"
    };

    public static bool IsDirectPayload(string id) => DirectPayloads.Contains(id);

    public static bool NeedsRiskAcceptance(CleanupOption option) => option.WeakensSecurity || IsDirectPayload(option.Id);

    /// <summary>The options shown on one step: its members, minus locked items.</summary>
    public static IReadOnlyList<CleanupOption> OptionsFor(WizardStep step) =>
        CleanupCatalog.Options.Where(o => !OptionPresentation.IsLockedId(o.Id) && OptionPresentation.StepOf(o) == step).ToArray();

    public static bool RequiresAcceptance(IEnumerable<string> selected, bool expertActions = false) =>
        expertActions || selected.Any(id => CleanupCatalog.Options.FirstOrDefault(o => o.Id == id) is { } option && NeedsRiskAcceptance(option));

    /// <summary>Titles of the ticked options that need risk acceptance.</summary>
    public static IReadOnlyList<string> AcceptanceReasons(IEnumerable<string> selected) =>
        selected.Select(id => CleanupCatalog.Options.FirstOrDefault(o => o.Id == id))
            .Where(o => o is not null && NeedsRiskAcceptance(o)).Select(o => OptionPresentation.ActionTitle(o!)).ToArray();

    public static bool CanContinue(IEnumerable<string> selected, bool accepted, bool expertActions = false)
    {
        var ids = selected.ToArray();
        return !RequiresAcceptance(ids, expertActions) || accepted;
    }
}
