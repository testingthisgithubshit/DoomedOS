using Microsoft.UI.Xaml;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>
/// CI screenshot hook: <c>DoomedOS.exe /ui-test-step choose|ghost|core</c> opens the window, picks the Compact
/// edition exactly as the card does, and jumps to that step without needing an inspected image. It only works
/// when the environment variable DOOMEDOS_UI_TEST=1 is set (CI sets it), so normal users cannot reach it.
/// </summary>
public sealed partial class MainWindow
{
    internal static bool UiTestRequested(IReadOnlyList<string> args) =>
        Environment.GetEnvironmentVariable("DOOMEDOS_UI_TEST") == "1" &&
        args.Any(a => a.Equals("/ui-test-step", StringComparison.OrdinalIgnoreCase));

    private void StartUiTestIfRequested()
    {
        var args = Environment.GetCommandLineArgs();
        if (!UiTestRequested(args)) return;
        var index = Array.FindIndex(args, a => a.Equals("/ui-test-step", StringComparison.OrdinalIgnoreCase));
        var which = index + 1 < args.Length ? args[index + 1].ToLowerInvariant() : "choose";
        Root.Loaded += (_, _) => DispatcherQueue.TryEnqueue(() =>
        {
            var edition = Editions.Get("compact").CreateRecipe();
            applyingMode = true;
            ModeChoice.SelectedIndex = (int)BuildMode.Custom;
            RecipeSelection.ApplyGroups(options, edition.SelectedOptions);
            applyingMode = false;
            LocalAccountCheck.IsOn = edition.PreferLocalAccount;
            selectedEdition = "compact";
            UpdateModePresentation();
            UpdateCounts();
            reached = 7;
            GoStep(which switch { "ghost" => 3, "core" => 4, _ => 2 });
        });
    }
}
