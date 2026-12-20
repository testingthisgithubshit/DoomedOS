using System.Runtime.Versioning;
using System.Text;
using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

[SupportedOSPlatform("windows")]
public sealed class ForkFeatureTests
{
    private static IEnumerable<CleanupOption> ForkOptions => CleanupCatalog.Options.Where(o => o.Origin.Length > 0);

    [Fact]
    public void Fork_options_are_opt_in_custom_only_and_outside_both_presets()
    {
        Assert.True(ForkOptions.Count() >= 30);
        foreach (var option in ForkOptions)
        {
            Assert.True(option.CustomOnly, option.Id);
            Assert.False(option.Balanced, option.Id);
            Assert.False(option.Minimal, option.Id);
            Assert.DoesNotContain(option.Id, CleanupCatalog.ForMode(BuildMode.Tiny11));
            Assert.DoesNotContain(option.Id, CleanupCatalog.ForMode(BuildMode.Tiny11Core));
            Assert.Contains(option.Origin, new[] { "Tiny11", "Ghost Spectre", "Fork" });
        }
        Assert.Equal(CleanupCatalog.Options.Count, CleanupCatalog.Options.Select(o => o.Id).Distinct().Count());
    }

    [Fact]
    public void Security_weakening_options_are_flagged_and_need_the_acknowledgement()
    {
        var risky = CleanupCatalog.Options.Where(o => o.WeakensSecurity).Select(o => o.Id).Order().ToArray();
        Assert.Equal(new[] { "gs-biometrics-off", "gs-memory-integrity-off", "gs-mrt-off", "gs-uac-never" }, risky);
        foreach (var id in risky)
        {
            var unacknowledged = new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = [id] };
            Assert.Throws<InvalidDataException>(unacknowledged.ValidateOptions);
            (unacknowledged with { ExpertAcknowledged = true }).ValidateOptions();
        }
    }

    [Fact]
    public void Left_out_ghost_spectre_behaviour_is_not_in_the_catalog()
    {
        var everything = new StringBuilder();
        foreach (var option in CleanupCatalog.Options)
            foreach (var value in PolicyCatalog.ForOption(option.Id)) everything.AppendLine($"{value.Key}\\{value.Name}={value.Value}");
        foreach (var option in CleanupCatalog.Options) everything.AppendLine(PostInstallCatalog.Script(new BuildRecipe { SelectedOptions = [option.Id] }));
        var text = everything.ToString();
        foreach (var forbidden in new[] { "FilterAdministratorToken", "Disable-NetAdapter", "Definition Updates", "DisableTaskMgr",
                     "PauseUpdatesExpiryTime", "EnableSmartScreen", "DisableAntiSpyware", "zpaq", "NSudo", "update.dll", "MsMpEng" })
            Assert.DoesNotContain(forbidden, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Built_in_profiles_validate_and_never_weaken_security()
    {
        foreach (var profile in BuildProfiles.All)
        {
            var recipe = profile.Create();
            recipe.ValidateOptions();
            Assert.Equal(BuildFlavor.Regular, recipe.Flavor);
            Assert.DoesNotContain(recipe.SelectedOptions, id => CleanupCatalog.Options.Single(o => o.Id == id).WeakensSecurity);
            var shipped = BuildRecipe.Read(Path.Combine(AppContext.BaseDirectory, "Recipes", "profiles", profile.Name + ".json"));
            Assert.Equal(recipe.SelectedOptions.Order(), shipped.SelectedOptions.Order());
        }
    }

    [Fact]
    public void Post_install_script_only_disables_unlocked_services_and_tasks()
    {
        foreach (var option in CleanupCatalog.Options)
        {
            Assert.DoesNotContain(PostInstallCatalog.ServicesFor(option.Id), LockedComponents.IsLockedService);
            Assert.DoesNotContain(PostInstallCatalog.TasksFor(option.Id), LockedComponents.IsLockedTask);
        }
        var all = new BuildRecipe { SelectedOptions = CleanupCatalog.Options.Where(o => o.Kind == OptionKind.PostInstall).Select(o => o.Id).ToArray() };
        var script = PostInstallCatalog.Script(all);
        foreach (var line in script.Split('\n').Where(l => l.StartsWith("Disable-ServiceSafely", StringComparison.Ordinal)))
            Assert.False(LockedComponents.IsLockedService(line.Split('\'')[1]), line);
        Assert.Contains("Update-MpSignature", script);
        Assert.All(CleanupCatalog.Options.Where(o => o.Kind == OptionKind.PostInstall && o.Id != SetupMenu.OptionId), o => Assert.True(PostInstallCatalog.HasPostInstall(o.Id), o.Id));
    }

    [Fact]
    public void Toolbox_is_readable_powershell_that_never_touches_locked_components()
    {
        var toolbox = PostInstallCatalog.ToolboxScript();
        Assert.Contains("Show-DefenderStatus", toolbox);
        Assert.Contains("winget", toolbox);
        foreach (var action in new[] { "'install-apps'", "'ram-status'", "'low-ram-apply'", "'memory-compression-off'", "'update-cache-clear'", "'take-ownership-add'", "'compactos-on'", "'miracast-add'", "'add-user'", "'update-resume'", "'gaming-on'", "'pagefile-fixed'", "'event-logs-clear'" })
            Assert.Contains(action, toolbox);
        foreach (var forbidden in new[] { "Set-MpPreference", "DisableAntiSpyware", "Remove-AppxPackage", "WinDefend", "SmartScreenEnabled",
                     "Invoke-WebRequest", "DownloadString", "FromBase64String", "-EncodedCommand", "ResetBase",
                     "slmgr", "vivetool", "aria2c", "NSudo", "msedgewebview", "EdgeWebView", "Disable-NetAdapter", "FilterAdministratorToken" })
            Assert.DoesNotContain(forbidden, toolbox, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Set-StrictMode", toolbox);
        Assert.All(toolbox, c => Assert.True(c < 128, "Toolbox.ps1 must stay ASCII for Windows PowerShell 5.1"));
    }

    [Fact]
    public void Toolbox_launcher_mirrors_ghost_am_admin_elevation_in_a_visible_folder()
    {
        var launcher = PostInstallCatalog.ToolboxLauncher();
        Assert.All(launcher, c => Assert.True(c < 128));
        Assert.Contains("am_admin", launcher);
        Assert.Contains("-Verb RunAs", launcher);
        Assert.Contains("fltmc", launcher);
        Assert.Contains("%~dp0Toolbox.ps1", launcher);
        foreach (var forbidden in new[] { "http", "migwiz", "dlmanifests", "aria2c", "NSudo", "-EncodedCommand" })
            Assert.DoesNotContain(forbidden, launcher, StringComparison.OrdinalIgnoreCase);
        var script = PostInstallCatalog.Script(new BuildRecipe { SelectedOptions = ["gs-toolbox"] });
        Assert.Contains(Branding.ToolboxName + "\\Toolbox.cmd", script);
        Assert.Contains("Start Menu\\Programs\\" + Branding.ToolboxName + ".lnk", script);
    }

    [Fact]
    public void Post_install_files_are_written_once_and_keep_an_existing_setupcomplete()
    {
        var mount = Path.Combine(Path.GetTempPath(), "t11-postinstall-" + Guid.NewGuid().ToString("N"));
        try
        {
            var scripts = Path.Combine(mount, "Windows", "Setup", "Scripts");
            Directory.CreateDirectory(scripts);
            File.WriteAllText(Path.Combine(scripts, "SetupComplete.cmd"), "@echo off\r\necho oem\r\n");
            var recipe = new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = ["gs-toolbox", "t11-telemetry-tasks"] };
            var written = PostInstallCatalog.Write(mount, recipe, _ => { });
            PostInstallCatalog.Write(mount, recipe, _ => { });
            Assert.Equal(4, written.Count);
            var setup = File.ReadAllText(Path.Combine(scripts, "SetupComplete.cmd"));
            Assert.Contains("echo oem", setup);
            Assert.Equal(1, setup.Split(PostInstallCatalog.Marker).Length - 1);
            Assert.True(File.Exists(Path.Combine(mount, PostInstallCatalog.ToolboxDirectory, "Toolbox.ps1")));
            Assert.True(File.Exists(Path.Combine(mount, PostInstallCatalog.ToolboxDirectory, "Toolbox.cmd")));
            Assert.True(File.Exists(Path.Combine(mount, PostInstallCatalog.ScriptDirectory, "PostInstall.ps1")));
            Assert.Empty(PostInstallCatalog.Write(mount, new BuildRecipe { SelectedOptions = ["ads"] }, _ => { }));
        }
        finally { if (Directory.Exists(mount)) Directory.Delete(mount, true); }
    }
}
