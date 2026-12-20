using System.Text;

namespace Tiny11Builder.Core;

/// <summary>
/// Opt-in actions that run once on the installed system (SetupComplete, as SYSTEM, before the first sign-in) and the
/// optional Toolbox. Everything is plain PowerShell written into the image, so it can be read before it runs:
/// %WINDIR%\Setup\Scripts\<Name>\PostInstall.ps1 and %ProgramFiles%\<Name> Toolbox\Toolbox.ps1 (see Branding).
/// </summary>
public static class PostInstallCatalog
{
    public static string ScriptDirectory => @"Windows\Setup\Scripts\" + Branding.Name;
    public static string ToolboxDirectory => @"Program Files\" + Branding.ToolboxName;
    public static string Marker => "REM " + Branding.Name + " post-install";

    // Telemetry and feedback tasks Tiny11 deletes (Defender, servicing and update tasks are excluded on purpose).
    private static readonly string[] TelemetryTasks =
    [
        @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
        @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp",
        @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
        @"\Microsoft\Windows\Application Experience\MareBackup",
        @"\Microsoft\Windows\Application Experience\StartupAppTask",
        @"\Microsoft\Windows\Application Experience\PcaPatchDbTask",
        @"\Microsoft\Windows\Autochk\Proxy",
        @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
        @"\Microsoft\Windows\Customer Experience Improvement Program\KernelCeipTask",
        @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
        @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
        @"\Microsoft\Windows\Feedback\Siuf\DmClient",
        @"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
        @"\Microsoft\Windows\PerformanceTrace\ShowFeedbackToast",
        @"\Microsoft\Windows\Maintenance\WinSAT",
        @"\Microsoft\Windows\Shell\FamilySafetyMonitor",
        @"\Microsoft\Windows\Shell\FamilySafetyRefreshTask",
        @"\Microsoft\Windows\Windows Media Sharing\UpdateLibrary",
        @"\Microsoft\Windows\WindowsAI\ClickToDo\ModelCachingIdle",
        @"\Microsoft\Windows\WindowsAI\ClickToDo\ModelCachingLimit",
        @"\Microsoft\Windows\WindowsAI\ClickToDo\ModelCachingUpdate",
    ];

    // Ghost Spectre's service list, minus everything that weakens security or breaks common laptop hardware
    // (Sense, WdNisSvc, SgrmBroker, SENS, TabletInputService and WbioSrvc were left out).
    private static readonly string[] RarelyUsedServices =
    [
        "MapsBroker", "RetailDemo", "PeerDistSvc", "SmsRouter", "PhoneSvc", "SEMgrSvc",
        "UevAgentService", "AssignedAccessManagerSvc", "CscService", "PNRPsvc", "p2psvc", "p2pimsvc", "PNRPAutoReg",
        "WMPNetworkSvc", "Fax", "lfsvc", "wisvc", "RemoteRegistry",
    ];

    private static readonly string[] ScriptOptions =
        ["t11-telemetry", "gs-services-trim", "gs-low-ram", "gs-print-spooler-off", "gs-hibernation-off", "gs-toolbox", "sec-defender-signatures"];

    public static IReadOnlyList<string> TasksFor(string id) => id == "t11-telemetry" ? TelemetryTasks : [];

    public static IReadOnlyList<string> ServicesFor(string id) => id switch
    {
        "gs-services-trim" => RarelyUsedServices,
        "gs-print-spooler-off" => ["Spooler"],
        "gs-low-ram" => ["WerSvc", "DusmSvc"],
        _ => []
    };

    public static bool HasPostInstall(string id) => ScriptOptions.Contains(id, StringComparer.Ordinal);

    public static bool Selected(BuildRecipe recipe) => recipe.SelectedOptions.Any(HasPostInstall) || FirstBootComponents(recipe).Count > 0;

    /// <summary>Services and scheduled tasks ticked on the "Remove components" step; they are disabled at first boot.</summary>
    public static IReadOnlyList<ComponentItem> FirstBootComponents(BuildRecipe recipe) =>
        ComponentCatalog.Selected(recipe.Components ?? []).Where(item => item.Kind is ComponentKind.Service or ComponentKind.Task).ToArray();

    public static string ToolboxLauncher()
    {
        using var stream = typeof(PostInstallCatalog).Assembly.GetManifestResourceStream("Tiny11Builder.Core.PostInstall.Toolbox.cmd")
            ?? throw new InvalidOperationException("Toolbox launcher resource is missing.");
        using var reader = new StreamReader(stream, Encoding.ASCII);
        return Branding.Expand(reader.ReadToEnd());
    }

    public static string ToolboxScript()
    {
        using var stream = typeof(PostInstallCatalog).Assembly.GetManifestResourceStream("Tiny11Builder.Core.PostInstall.Toolbox.ps1")
            ?? throw new InvalidOperationException("Toolbox script resource is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Branding.Expand(reader.ReadToEnd());
    }

    private static string Quote(string text) => "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";

    private static readonly string[] LockedServiceNamesForScripts =
    [
        "WinDefend", "WdFilter", "WdBoot", "WdNisDrv", "WdNisSvc", "Sense", "SecurityHealthService", "wscsvc", "SgrmBroker",
        "TrustedInstaller", "wuauserv", "UsoSvc", "WaaSMedicSvc", "BITS", "CryptSvc", "edgeupdate", "edgeupdatem"
    ];

    private const string Helpers = """
        $ErrorActionPreference = 'Continue'
        function Log([string]$Message) { Write-Output ((Get-Date -Format s) + ' ' + $Message) }
        function Disable-ServiceSafely([string]$Name) {
          if ($Locked -contains $Name) { Log "Refused: $Name is locked"; return }
          $service = Get-Service -Name $Name -ErrorAction SilentlyContinue
          if (-not $service) { Log "Not present: service $Name"; return }
          try { Set-Service -Name $Name -StartupType Disabled -ErrorAction Stop; Log "Disabled service $Name" }
          catch { Log "Could not disable service $($Name): $_" }
        }
        function Disable-TaskSafely([string]$Path) {
          if ($Path -match 'Windows Defender|UpdateOrchestrator|WindowsUpdate|WaaSMedic|ExploitGuard') { Log "Refused: $Path is locked"; return }
          $cut = $Path.LastIndexOf('\') + 1
          $task = Get-ScheduledTask -TaskPath $Path.Substring(0, $cut) -TaskName $Path.Substring($cut) -ErrorAction SilentlyContinue
          if (-not $task) { Log "Not present: task $Path"; return }
          try { $task | Disable-ScheduledTask -ErrorAction Stop | Out-Null; Log "Disabled task $Path" }
          catch { Log "Could not disable task $($Path): $_" }
        }
        """;

    private const string ToolboxShortcut = """
        # Same launch design as Ghost Toolbox (a Start/Desktop shortcut running "cmd.exe /C <launcher> " and a
        # self-elevating am_admin relaunch), but the launcher lives in a visible folder next to its readable source.
        $launcher = Join-Path $env:ProgramFiles '@@TOOLBOX@@\Toolbox.cmd'
        if (Test-Path -LiteralPath $launcher) {
          $shell = New-Object -ComObject WScript.Shell
          foreach ($link in @((Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\@@TOOLBOX@@.lnk'),
                              (Join-Path $env:PUBLIC 'Desktop\@@TOOLBOX@@.lnk'))) {
            $shortcut = $shell.CreateShortcut($link)
            $shortcut.TargetPath = Join-Path $env:WINDIR 'System32\cmd.exe'
            $shortcut.Arguments = '/C "' + $launcher + '"'
            $shortcut.WorkingDirectory = Split-Path -Parent $launcher
            $shortcut.IconLocation = (Join-Path $env:WINDIR 'System32\imageres.dll') + ',-109'
            $shortcut.Description = 'Opt-in post-install tools. Source: ' + (Split-Path -Parent $launcher)
            $shortcut.Save()
            Log ('Toolbox shortcut created: ' + $link)
          }
        }
        """;

    /// <summary>PowerShell run once by SetupComplete. Only the selected blocks are included.</summary>
    public static string Script(BuildRecipe recipe)
    {
        var selected = recipe.SelectedOptions.Where(HasPostInstall).ToArray();
        var text = new StringBuilder();
        text.AppendLine("# Generated by @@PRODUCT@@. Runs once as SYSTEM from SetupComplete.cmd before the first sign-in.");
        text.AppendLine("# Log: %WINDIR%\\Setup\\Scripts\\@@PRODUCT@@\\PostInstall.log");
        text.AppendLine("# Selected: " + string.Join(", ", selected));
        text.AppendLine("$Locked = @(" + string.Join(", ", LockedServiceNamesForScripts.Select(Quote)) + ")");
        text.AppendLine(Helpers);
        foreach (var id in selected)
        {
            text.AppendLine();
            text.AppendLine("# --- " + id);
            switch (id)
            {
                case "t11-telemetry":
                    foreach (var task in TelemetryTasks) text.AppendLine("Disable-TaskSafely " + Quote(task));
                    break;
                case "gs-services-trim":
                case "gs-print-spooler-off":
                    foreach (var service in ServicesFor(id)) text.AppendLine("Disable-ServiceSafely " + Quote(service));
                    break;
                case "gs-low-ram":
                    foreach (var service in ServicesFor(id)) text.AppendLine("Disable-ServiceSafely " + Quote(service));
                    text.AppendLine("if (Get-Command Disable-MMAgent -ErrorAction SilentlyContinue) {");
                    text.AppendLine("  try { Disable-MMAgent -MemoryCompression -PageCombining -ApplicationPreLaunch -ErrorAction Stop; Log 'MMAgent: MemoryCompression, PageCombining and ApplicationPreLaunch disabled' }");
                    text.AppendLine("  catch { Log \"MMAgent tweak skipped: $_\" }");
                    text.AppendLine("}");
                    break;
                case "gs-hibernation-off":
                    text.AppendLine("& powercfg.exe /hibernate off; Log \"Hibernation off (exit $LASTEXITCODE)\"");
                    break;
                case "sec-defender-signatures":
                    text.AppendLine("try { Update-MpSignature -ErrorAction Stop; Log 'Defender signatures updated' }");
                    text.AppendLine("catch { Log \"Defender signature update deferred to Windows Update: $_\" }");
                    break;
                case "gs-toolbox":
                    text.AppendLine(ToolboxShortcut);
                    break;
            }
        }
        foreach (var item in FirstBootComponents(recipe))
        {
            text.AppendLine();
            text.AppendLine("# --- component " + item.Id);
            foreach (var target in item.Targets)
                text.AppendLine((item.Kind == ComponentKind.Service ? "Disable-ServiceSafely " : "Disable-TaskSafely ") + Quote(target));
        }
        text.AppendLine();
        text.AppendLine("Log 'Post-install finished'");
        return Branding.Expand(text.ToString());
    }

    public static string SetupCompleteLines =>
        Marker + "\r\n" +
        "if exist \"%WINDIR%\\Setup\\Scripts\\" + Branding.Name + "\\PostInstall.ps1\" " +
        "\"%WINDIR%\\System32\\WindowsPowerShell\\v1.0\\powershell.exe\" -NoProfile -ExecutionPolicy Bypass " +
        "-File \"%WINDIR%\\Setup\\Scripts\\" + Branding.Name + "\\PostInstall.ps1\" >> \"%WINDIR%\\Setup\\Scripts\\" + Branding.Name + "\\PostInstall.log\" 2>&1\r\n";

    /// <summary>Writes the selected post-install files into a mounted image. Returns the relative paths written.</summary>
    public static IReadOnlyList<string> Write(string mount, BuildRecipe recipe, Action<string> log)
    {
        var written = new List<string>();
        if (!Selected(recipe)) return written;
        var scripts = Path.Combine(mount, ScriptDirectory);
        Directory.CreateDirectory(scripts);
        var script = Path.Combine(scripts, "PostInstall.ps1");
        File.WriteAllText(script, Script(recipe), new UTF8Encoding(true));
        written.Add(Path.GetRelativePath(mount, script));
        var setupComplete = Path.Combine(mount, "Windows", "Setup", "Scripts", "SetupComplete.cmd");
        var existing = File.Exists(setupComplete) ? File.ReadAllText(setupComplete) : "@echo off\r\n";
        if (!existing.Contains(Marker, StringComparison.Ordinal))
        {
            if (!existing.EndsWith('\n')) existing += "\r\n";
            File.WriteAllText(setupComplete, existing + SetupCompleteLines, new UTF8Encoding(false));
        }
        written.Add(Path.GetRelativePath(mount, setupComplete));
        if (recipe.SelectedOptions.Contains("gs-toolbox"))
        {
            var toolbox = Path.Combine(mount, ToolboxDirectory);
            Directory.CreateDirectory(toolbox);
            var path = Path.Combine(toolbox, "Toolbox.ps1");
            File.WriteAllText(path, ToolboxScript(), new UTF8Encoding(true));
            written.Add(Path.GetRelativePath(mount, path));
            var launcher = Path.Combine(toolbox, "Toolbox.cmd");
            File.WriteAllText(launcher, ToolboxLauncher(), Encoding.ASCII);
            written.Add(Path.GetRelativePath(mount, launcher));
        }
        foreach (var file in written) log("Post-install file written: " + file);
        return written;
    }
}
