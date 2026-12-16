namespace Tiny11Builder.Core;

/// <summary>
/// The concrete things each option changes: appx package families, optional features, capabilities, file paths,
/// registry key+value, services, scheduled tasks and files or scripts added to the image. Used to prove that no
/// target is owned by two options and that every option does something in the build.
/// </summary>
public static class OptionTargets
{
    private static readonly string[] EdgePaths =
        [@"Program Files\Microsoft\Edge", @"Program Files\Microsoft\EdgeCore", @"Program Files (x86)\Microsoft\Edge", @"Program Files (x86)\Microsoft\EdgeCore"];

    public static IReadOnlyList<string> For(string id)
    {
        var option = CleanupCatalog.Options.FirstOrDefault(o => o.Id == id);
        if (option is null) return [];
        var targets = new List<string>();
        switch (option.Kind)
        {
            case OptionKind.App:
                targets.AddRange(option.Targets.Select(t => "appx:" + t.ToLowerInvariant()));
                break;
            case OptionKind.Feature:
                targets.AddRange(option.Targets.Select(t => "feature:" + t.ToLowerInvariant()));
                break;
            case OptionKind.Capability:
                targets.AddRange(option.Targets.Select(t => "capability:" + t.ToLowerInvariant()));
                break;
        }
        if (option.Kind == OptionKind.File && NativePayloadOptions.IsSelected(id))
            targets.AddRange(option.Targets.Select(p => "file:" + p.ToLowerInvariant()));
        if (id == "remove-print-drivers") targets.Add(@"file:windows\system32\driverstore\filerepository\prn|scan|mfd*");
        if (id == "edge-files") targets.AddRange(EdgePaths.Select(p => "file:" + p.ToLowerInvariant()));
        if (id == "onedrive-files")
        {
            targets.Add(@"file:windowssystem32onedrivesetup.exe");
            targets.Add(@"file:windowssyswow64onedrivesetup.exe");
        }
        // Targets that used to be listed by a second option and are now owned here (same effect).
        if (id == "t11-media-features") targets.Add("capability:media.windowsmediaplayer");
        if (id == "cleanup") targets.Add("servicing:startcomponentcleanup");
        foreach (var value in PolicyCatalog.ForOption(id))
            targets.Add("registry:" + value.Hive + "/" + value.Key + "/" + value.Name.ToLowerInvariant());
        targets.AddRange(PostInstallCatalog.TasksFor(id).Select(t => "task:" + t.ToLowerInvariant()));
        targets.AddRange(PostInstallCatalog.ServicesFor(id).Select(s => "service:" + s.ToLowerInvariant()));
        if (id == "gs-hibernation-off") targets.Add("firstboot:powercfg-hibernate-off");
        if (id == "gs-toolbox") targets.Add("add:toolbox");
        if (id == "sec-defender-signatures") targets.Add("firstboot:update-mpsignature");
        if (id == SetupMenu.OptionId) targets.Add("boot:setup-menu");
        return targets.Distinct(StringComparer.Ordinal).ToArray();
    }

    /// <summary>Every concrete target produced by a set of selected options.</summary>
    public static SortedSet<string> TargetSet(IEnumerable<string> ids) =>
        new(ids.SelectMany(For), StringComparer.Ordinal);

    /// <summary>Targets claimed by more than one option.</summary>
    public static IReadOnlyList<(string Target, string[] Options)> Shared() =>
        CleanupCatalog.Options.SelectMany(o => For(o.Id).Select(t => (Target: t, o.Id)))
            .GroupBy(x => x.Target, StringComparer.Ordinal)
            .Where(g => g.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(g => (g.Key, g.Select(x => x.Id).Distinct(StringComparer.Ordinal).ToArray()))
            .ToArray();
}
