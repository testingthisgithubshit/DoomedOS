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
    public static string ExeRelativePath => @"Windows\System32\" + Branding.SetupMenuExe;
    public const string WinPeShellRelativePath = @"Windows\System32\winpeshl.ini";

    public static bool Selected(BuildRecipe recipe) => recipe.SelectedOptions.Contains(OptionId, StringComparer.Ordinal);

    public static string Script()
    {
        using var stream = typeof(SetupMenu).Assembly.GetManifestResourceStream("Tiny11Builder.Core.Setup.SetupMenu.cmd") ??
            throw new InvalidDataException("The Setup menu script resource is missing.");
        using var reader = new StreamReader(stream, Encoding.ASCII);
        return Branding.Expand(reader.ReadToEnd());
    }

    /// <summary>winpeshl.ini that initialises WinPE and then hands control to the GUI or fallback CMD menu.</summary>
    public static string WinPeShell(bool legacy, bool useGui = false) =>
        "[LaunchApps]\r\n%SYSTEMROOT%\\System32\\wpeinit.exe\r\n" +
        (useGui
            ? "%SYSTEMROOT%\\System32\\" + Branding.SetupMenuExe + (legacy ? ", --legacy" : "")
            : "%SYSTEMROOT%\\System32\\cmd.exe, /c %SYSTEMROOT%\\System32\\" + Branding.SetupMenuFile + (legacy ? " legacy" : "")) +
        "\r\n";

    private static bool PeMatchesArchitecture(string exePath, string? architecture)
    {
        if (string.IsNullOrEmpty(architecture)) return true;
        var bytes = File.ReadAllBytes(exePath);
        if (bytes.Length < 64) return false;
        var pe = BitConverter.ToInt32(bytes, 60);
        if (pe < 0 || pe + 6 > bytes.Length) return false;
        var machine = BitConverter.ToUInt16(bytes, pe + 4);
        return architecture.Equals("arm64", StringComparison.OrdinalIgnoreCase) ? machine == 0xAA64 : machine == 0x8664;
    }

    /// <summary>Writes the GUI Setup menu (if matching binary is present) plus the fallback CMD menu and winpeshl.ini into a mounted Setup image.</summary>
    public static IReadOnlyList<string> Write(string mount, bool legacy, Action<string> log, string? targetArchitecture = null, string? guiExeSource = null)
    {
        var script = Path.Combine(mount, "Windows", "System32", Path.GetFileName(RelativePath.Replace('\\', '/')));
        var guiDest = Path.Combine(mount, "Windows", "System32", Branding.SetupMenuExe);
        var shell = Path.Combine(mount, "Windows", "System32", "winpeshl.ini");
        var directory = Path.GetDirectoryName(script)!;
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("The Setup image has no Windows\\System32 folder.");
        PathSafety.RejectReparsePoints(directory);
        foreach (var path in new[] { script, guiDest, shell })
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
        var candidate = guiExeSource ?? Path.Combine(AppContext.BaseDirectory, Branding.SetupMenuExe);
        var useGui = File.Exists(candidate) && PeMatchesArchitecture(candidate, targetArchitecture);
        var written = new List<string> { script };
        if (useGui)
        {
            File.Copy(candidate, guiDest, overwrite: true);
            written.Add(guiDest);
        }
        var ini = WinPeShell(legacy, useGui);
        File.WriteAllText(shell, ini, Encoding.ASCII);
        written.Add(shell);
        if (File.ReadAllText(script) != content || File.ReadAllText(shell) != ini)
            throw new IOException("The Setup menu could not be verified in the Setup image.");
        log("Setup boot menu added to boot.wim: " + (useGui ? ExeRelativePath + " (Win32 GUI)" : RelativePath + " (CMD fallback)") +
            (legacy ? " (starts the legacy installer)." : "."));
        return written;
    }
}
