using System.Text;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class SetupMenuTests
{
    [Fact]
    public void Setup_menu_is_an_opt_in_ghost_spectre_option_that_needs_a_boot_edit()
    {
        var option = CleanupCatalog.Options.Single(o => o.Id == SetupMenu.OptionId);
        Assert.True(option.CustomOnly);
        Assert.Equal("Ghost Spectre", option.Origin);
        Assert.False(option.WeakensSecurity);
        Assert.False(PostInstallCatalog.HasPostInstall(SetupMenu.OptionId));
        Assert.DoesNotContain(SetupMenu.OptionId, CleanupCatalog.ForPreset(CleanupPreset.Original));
        Assert.True(SetupInstaller.RequiresBootEdit(new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = [SetupMenu.OptionId] }));
        Assert.False(SetupInstaller.RequiresBootEdit(new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = ["ads"] }));
        new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = [SetupMenu.OptionId] }.ValidateOptions();
    }

    [Fact]
    public void Setup_menu_script_is_open_ascii_batch_that_only_runs_local_tools()
    {
        var script = SetupMenu.Script();
        Assert.All(script, c => Assert.True(c < 128));
        Assert.Contains("\r\n", script);
        foreach (var expected in new[] { "setup.exe", "drvload.exe", "diskpart.exe", "regedit.exe", "wpeutil.exe reboot", "wpeutil.exe shutdown", "notepad.exe" })
            Assert.Contains(expected, script);
        foreach (var forbidden in new[] { "http", "7z ", "-pxyz", "bitsadmin", "curl", "format ", "clean" })
            Assert.DoesNotContain(forbidden, script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Writing_the_menu_replaces_winpeshl_and_starts_wpeinit_first(bool legacy)
    {
        var mount = Path.Combine(Path.GetTempPath(), "t11-setupmenu-" + Guid.NewGuid().ToString("N"));
        var system32 = Path.Combine(mount, "Windows", "System32");
        Directory.CreateDirectory(system32);
        try
        {
            var shell = Path.Combine(mount, SetupMenu.WinPeShellRelativePath.Replace('\\', Path.DirectorySeparatorChar));
            var script = Path.Combine(mount, SetupMenu.RelativePath.Replace('\\', Path.DirectorySeparatorChar));
            File.WriteAllText(shell, "[LaunchApps]\r\nold.exe\r\n");
            var written = SetupMenu.Write(mount, legacy, _ => { });
            Assert.Equal(2, written.Count);
            var ini = File.ReadAllText(shell, Encoding.ASCII);
            Assert.Equal(SetupMenu.WinPeShell(legacy), ini);
            Assert.StartsWith("[LaunchApps]\r\n%SYSTEMROOT%\\System32\\wpeinit.exe\r\n", ini);
            Assert.DoesNotContain("old.exe", ini);
            Assert.Equal(legacy, ini.Contains(" legacy"));
            Assert.Equal(SetupMenu.Script(), File.ReadAllText(script, Encoding.ASCII));
            SetupMenu.Write(mount, legacy, _ => { });
            Assert.Equal(SetupMenu.WinPeShell(legacy), File.ReadAllText(shell, Encoding.ASCII));
        }
        finally { Directory.Delete(mount, true); }
    }

    [Fact]
    public void Writing_the_menu_uses_native_gui_exe_when_present_and_architecture_matches()
    {
        var mount = Path.Combine(Path.GetTempPath(), "t11-setupmenu-gui-" + Guid.NewGuid().ToString("N"));
        var fakeExe = Path.Combine(Path.GetTempPath(), "t11-fake-gui-" + Guid.NewGuid().ToString("N") + ".exe");
        Directory.CreateDirectory(Path.Combine(mount, "Windows", "System32"));
        try
        {
            var pe = new byte[128];
            BitConverter.GetBytes(64).CopyTo(pe, 60);
            BitConverter.GetBytes((ushort)0x8664).CopyTo(pe, 68);
            File.WriteAllBytes(fakeExe, pe);
            var written = SetupMenu.Write(mount, legacy: true, _ => { }, targetArchitecture: "x64", guiExeSource: fakeExe);
            Assert.Equal(3, written.Count);
            var ini = File.ReadAllText(Path.Combine(mount, SetupMenu.WinPeShellRelativePath.Replace('\\', Path.DirectorySeparatorChar)), Encoding.ASCII);
            Assert.Contains(Branding.SetupMenuExe + ", --legacy", ini);
            Assert.True(File.Exists(Path.Combine(mount, SetupMenu.ExeRelativePath.Replace('\\', Path.DirectorySeparatorChar))));
            // Mismatched architecture falls back to CMD safely.
            var fallback = SetupMenu.Write(mount, legacy: false, _ => { }, targetArchitecture: "arm64", guiExeSource: fakeExe);
            Assert.Equal(2, fallback.Count);
        }
        finally
        {
            if (Directory.Exists(mount)) Directory.Delete(mount, true);
            if (File.Exists(fakeExe)) File.Delete(fakeExe);
        }
    }
}
