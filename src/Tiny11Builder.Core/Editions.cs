namespace Tiny11Builder.Core;

/// <summary>
/// The main-screen editions (Ghost Spectre-style lineup). Every edition is a Custom recipe that keeps Defender,
/// WebView2 and the servicing stack (enforced by LockedComponents) and includes nothing security-weakening.
/// The "what this removes" lists in the UI and README are generated from these option sets.
/// </summary>
public static class Editions
{
    public const string CustomId = "custom";

    public sealed record Edition(string Id, string Name, string Tagline, string Estimate, string[] Options,
        bool LocalAccount, bool Toolbox, bool SetupMenu)
    {
        public BuildRecipe CreateRecipe() => new()
        {
            Mode = BuildMode.Custom,
            Flavor = BuildFlavor.Regular,
            SelectedOptions = Options.Where(id => id != PostInstallToolbox || Toolbox).Where(id => id != SetupMenuOption || SetupMenu)
                .Concat(Toolbox ? [PostInstallToolbox] : []).Concat(SetupMenu ? [SetupMenuOption] : [])
                .Distinct(StringComparer.Ordinal).ToArray(),
            PreferLocalAccount = LocalAccount
        };

        /// <summary>Options grouped by catalog category, for the "what this removes/changes" list.</summary>
        public IReadOnlyList<(string Category, CleanupOption[] Options)> Changes() =>
            CreateRecipe().SelectedOptions
                .Select(id => CleanupCatalog.Options.Single(o => o.Id == id))
                .GroupBy(o => o.Category)
                .Select(g => (g.Key, g.ToArray()))
                .ToArray();
    }

    private const string PostInstallToolbox = "gs-toolbox";
    private static string SetupMenuOption => Tiny11Builder.Core.SetupMenu.OptionId;

    // Privacy, telemetry and shell clean-up shared by every edition (all reversible, none weakens security).
    private static readonly string[] SafeBase =
    [
        "ads", "privacy", "copilot", "widgets", "search", "onedrive", "edge", "oobe", "cleanup",
        "t11-telemetry", "t11-telemetry-tasks", "gs-consumer-reinstall", "gs-explorer", "gs-start-web",
        "gs-error-reporting", "gs-startup-delay", "gs-gamedvr", "sec-defender-signatures"
    ];

    // Promotional and rarely used inbox apps removed by every edition.
    private static readonly string[] JunkApps =
    [
        "copilot-app", "outlook", "teams", "news-weather", "office-promos", "clipchamp", "solitaire", "feedback",
        "devhome", "social", "maps", "oem", "recall-feature", "t11-smb1-and-legacy", "xps", "workfolders", "legacy", "onedrive-files"
    ];

    // Everything else Superlite strips: nearly every inbox app, Store included (the Toolbox can reinstall it).
    private static readonly string[] AllInboxApps =
    [
        "xbox", "phone", "media", "utilities", "quickassist", "paint", "camera", "terminal",
        "gs-store", "gs-inbox-tools", "gs-widgets-app", "gs-crossdevice", "gs-web-media", "t11-gaming-identity", "edge-files"
    ];

    private static readonly string[] ShellTuning = ["gs-context-menu", "gs-taskbar", "gs-visual-performance", "gs-services-trim"];

    private static readonly string[] DeepTrim =
    [
        "t11-hyperv", "t11-sandbox", "t11-media-features", "language-extras", "legacy-capabilities",
        "reserved-storage", "gs-wu-drivers-off", "gs-fast-startup-off"
    ];

    public static IReadOnlyList<Edition> All { get; } =
    [
        new("barebones", "Barebones",
            "The most aggressive safe build: Superlite plus optional features, extra payloads and reserved storage removed. Defender, WebView2 and Windows Update stay.",
            "Largest reduction",
            [.. SafeBase, .. JunkApps, .. AllInboxApps, .. ShellTuning, .. DeepTrim],
            LocalAccount: true, Toolbox: true, SetupMenu: false),
        new("compact", "Compact",
            "Lighter clean-up for a daily PC: promos, telemetry and rarely used apps go; Store, Notepad, Calculator, Photos, Snipping Tool, Terminal and Edge stay.",
            "Moderate reduction",
            [.. SafeBase, .. JunkApps, "gs-context-menu", "gs-taskbar"],
            LocalAccount: true, Toolbox: true, SetupMenu: false),
        new("superlite", "Superlite",
            "Ghost Spectre Superlite-style: nearly every inbox app removed, Store included (reinstall from the Toolbox), tuned shell. Still Defender-included and safe.",
            "Large reduction",
            [.. SafeBase, .. JunkApps, .. AllInboxApps, .. ShellTuning],
            LocalAccount: true, Toolbox: true, SetupMenu: false),
    ];

    public static Edition Get(string id) =>
        All.FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"Unknown edition '{id}'. Editions: {string.Join(", ", All.Select(e => e.Id))}.");

    /// <summary>Markdown table of every edition's changes, generated from the option sets (used for the README).</summary>
    public static string MarkdownTable()
    {
        var ids = All.SelectMany(e => e.CreateRecipe().SelectedOptions).Distinct(StringComparer.Ordinal).ToArray();
        var rows = CleanupCatalog.Options.Where(o => ids.Contains(o.Id)).ToArray();
        var text = new System.Text.StringBuilder();
        text.AppendLine("| Change | " + string.Join(" | ", All.Select(e => e.Name)) + " |");
        text.AppendLine("| --- |" + string.Concat(All.Select(_ => " :---: |")));
        foreach (var option in rows)
            text.AppendLine($"| {OptionPresentation.ActionTitle(option)} (`{option.Id}`) | " +
                string.Join(" | ", All.Select(e => e.CreateRecipe().SelectedOptions.Contains(option.Id) ? "yes" : "")) + " |");
        return text.ToString();
    }
}
