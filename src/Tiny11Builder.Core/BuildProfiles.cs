namespace Tiny11Builder.Core;

/// <summary>Ready-made Custom recipes. All of them keep Defender, WebView2 and servicing, and none weakens security.</summary>
public static class BuildProfiles
{
    public sealed record Profile(string Name, string Description, Func<BuildRecipe> Create);

    private static readonly string[] Tiny11Extras =
        ["t11-telemetry", "t11-telemetry-tasks", "t11-sandbox", "t11-smb1-and-legacy", "t11-media-features"];

    private static readonly string[] GhostApps = ["gs-store", "gs-inbox-tools", "gs-widgets-app", "gs-crossdevice", "gs-web-media"];

    private static readonly string[] GhostSafeTweaks =
    [
        "gs-consumer-reinstall", "gs-explorer", "gs-context-menu", "gs-taskbar", "gs-start-web", "gs-visual-performance",
        "gs-gamedvr", "gs-error-reporting", "gs-startup-delay", "gs-services-trim", "gs-toolbox"
    ];

    private static BuildRecipe Custom(IEnumerable<string> options, bool localAccount = false) => new()
    {
        Mode = BuildMode.Custom,
        Flavor = BuildFlavor.Regular,
        SelectedOptions = options.Distinct(StringComparer.Ordinal).ToArray(),
        PreferLocalAccount = localAccount
    };

    public static IReadOnlyList<Profile> All { get; } =
    [
        new("barebones-defender",
            "Lean daily driver: Tiny11 app removals and telemetry trims, Edge removed, WebView2/Defender/Store/updates kept, Toolbox included.",
            // Modern laptop target: keep the hardware checks and automatic device encryption that the Tiny11 preset turns off.
            () => Custom(CleanupCatalog.ForMode(BuildMode.Tiny11).Where(id => id is not ("hardware-bypass" or "device-encryption"))
                .Concat(Tiny11Extras)
                .Concat(["gs-consumer-reinstall", "gs-explorer", "gs-start-web", "gs-gamedvr", "gs-error-reporting",
                         "gs-startup-delay", "gs-services-trim", "gs-wu-drivers-off", "gs-toolbox", "sec-defender-signatures"]),
                localAccount: true)),
        new("tiny11-safe",
            "Original Tiny11 removals plus the extra Tiny11 (NTLite) trims, without anything that touches the locked components.",
            () => Custom(CleanupCatalog.ForMode(BuildMode.Tiny11).Concat(Tiny11Extras))),
        new("ghost-style-safe",
            "Ghost Spectre-style result (no Store or inbox tools, tuned shell, Toolbox) with Ghost's security-weakening defaults left out.",
            () => Custom(CleanupCatalog.ForMode(BuildMode.Tiny11).Concat(GhostApps).Concat(GhostSafeTweaks)
                .Concat(["t11-telemetry", "t11-telemetry-tasks", "gs-fast-startup-off", "hardware-bypass", "sec-defender-signatures"]),
                localAccount: true)),
    ];

    public static Profile Get(string name) =>
        All.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"Unknown profile '{name}'. Known profiles: {string.Join(", ", All.Select(p => p.Name))}.");
}
