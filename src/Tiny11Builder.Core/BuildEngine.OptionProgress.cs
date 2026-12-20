namespace Tiny11Builder.Core;

public sealed partial class BuildEngine
{
    private static IReadOnlyList<string> CapabilityTargets(CleanupOption option) => OptionOutcomes.CapabilityTargets(option);

    /// <summary>Notes which file targets of the selected file options exist before they are deleted.</summary>
    private static void RecordFilePresence(BuildSession s, string mount, IReadOnlyList<string> options)
    {
        void Note(string id, string relative)
        {
            var path = Path.Combine(mount, relative);
            s.FilePresence[id + "|" + relative] = File.Exists(path) || Directory.Exists(path);
        }
        foreach (var id in options.Where(NativePayloadOptions.IsSelected))
        {
            var paths = NativePayloadOptions.Resolve(mount, [id]);
            if (paths.Count == 0) s.FilePresence[id + "|targets"] = false;
            foreach (var path in paths) Note(id, path);
        }
        if (options.Contains("onedrive-files"))
            foreach (var path in new[] { @"WindowsSystem32OneDriveSetup.exe", @"WindowsSysWOW64OneDriveSetup.exe" }) Note("onedrive-files", path);
        if (options.Contains("edge-files"))
            foreach (var path in new[] { @"Program Files\Microsoft\Edge", @"Program Files\Microsoft\EdgeCore", @"Program Files (x86)\Microsoft\Edge", @"Program Files (x86)\Microsoft\EdgeCore" }) Note("edge-files", path);
    }

    private static string OptionTitle(CleanupOption option) => OptionPresentation.ActionTitle(option);

    /// <summary>One status row per ticked option, in its step's section, written to progress and the build log.</summary>
    private static void RecordOptionOutcomes(BuildSession s)
    {
        if (s.OptionRowsRecorded) return;
        s.OptionRowsRecorded = true;
        var outcomes = OptionOutcomes.Evaluate(s.Recipe, s.Tracking.Snapshot, s.ProvisionedApps, s.FeatureStates,
            s.Capabilities, s.FilePresence, s.EdgeRetained, s.RegistryFailures);
        foreach (var step in new[] { WizardStep.Components, WizardStep.GhostSpectre, WizardStep.Tiny11Core })
        {
            var section = ProgressSections.ForStep(step);
            var rows = outcomes.Where(o => OptionPresentation.StepOf(CleanupCatalog.Options.Single(c => c.Id == o.Id)) == step).ToArray();
            if (rows.Length == 0)
            {
                if (step == WizardStep.Components) continue;
                s.Tracking.Plan("stage:" + section, section, section);
                s.Tracking.Skip("nothing:" + section, section, "No items ticked on this step", "Nothing selected");
                s.Tracking.Complete("stage:" + section, null);
                continue;
            }
            s.Log($"--- {section}: {rows.Length} ticked item(s) ---");
            s.Tracking.Plan("stage:" + section, section, section);
            s.Tracking.Complete("stage:" + section, null);
            foreach (var outcome in rows)
            {
                var option = CleanupCatalog.Options.Single(c => c.Id == outcome.Id);
                var title = OptionTitle(option);
                var id = "option:" + outcome.Id;
                if (outcome.State == BuildOperationState.Completed)
                {
                    s.Tracking.Plan(id, section, title);
                    s.Tracking.Complete(id, outcome.Detail);
                }
                else if (outcome.State == BuildOperationState.Skipped) s.Tracking.Skip(id, section, title, outcome.Detail);
                else s.Tracking.FailItem(id, section, title, outcome.Detail);
                s.Log($"{section}: {title}: {outcome.State}: {outcome.Detail}");
            }
        }
    }

    /// <summary>The per-option rows grouped by section, for report.json (the final summary).</summary>
    private static object OptionSummary(BuildSession s) =>
        s.Tracking.Snapshot.Where(o => o.Id.StartsWith("option:", StringComparison.Ordinal))
            .GroupBy(o => o.Stage)
            .ToDictionary(g => g.Key, g => g.Select(o => new { Option = o.Id["option:".Length..], o.Title, Status = o.State.ToString(), o.Detail }).ToArray());

    /// <summary>Boot-image section: the setup boot menu, reported once the boot.wim edit has run.</summary>
    private static void RecordSetupMenuOutcome(BuildSession s, bool applied)
    {
        if (!SetupMenu.Selected(s.Recipe))
        {
            if (s.Tracking.Snapshot.Any(o => o.Id == "stage:" + ProgressSections.BootImage)) return;
            s.Tracking.Plan("stage:" + ProgressSections.BootImage, ProgressSections.BootImage, ProgressSections.BootImage);
            s.Tracking.Skip("nothing:" + ProgressSections.BootImage, ProgressSections.BootImage, "Setup boot menu", "Not selected");
            s.Tracking.Complete("stage:" + ProgressSections.BootImage, null);
            return;
        }
        s.Tracking.Plan("stage:" + ProgressSections.BootImage, ProgressSections.BootImage, ProgressSections.BootImage);
        s.Tracking.Complete("stage:" + ProgressSections.BootImage, null);
        var title = OptionTitle(CleanupCatalog.Options.Single(c => c.Id == SetupMenu.OptionId));
        if (applied) { s.Tracking.Plan("option:" + SetupMenu.OptionId, ProgressSections.BootImage, title); s.Tracking.Complete("option:" + SetupMenu.OptionId, "Menu script and winpeshl.ini written to the Setup boot image"); }
        else s.Tracking.Skip("option:" + SetupMenu.OptionId, ProgressSections.BootImage, title, "The Setup boot image was not edited");
    }
}
