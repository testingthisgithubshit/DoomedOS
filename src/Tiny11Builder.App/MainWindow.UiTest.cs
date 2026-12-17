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
        // Optional "/ui-test-scale 150": the Interface scale setting, applied exactly as the flyout choice does.
        var scaleIndex = Array.FindIndex(args, a => a.Equals("/ui-test-scale", StringComparison.OrdinalIgnoreCase));
        var scale = scaleIndex >= 0 && scaleIndex + 1 < args.Length && int.TryParse(args[scaleIndex + 1], out var parsed) ? parsed : 0;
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
            reached = 8;
            if (scale is 100 or 125 or 150 or 175 or 200)
            {
                ScaleChoice.SelectedIndex = scale switch { 100 => 1, 125 => 2, 150 => 3, 175 => 4, _ => 5 };
                scaleReady = true;
                OnScaleChanged(ScaleChoice, null!);
            }
            GoStep(which switch
            {
                "welcome" => 0, "image" or "source" => 1, "ghost" => 3, "core" => 4,
                "components" => 5, "settings" => 6, "review" => 7, "build" => 8, _ => 2
            });
        });
    }
}
