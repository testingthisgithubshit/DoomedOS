using System.Runtime.Versioning;
using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

[SupportedOSPlatform("windows")]
public sealed class LockedComponentGuardTests
{
    private static BuildRecipe Custom(params string[] options) => new()
    {
        Mode = BuildMode.Custom, Flavor = BuildFlavor.Regular, ExpertAcknowledged = true, SelectedOptions = options
    };

    [Fact]
    public void Tiny11_core_flavor_and_mode_are_refused()
    {
        var core = new BuildRecipe
        {
            Mode = BuildMode.Tiny11Core, Flavor = BuildFlavor.Core, CoreAcknowledged = true,
            SelectedOptions = CleanupCatalog.ForMode(BuildMode.Tiny11Core).ToArray()
        };
        var error = Assert.Throws<InvalidDataException>(core.ValidateOptions);
        Assert.StartsWith(LockedComponents.RefusalPrefix, error.Message);
        var customCore = Custom() with { Flavor = BuildFlavor.Core, CoreAcknowledged = true };
        Assert.Throws<InvalidDataException>(customCore.ValidateOptions);
    }

    [Fact]
    public void Regular_tiny11_preset_is_allowed_and_keeps_webview2()
    {
        var recipe = new BuildRecipe { Mode = BuildMode.Tiny11, SelectedOptions = CleanupCatalog.ForMode(BuildMode.Tiny11).ToArray() };
        recipe.ValidateOptions();
        Assert.Contains("edge-files", recipe.SelectedOptions);
        Assert.Empty(LockedComponents.Violations(recipe));
    }

    [Fact]
    public void Removing_wow64_is_refused_because_the_webview2_updater_is_32_bit()
    {
        var error = Assert.Throws<InvalidDataException>(Custom("remove-wow64").ValidateOptions);
        Assert.Contains("remove-wow64", error.Message);
    }

    [Theory]
    [InlineData(ImageItemKind.Service, "WinDefend", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "WdFilter", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.Service, "WdNisSvc", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "SecurityHealthService", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "wscsvc", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "wuauserv", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "TrustedInstaller", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Service, "edgeupdate", ExpertActionMode.Disable)]
    [InlineData(ImageItemKind.Package, "Windows-Defender-Client-Package~31bf3856ad364e35~amd64~~10.0.26100.1", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.Package, "Package_for_ServicingStack_7920~31bf3856ad364e35~amd64~~26100.7920.1.0", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.Feature, "Windows-Defender-Default-Definitions", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.ProvisionedApp, "Microsoft.SecHealthUI_1000.26100.1.0_x64__8wekyb3d8bbwe", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.SystemApp, "Microsoft.Win32WebViewHost_cw5n1h2txyewy", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.SystemApp, "Microsoft.Windows.AppRep.ChxApp_cw5n1h2txyewy", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.ComponentPayload, "amd64_microsoft-windows-anything_31bf3856ad364e35_10.0.26100.1_none_0", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"Program Files (x86)\Microsoft\EdgeWebView", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"Program Files (x86)\Microsoft", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"Program Files\Windows Defender", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"ProgramData\Microsoft\Windows Defender\Definition Updates", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"Windows\System32\smartscreen.exe", ExpertActionMode.Remove)]
    [InlineData(ImageItemKind.FilePayload, @"Windows\WinSxS\Backup", ExpertActionMode.Remove)]
    public void Custom_actions_on_locked_components_are_refused(ImageItemKind kind, string identity, ExpertActionMode mode)
    {
        Assert.True(LockedComponents.IsLocked(kind, identity));
        var recipe = Custom() with { ExpertActions = [new(kind, identity, mode)] };
        Assert.NotEmpty(LockedComponents.Violations(recipe));
    }

    [Theory]
    [InlineData(ImageItemKind.Service, "MapsBroker")]
    [InlineData(ImageItemKind.Service, "DiagTrack")]
    [InlineData(ImageItemKind.Feature, "Printing-XPSServices-Features")]
    [InlineData(ImageItemKind.ProvisionedApp, "Microsoft.BingWeather_4.53.0.0_x64__8wekyb3d8bbwe")]
    [InlineData(ImageItemKind.FilePayload, @"Windows\Web\Wallpaper")]
    [InlineData(ImageItemKind.FilePayload, @"Program Files (x86)\Microsoft\Edge")]
    public void Ordinary_items_stay_removable(ImageItemKind kind, string identity)
    {
        Assert.False(LockedComponents.IsLocked(kind, identity));
    }

    [Fact]
    public void Every_offered_option_passes_the_guard_on_its_own()
    {
        foreach (var option in CleanupCatalog.Options.Where(o => !LockedComponents.LockedOptionIds.Contains(o.Id)))
            Assert.True(LockedComponents.Violations(Custom(option.Id)).Count == 0, option.Id);
    }

    [Fact]
    public void No_option_writes_defender_smartscreen_or_update_off_switches()
    {
        foreach (var option in CleanupCatalog.Options)
            foreach (var value in PolicyCatalog.ForOption(option.Id))
            {
                Assert.False(LockedComponents.IsLockedPolicy(value), $"{option.Id}: {value.Key}\\{value.Name}");
                Assert.DoesNotContain("Windows Defender", value.Key, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("SmartScreen", value.Name, StringComparison.OrdinalIgnoreCase);
            }
    }

    [Fact]
    public void Ghost_spectre_dangerous_values_would_be_caught()
    {
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.Software, @"Policies\Microsoft\Windows\System", "EnableSmartScreen", 0)));
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.Software, @"Microsoft\Windows\CurrentVersion\Explorer", "SmartScreenEnabled", "Off")));
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.System, @"{ControlSet}\Services\WdNisSvc", "Start", 4)));
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.System, @"{ControlSet}\Services\Sense", "Start", 4)));
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.Software, @"Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime", "2077-01-01T10:38:56Z")));
        Assert.True(LockedComponents.IsLockedPolicy(new(PolicyHive.Software, @"Policies\Microsoft\Windows Defender", "DisableAntiSpyware", 1)));
    }

    [Fact]
    public void Edge_removal_never_touches_webview2_or_its_updater()
    {
        Assert.NotEmpty(ImageOperations.EdgeBrowserPaths);
        foreach (var path in ImageOperations.EdgeBrowserPaths)
        {
            Assert.False(LockedComponents.IsLockedPath(path), path);
            Assert.DoesNotContain("WebView", path, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("EdgeUpdate", path, StringComparison.OrdinalIgnoreCase);
        }
        Assert.True(LockedComponents.IsLockedPath(@"Program Files (x86)\Microsoft\EdgeWebView\Application"));
        Assert.True(LockedComponents.IsLockedPath(@"Windows\System32\Microsoft-Edge-Webview"));
    }

    [Fact]
    public async Task Locked_options_are_hidden_from_the_feature_list()
    {
        var output = new StringWriter();
        Assert.Equal(CommandLine.Ok, await CommandLine.RunAsync(["--list-features"], output, new StringWriter()));
        Assert.DoesNotContain("remove-wow64", output.ToString());
    }
}
