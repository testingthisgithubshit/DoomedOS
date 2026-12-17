using System.Reflection;
using System.Text;

namespace Tiny11Builder.Core;

/// <summary>
/// Opt-in Windows Setup boot menu (gs-setup-menu). Ghost Spectre ships a WinPE launcher configured in boot.wim
/// (winpeshl.ini + startnet.cmd driving LaunchBar, Explorer++ and a restart prompt). This is an open, readable
/// batch replacement: it is written into the Setup index of boot.wim and started by winpeshl.ini after wpeinit.
/// It only runs inside WinPE and changes nothing in install.wim.
/// </summary>
public static class SetupMenu
{
    public const string OptionId = "gs-setup-menu";
    public static string RelativePath => @"Windows\System32\" + Branding.SetupMenuFile;
    public const string WinPeShellRelativePath = @"Windows\System32\winpeshl.ini";

    public static bool Selected(BuildRecipe recipe) => recipe.SelectedOptions.Contains(OptionId, StringComparer.Ordinal);

    public static string Script()
    {
        using var stream = typeof(SetupMenu).Assembly.GetManifestResourceStream("Tiny11Builder.Core.Setup.SetupMenu.cmd") ??
            throw new InvalidDataException("The Setup menu script resource is missing.");
        using var reader = new StreamReader(stream, Encoding.ASCII);
        return Branding.Expand(reader.ReadToEnd());
    }

    /// <summary>winpeshl.ini that initialises WinPE and then hands control to the menu.</summary>
    public static string WinPeShell(bool legacy) =>
        "[LaunchApps]\r\n%SYSTEMROOT%\\System32\\wpeinit.exe\r\n%SYSTEMROOT%\\System32\\cmd.exe, /c %SYSTEMROOT%\\System32\\" + Branding.SetupMenuFile +
        (legacy ? " legacy" : "") + "\r\n";

    /// <summary>Writes the menu and winpeshl.ini into a mounted Setup image. Returns the files written.</summary>
    public static IReadOnlyList<string> Write(string mount, bool legacy, Action<string> log)
    {
        var script = Path.Combine(mount, "Windows", "System32", Path.GetFileName(RelativePath.Replace('\\', '/')));
        var shell = Path.Combine(mount, "Windows", "System32", "winpeshl.ini");
        var directory = Path.GetDirectoryName(script)!;
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("The Setup image has no Windows\\System32 folder.");
        PathSafety.RejectReparsePoints(directory);
        foreach (var path in new[] { script, shell })
        {
            if (!File.Exists(path)) continue;
            if (OperatingSystem.IsWindows())
            {
                using var privileges = new ImageOperations.PrivilegeScope();
                ImageFileAccess.DeleteEntry(path);
            }
            else File.Delete(path);
        }
        var content = Script();
        File.WriteAllText(script, content, Encoding.ASCII);
        var ini = WinPeShell(legacy);
        File.WriteAllText(shell, ini, Encoding.ASCII);
        if (File.ReadAllText(script) != content || File.ReadAllText(shell) != ini)
            throw new IOException("The Setup menu could not be verified in the Setup image.");
        log("Setup boot menu added to boot.wim: " + RelativePath + (legacy ? " (starts the legacy installer)." : "."));
        return [script, shell];
    }
}
