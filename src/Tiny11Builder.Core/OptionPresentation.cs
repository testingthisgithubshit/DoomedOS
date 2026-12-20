namespace Tiny11Builder.Core;

/// <summary>What ticking an option does.</summary>
public enum OptionAction { Remove, Add, TurnOff, Use }

/// <summary>Wizard step that lists an option.</summary>
public enum WizardStep { Components, GhostSpectre, Tiny11Core }

/// <summary>Heading an option is listed under, by action.</summary>
public enum OptionGroup { RemoveAppsAndFeatures, AddTools, TurnOffOrTweak, SecurityWeakening }

/// <summary>
/// Verb-first titles, action groups and step membership for every option, derived from the option's kind,
/// origin and flags so the UI, CLI and README describe ticking the same way.
/// </summary>
public static class OptionPresentation
{
    /// <summary>Options that add something to the image instead of removing or turning something off.</summary>
    private static readonly HashSet<string> Additions = new(StringComparer.Ordinal) { "gs-toolbox", "gs-setup-menu", "sec-defender-signatures" };

    /// <summary>Tweaks that switch to an alternative behaviour instead of turning something off.</summary>
    private static readonly HashSet<string> Alternatives = new(StringComparer.Ordinal) { "gs-context-menu", "gs-taskbar", "cleanup" };

    /// <summary>Core-style payload and policy options that belong on the Tiny11 Core features step.</summary>
    private static readonly HashSet<string> CoreExtras = new(StringComparer.Ordinal)
    {
        "language-extras", "legacy-capabilities", "remove-desktop-netfx", "remove-ime-files",
        "remove-print-drivers", "remove-extra-media", "hardware-bypass", "reserved-storage", "device-encryption"
    };

    /// <summary>Title overrides where the catalog title does not read well after a verb (English).</summary>
    private static readonly Dictionary<string, string> NounPhrases = new(StringComparer.Ordinal)
    {
        ["xbox"] = "Xbox apps and gaming overlays",
        ["edge-files"] = "Edge browser files (WebView2 kept)",
        ["cleanup"] = "component store cleanup with ResetBase (smaller ISO)",
        ["hardware-bypass"] = "setup hardware requirement checks (TPM, Secure Boot, RAM)",
        ["gs-explorer"] = "Explorer extras (show file extensions, open This PC, hide recent items)",
        ["gs-low-ram"] = "background RAM overhead (SvcHost merge, MMAgent, prefetch, background apps)",
        ["gs-low-ram"] = "后台内存开销（SvcHost 合并、MMAgent、预读取与后台应用）",
        ["gs-visual-performance"] = "visual effects (best performance)",
        ["gs-wu-drivers-off"] = "driver updates through Windows Update",
        ["gs-defer-feature-updates"] = "feature updates (defer for 365 days)",
        ["sec-defender-signatures"] = "Defender signature update at first boot",
        ["gs-uac-never"] = "UAC prompts for administrators",
        ["gs-memory-integrity-off"] = "Memory Integrity (HVCI)",
        ["gs-mrt-off"] = "MSRT via Windows Update",
        ["gs-biometrics-off"] = "Windows Hello biometrics",
        ["gs-setup-menu"] = "setup boot menu (Ghost Spectre-style)",
    };

    private static readonly string[] LeadingVerbs = ["Remove ", "Disable ", "Update ", "Block ", "Defer ", "No ", "Bypass "];

    public static OptionAction ActionOf(CleanupOption option) =>
        Additions.Contains(option.Id) ? OptionAction.Add :
        Alternatives.Contains(option.Id) ? OptionAction.Use :
        option.Kind is OptionKind.App or OptionKind.Feature or OptionKind.Capability or OptionKind.File ? OptionAction.Remove :
        OptionAction.TurnOff;

    public static OptionGroup GroupOf(CleanupOption option) =>
        option.WeakensSecurity ? OptionGroup.SecurityWeakening :
        ActionOf(option) switch
        {
            OptionAction.Remove => OptionGroup.RemoveAppsAndFeatures,
            OptionAction.Add => OptionGroup.AddTools,
            _ => OptionGroup.TurnOffOrTweak
        };

    public static WizardStep StepOf(CleanupOption option) =>
        option.Id.StartsWith("gs-", StringComparison.Ordinal) ? WizardStep.GhostSpectre :
        option.Id.StartsWith("t11-", StringComparison.Ordinal) || CoreExtras.Contains(option.Id) ||
        LockedComponents.LockedOptionIds.Contains(option.Id) ? WizardStep.Tiny11Core :
        WizardStep.Components;

    public static string EnglishVerb(OptionAction action) => action switch
    {
        OptionAction.Remove => "Remove",
        OptionAction.Add => "Add",
        OptionAction.Use => "Use",
        _ => "Turn off"
    };

    /// <summary>The English verb-first title.</summary>
    public static string ActionTitle(CleanupOption option) => EnglishVerb(ActionOf(option)) + " " + NounPhrase(option.Id, option.Title);

    /// <summary>Strips a leading verb (and a trailing "(warning)") from a catalog or translated title.</summary>
    public static string NounPhrase(string id, string title)
    {
        if (NounPhrases.TryGetValue(id, out var phrase)) return phrase;
        var text = title.Trim();
        if (text.EndsWith(" (warning)", StringComparison.OrdinalIgnoreCase)) text = text[..^" (warning)".Length];
        foreach (var verb in LeadingVerbs)
            if (text.StartsWith(verb, StringComparison.OrdinalIgnoreCase)) { text = text[verb.Length..]; break; }
        if (text.EndsWith(" off", StringComparison.OrdinalIgnoreCase)) text = text[..^4];
        return text;
    }

    private static readonly Dictionary<string, string> ChineseNouns = new(StringComparer.Ordinal)
    {
        ["edge-files"] = "Edge 浏览器文件（保留 WebView2）",
        ["cleanup"] = "组件存储清理与 ResetBase（更小的 ISO）",
        ["hardware-bypass"] = "安装硬件要求检查（TPM、安全启动、内存）",
        ["gs-explorer"] = "资源管理器附加项（显示扩展名、打开“此电脑”、隐藏最近项目）",
        ["gs-visual-performance"] = "视觉效果（最佳性能）",
        ["gs-wu-drivers-off"] = "通过 Windows 更新安装的驱动程序",
        ["gs-defer-feature-updates"] = "功能更新（推迟 365 天）",
        ["sec-defender-signatures"] = "首次启动时的 Defender 签名更新",
        ["gs-uac-never"] = "管理员的 UAC 提示",
        ["gs-memory-integrity-off"] = "内存完整性（HVCI）",
        ["gs-mrt-off"] = "通过 Windows 更新提供的恶意软件删除工具（MSRT）",
        ["gs-biometrics-off"] = "Windows Hello 生物识别",
        ["gs-context-menu"] = "经典右键菜单",
        ["gs-taskbar"] = "简洁任务栏（无小组件、聊天或任务视图按钮）",
        ["gs-consumer-reinstall"] = "Outlook、Dev Home 和聊天的静默重装",
        ["gs-startup-delay"] = "启动应用延迟",
        ["gs-fast-startup-off"] = "快速启动",
        ["gs-hibernation-off"] = "休眠",
    };

    private static string ChineseVerb(OptionAction action) => action switch
    {
        OptionAction.Remove => "移除",
        OptionAction.Add => "添加",
        OptionAction.Use => "使用",
        _ => "关闭"
    };

    /// <summary>
    /// Verb-first title in the UI language. <paramref name="localizedTitle"/> is the translated catalog title,
    /// <paramref name="verb"/> resolves "Verb.Remove" / "Verb.Add" / "Verb.TurnOff" / "Verb.Use" (English fallback).
    /// </summary>
    public static string ActionTitle(CleanupOption option, string localizedTitle, string languageId, Func<string, string> verb)
    {
        var action = ActionOf(option);
        var chinese = languageId.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        string noun;
        if (chinese && ChineseNouns.TryGetValue(option.Id, out var zh)) noun = zh;
        else if (!chinese && NounPhrases.TryGetValue(option.Id, out var en)) noun = en;
        else
        {
            noun = StripTranslatedVerb(localizedTitle);
            if (noun.EndsWith("（警告）", StringComparison.Ordinal)) noun = noun[..^4];
            if (noun.EndsWith(" (warning)", StringComparison.OrdinalIgnoreCase)) noun = noun[..^" (warning)".Length];
            if (noun.StartsWith("关闭", StringComparison.Ordinal)) noun = noun[2..];
            foreach (var tail in new[] { " off", " Off" })
                if (noun.EndsWith(tail, StringComparison.Ordinal)) noun = noun[..^tail.Length];
        }
        var prefix = verb("Verb." + action);
        if (string.IsNullOrWhiteSpace(prefix) || prefix.StartsWith('[')) prefix = chinese ? ChineseVerb(action) : EnglishVerb(action);
        return chinese ? prefix + noun : prefix + " " + noun;
    }

    /// <summary>Removes a translated leading verb so the localized verb can be put in front.</summary>
    public static string StripTranslatedVerb(string title)
    {
        var text = title.Trim();
        foreach (var verb in new[] { "移除", "删除", "禁用", "关闭", "停用", "添加", "Remove ", "Disable ", "Turn off ", "Add " })
            if (text.StartsWith(verb, StringComparison.OrdinalIgnoreCase)) return text[verb.Length..].TrimStart();
        return text;
    }

    public static string GroupTitleEnglish(OptionGroup group) => group switch
    {
        OptionGroup.RemoveAppsAndFeatures => "Remove apps and features",
        OptionGroup.AddTools => "Add tools",
        OptionGroup.TurnOffOrTweak => "Turn off / tweak settings",
        _ => "Security-weakening (needs risk acceptance)"
    };

    public static string StepTitleEnglish(WizardStep step) => step switch
    {
        WizardStep.Components => "Choose changes",
        WizardStep.GhostSpectre => "Ghost Spectre features",
        _ => "Tiny11 Core features"
    };

    /// <summary>Core behaviour that would break a lock. Shown greyed out and refused everywhere.</summary>
    public sealed record LockedCoreItem(string Id, string Title, string Why);

    public static IReadOnlyList<LockedCoreItem> LockedCoreItems { get; } =
    [
        new("core-locked-winsxs", "Remove WinSxS component store payloads (servicing stack)", "Servicing stack and component store are locked."),
        new("core-locked-defender", "Remove Microsoft Defender", "Defender is locked."),
        new("core-locked-webview2", "Remove WebView2 runtime", "WebView2 is locked."),
        new("core-locked-updates", "Turn off Windows Update", "Windows Update and servicing are locked."),
        new("remove-wow64", "Remove 32-bit application support (SysWOW64)", "The WebView2 updater is 32-bit, so 32-bit support is locked."),
    ];

    public static bool IsLockedId(string id) =>
        LockedComponents.LockedOptionIds.Contains(id) || LockedCoreItems.Any(item => item.Id == id);
}
