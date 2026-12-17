namespace Tiny11Builder.Core;

/// <summary>
/// Applies the "Remove components" step. Every component gets its own progress row, and a component that fails or
/// is missing never stops the build: it is reported as Failed or Skipped and the rest continues.
/// </summary>
public sealed partial class BuildEngine
{
    private const string ComponentNotPresent = "Not present in this image";

    private static string ComponentRow(ComponentItem item) => "component:" + item.Id;
    private static string ComponentTitle(ComponentItem item) => $"Remove component: {item.Title} ({item.SizeLabel})";

    private static async Task RemoveComponentAppsAsync(BuildSession s, IReadOnlyList<ComponentItem> items,
        IReadOnlyList<ProvisionedApp> apps, IReadOnlyList<ProvisionedApp> alreadyRemoved, CancellationToken token)
    {
        foreach (var item in items)
        {
            var matching = apps.Where(app => ComponentCatalog.MatchesApp(item, app) && !LockedComponents.IsLockedApp(app.PackageName) &&
                                             !alreadyRemoved.Any(done => done.PackageName == app.PackageName)).ToArray();
            if (matching.Length == 0) { s.Tracking.Skip(ComponentRow(item), "Remove apps", ComponentTitle(item), ComponentNotPresent); continue; }
            s.Tracking.Plan(ComponentRow(item), "Remove apps", ComponentTitle(item));
            await s.Tracking.TryRunAsync(ComponentRow(item), "Remove apps", ComponentTitle(item), async () =>
            {
                foreach (var app in matching)
                    await s.Dism.RunAsync(token, $"/Image:{s.Mount}", "/Remove-ProvisionedAppxPackage", $"/PackageName:{app.PackageName}").ConfigureAwait(false);
            }, error => s.AddWarning($"Component {item.Title} could not be removed and stays in the image: {error.Message}")).ConfigureAwait(false);
        }
    }

    private static async Task RemoveComponentFeaturesAsync(BuildSession s, IReadOnlyList<ComponentItem> items,
        IReadOnlyDictionary<string, string> features, CancellationToken token)
    {
        foreach (var item in items)
        {
            var present = item.Targets.Where(features.ContainsKey).Where(name => !LockedComponents.IsLockedPackageOrFeature(name)).ToArray();
            var active = present.Where(name => !features[name].Equals("Disabled with Payload Removed", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (present.Length == 0) { s.Tracking.Skip(ComponentRow(item), "Optional features", ComponentTitle(item), ComponentNotPresent); continue; }
            if (active.Length == 0) { s.Tracking.Skip(ComponentRow(item), "Optional features", ComponentTitle(item), "Payload already removed"); continue; }
            s.Tracking.Plan(ComponentRow(item), "Optional features", ComponentTitle(item));
            await s.Tracking.TryRunAsync(ComponentRow(item), "Optional features", ComponentTitle(item), async () =>
            {
                // Children first: DISM refuses to remove a parent feature while an enabled child depends on it.
                foreach (var name in active.Reverse())
                    await s.Dism.RunAsync(token, $"/Image:{s.Mount}", "/Disable-Feature", $"/FeatureName:{name}", "/Remove", "/NoRestart").ConfigureAwait(false);
            }, error => s.AddWarning($"Component {item.Title} could not be removed: {error.Message}")).ConfigureAwait(false);
        }
    }

    private static async Task RemoveComponentCapabilitiesAsync(BuildSession s, IReadOnlyList<ComponentItem> items,
        IReadOnlyList<ImageInventoryItem> capabilities, CancellationToken token)
    {
        foreach (var item in items)
        {
            var installed = capabilities.Where(c => c.Detail.Equals("Installed", StringComparison.OrdinalIgnoreCase) &&
                                                    ComponentCatalog.MatchesCapability(item, c.Identity) &&
                                                    !LockedComponents.IsLockedPackageOrFeature(c.Identity))
                .Select(c => c.Identity).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (installed.Length == 0) { s.Tracking.Skip(ComponentRow(item), "Optional features", ComponentTitle(item), ComponentNotPresent); continue; }
            s.Tracking.Plan(ComponentRow(item), "Optional features", ComponentTitle(item));
            await s.Tracking.TryRunAsync(ComponentRow(item), "Optional features", ComponentTitle(item), async () =>
            {
                foreach (var identity in installed)
                    await s.Dism.RunAsync(token, $"/Image:{s.Mount}", "/Remove-Capability", $"/CapabilityName:{identity}").ConfigureAwait(false);
            }, error => s.AddWarning($"Component {item.Title} could not be removed: {error.Message}")).ConfigureAwait(false);
        }
    }

    /// <summary>Services and tasks are disabled by the first-boot script; their rows say whether it was written.</summary>
    private static void RecordComponentFirstBoot(BuildSession s, bool scriptWritten)
    {
        foreach (var item in PostInstallCatalog.FirstBootComponents(s.Recipe))
        {
            var title = $"Disable {(item.Kind == ComponentKind.Service ? "service" : "task")}: {item.Title}";
            if (scriptWritten)
            {
                s.Tracking.Plan(ComponentRow(item), "Windows settings", title);
                s.Tracking.Complete(ComponentRow(item), OptionOutcomes.StagedForFirstBoot + ": disabled before the first sign-in if present");
            }
            else s.Tracking.FailItem(ComponentRow(item), "Windows settings", title, "The first-boot script was not written");
        }
    }
}
