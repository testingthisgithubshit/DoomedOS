using System.Runtime.InteropServices;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>
/// Custom entry point (DISABLE_XAML_GENERATED_MAIN): command-line arguments run the headless builder, no arguments start
/// the WinUI app exactly like the generated Main did.
/// </summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (CommandLine.IsCommandLine(args) && !MainWindow.UiTestRequested(args)) return RunHeadless(args);
        WindowIdentity.ApplyToProcess();
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Microsoft.UI.Xaml.Application.Start(callbackParams =>
        {
            var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(
                Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
        return 0;
    }

    private static int RunHeadless(string[] args)
    {
        // A WinExe has no console of its own. Reuse the caller's console unless output is already redirected.
        if (GetStdHandle(StdOutputHandle) == IntPtr.Zero && AttachConsole(AttachParentProcess))
        {
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
            Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
            Console.WriteLine();
        }
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
        return CommandLine.RunAsync(args, Console.Out, Console.Error, BuildAsync, cancel.Token).GetAwaiter().GetResult();
    }

    private static async Task<BuildResult> BuildAsync(BuildRecipe recipe, IProgress<BuildProgress> progress, CancellationToken token)
    {
        if (!ToolLocator.IsAdministrator) throw new InvalidOperationException("Run " + Branding.ExeName + " as administrator to build.");
        var dism = string.IsNullOrWhiteSpace(recipe.DismPath) ? ToolLocator.FindDism(message => progress.Report(new("Tools", message))) : recipe.DismPath;
        var oscdimg = recipe.OscdimgPath;
        if (string.IsNullOrWhiteSpace(oscdimg))
        {
            using var client = OfficialImageDownloader.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(60);
            var tools = Path.Combine(Branding.DataDirectory, "tools");
            oscdimg = await new OscdimgAcquirer(client).EnsureAsync(tools, new Progress<string>(text => progress.Report(new("Tools", text))), token)
                .ConfigureAwait(false);
        }
        if (string.IsNullOrWhiteSpace(recipe.WorkspacePath))
            recipe = recipe with { WorkspacePath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(recipe.OutputPath))!, Branding.Name + "-work") };
        var engine = new BuildEngine(new ProcessRunner(), new MediaSourceFactory(), new OfflineRegistry(), new ImageOperations(), new BuildHost());
        return await engine.BuildAsync(recipe with { DismPath = dism, OscdimgPath = oscdimg }, progress, token).ConfigureAwait(false);
    }

    private const int AttachParentProcess = -1;
    private const int StdOutputHandle = -11;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int handle);
}
