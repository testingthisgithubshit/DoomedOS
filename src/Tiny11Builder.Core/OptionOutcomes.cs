namespace Tiny11Builder.Core;

/// <summary>Display sections of the build progress, in order.</summary>
public static class ProgressSections
{
    public const string Base = "Updates and removals";
    public const string GhostSpectre = "Ghost Spectre features";
    public const string Tiny11Core = "Tiny11 Core features";
    public const string BootImage = "Setup boot image";

    public static string ForStep(WizardStep step) => step switch
    {
        WizardStep.GhostSpectre => GhostSpectre,
        WizardStep.Tiny11Core => Tiny11Core,
        _ => Base
    };
}

/// <summary>What the build observed for one ticked option.</summary>
public sealed record OptionOutcome(string Id, BuildOperationState State, string Detail);

/// <summary>
/// Turns what the pipeline recorded (operations, capability outcomes, file checks) into one status row per
/// ticked option, grouped by the wizard step the option belongs to.
/// </summary>
internal static class OptionOutcomes
{
    internal static IReadOnlyList<string> CapabilityTargets(CleanupOption option) =>
        option.Id == "t11-media-features" ? ["Media.WindowsMediaPlayer"] : option.Kind == OptionKind.Capability ? option.Targets : [];

    public const string StagedForFirstBoot = "Staged for first boot";

    public static IReadOnlyList<OptionOutcome> Evaluate(BuildRecipe recipe, IReadOnlyList<OperationRecord> operations,
        IReadOnlyList<ProvisionedApp> provisionedApps, IReadOnlyDictionary<string, string> features,
        IReadOnlyList<RemovalVerification> capabilities, IReadOnlyDictionary<string, bool> filePresence, bool edgeRetained,
        IReadOnlyList<RegistryWriteFailure>? registryFailures = null)
    {
        var result = new List<OptionOutcome>();
        foreach (var option in CleanupCatalog.Options.Where(o => recipe.SelectedOptions.Contains(o.Id, StringComparer.Ordinal)))
        {
            if (option.Id == SetupMenu.OptionId) continue; // reported in the boot-image section
            result.Add(EvaluateOne(option, recipe, operations, provisionedApps, features, capabilities, filePresence, edgeRetained, registryFailures ?? []));
        }
        return result;
    }

    private static OptionOutcome EvaluateFeature(CleanupOption option, IReadOnlyDictionary<string, string> features,
        Func<string, OperationRecord?> Find)
    {
        var present = option.Targets.Where(features.ContainsKey).ToArray();
        if (present.Length == 0) return new(option.Id, BuildOperationState.Skipped, "Not present in this image");
        var records = present.Select(name => Find("feature:" + name)).ToArray();
        if (records.Any(r => r?.State == BuildOperationState.Failed)) return new(option.Id, BuildOperationState.Failed, "DISM could not disable the feature");
        if (records.All(r => r?.State is BuildOperationState.Completed or BuildOperationState.Skipped))
            return new(option.Id, BuildOperationState.Completed, "Disabled with payload removed where possible: " + string.Join(", ", present));
        return new(option.Id, BuildOperationState.Failed, "The feature removal did not finish");
    }

    private static OptionOutcome EvaluateOne(CleanupOption option, BuildRecipe recipe, IReadOnlyList<OperationRecord> operations,
        IReadOnlyList<ProvisionedApp> apps, IReadOnlyDictionary<string, string> features, IReadOnlyList<RemovalVerification> capabilities,
        IReadOnlyDictionary<string, bool> files, bool edgeRetained, IReadOnlyList<RegistryWriteFailure> registryFailures)
    {
        var id = option.Id;
        OperationRecord? Find(string opId) => operations.FirstOrDefault(o => o.Id == opId);
        OptionOutcome Done(string detail) => new(id, BuildOperationState.Completed, detail);
        OptionOutcome Skip(string detail) => new(id, BuildOperationState.Skipped, detail);
        OptionOutcome Fail(string detail) => new(id, BuildOperationState.Failed, detail);

        if (PostInstallCatalog.HasPostInstall(id))
        {
            var written = Find("postinstall:files");
            if (written is null || written.State != BuildOperationState.Completed)
                return Fail("The first-boot script was not written");
            return Done(StagedForFirstBoot + ": runs from SetupComplete before the first sign-in");
        }

        if (id == "t11-media-features")
        {
            // Owns both the legacy Media Player feature and its capability payload.
            var feature = EvaluateFeature(option, features, Find);
            bool MatchesMedia(string identity) => identity.StartsWith("Media.WindowsMediaPlayer.", StringComparison.OrdinalIgnoreCase) ||
                                                  identity.StartsWith("Media.WindowsMediaPlayer~", StringComparison.OrdinalIgnoreCase);
            var caps = capabilities.Where(c => MatchesMedia(c.Name)).ToArray();
            if (feature.State == BuildOperationState.Skipped && caps.Length == 0) return feature;
            if (feature.State == BuildOperationState.Failed) return feature;
            if (caps.Any(c => c.Proof != RemovalProof.Absent && !c.Deferred)) return Fail("The Media Player capability is still installed");
            return Done(feature.Detail + (caps.Length > 0 ? $"; removed {caps.Length} Media Player capability payload(s)" : ""));
        }

        switch (option.Kind)
        {
            case OptionKind.App:
            {
                var matching = apps.Where(app => CleanupCatalog.MatchesApp(option, app)).DistinctBy(a => a.PackageName).ToArray();
                if (matching.Length == 0) return Skip("Not present in this image");
                var records = matching.Select(app => Find("app:" + app.PackageName)).ToArray();
                if (records.Any(r => r?.State == BuildOperationState.Failed)) return Fail("DISM could not remove one of its apps");
                var removed = matching.Where((_, i) => records[i]?.State == BuildOperationState.Completed).Select(a => a.DisplayName).ToArray();
                return removed.Length == matching.Length
                    ? Done("Removed " + string.Join(", ", removed))
                    : Fail("Not every matching app was removed");
            }
            case OptionKind.Feature:
            {
                var present = option.Targets.Where(features.ContainsKey).ToArray();
                if (present.Length == 0) return Skip("Not present in this image");
                var records = present.Select(name => Find("feature:" + name)).ToArray();
                if (records.Any(r => r?.State == BuildOperationState.Failed)) return Fail("DISM could not disable the feature");
                if (records.All(r => r?.State is BuildOperationState.Completed or BuildOperationState.Skipped))
                    return Done("Disabled with payload removed where possible: " + string.Join(", ", present));
                return Fail("The feature removal did not finish");
            }
            case OptionKind.Capability:
            {
                bool Matches(string identity) => CapabilityTargets(option).Any(p => identity.StartsWith(p + ".", StringComparison.OrdinalIgnoreCase) ||
                                                                        identity.StartsWith(p + "~", StringComparison.OrdinalIgnoreCase));
                var mine = capabilities.Where(c => Matches(c.Name)).ToArray();
                if (mine.Length == 0) return Skip("No matching installed capability");
                if (mine.Any(c => c.Proof != RemovalProof.Absent && !c.Deferred)) return Fail("Some capabilities are still installed");
                var deferred = mine.Count(c => c.Deferred);
                return Done($"Removed {mine.Count(c => c.Proof == RemovalProof.Absent)} capability payload(s)" + (deferred > 0 ? $"; {deferred} finish at first boot" : ""));
            }
        }

        if (id == "cleanup")
        {
            var stage = Find("stage:Component cleanup");
            return stage?.State == BuildOperationState.Completed ? Done("Superseded component versions cleaned")
                : stage?.State == BuildOperationState.Skipped ? Skip(stage.Detail ?? "Component cleanup skipped")
                : Fail("Component cleanup did not finish");
        }

        if (option.Kind == OptionKind.File || id is "edge-files" or "onedrive-files")
        {
            if (id == "edge-files" && edgeRetained) return Skip("Retained because pending servicing may reference these files");
            var present = files.Where(f => f.Key.StartsWith(id + "|", StringComparison.Ordinal)).ToArray();
            if (present.Length == 0 || present.All(f => !f.Value)) return Skip("Not present in this image");
            return Done("Deleted " + string.Join(", ", present.Where(f => f.Value).Select(f => f.Key[(id.Length + 1)..])));
        }

        var values = PolicyCatalog.ForOption(id);
        var registry = Find("registry:settings");
        if (registry?.State != BuildOperationState.Completed) return Fail("Offline registry settings were not applied");
        var refused = registryFailures.Where(f => f.OptionId == id).ToArray();
        if (refused.Length > 0)
        {
            var names = string.Join(", ", refused.Select(f => f.Name.Length == 0 ? f.Key : f.Name));
            var queued = refused.All(f => f.QueuedForFirstSignIn) ? "; queued for each user's first sign-in" : "";
            return Fail($"{refused.Length} of {values.Count} registry value(s) refused ({names}): {refused[0].Reason.TrimEnd('.')}{queued}");
        }
        return Done($"{values.Count} offline registry value(s) written and verified");
    }
}

