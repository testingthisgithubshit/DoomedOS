using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Tiny11Builder.App;

/// <summary>
/// "Interface scale" (Auto / 100-200 %).
/// Auto follows the monitor's Windows display scaling (the app is PerMonitorV2 aware) and reacts when the window
/// moves to a monitor with another scale. A fixed value is an absolute scale (100 % = 96 DPI layout), so it looks
/// the same on every monitor. The content is laid out at 1/factor of the window and scaled back up; its
/// RasterizationScale is raised to match, so text and icons are rendered at the final pixel size and stay sharp.
/// The window is resized with the scale, and the choice is saved in %LOCALAPPDATA%\<Product>\ui-scale.json
/// and applied before the first frame.
/// </summary>
public sealed partial class MainWindow
{
    private const double BaseWidth = 1200, BaseHeight = 900;
    private int scalePercent;          // 0 = Auto
    private bool scaleReady;

    private string ScaleFile => Path.Combine(dataDirectory, "ui-scale.json");

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private double MonitorScale
    {
        get
        {
            if (Root.XamlRoot is { } root && root.RasterizationScale > 0) return root.RasterizationScale;
            var dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
            return dpi == 0 ? 1 : dpi / 96.0;
        }
    }

    /// <summary>Effective pixels-per-DIP the user asked for.</summary>
    private double TargetScale => scalePercent == 0 ? MonitorScale : scalePercent / 100.0;

    private static int ReadScalePercent(string file)
    {
        try
        {
            if (File.Exists(file))
            {
                var percent = JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("percent").GetInt32();
                return percent is 100 or 125 or 150 or 175 or 200 ? percent : 0;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException) { }
        return 0;
    }

    /// <summary>Called from the constructor: restores the choice and sizes the window before anything is shown.</summary>
    private void RestoreScaleBeforeFirstFrame()
    {
        scalePercent = ReadScalePercent(ScaleFile);
        ScaleChoice.SelectedIndex = scalePercent switch { 100 => 1, 125 => 2, 150 => 3, 175 => 4, 200 => 5, _ => 0 };
        ResizeWindowFor(TargetScale);
        ScaleHost.SizeChanged += (_, _) => ApplyScale();
        Root.Loaded += (_, _) =>
        {
            Root.XamlRoot.Changed += (_, _) => DispatcherQueue.TryEnqueue(ApplyScale);   // moved to another monitor
            scaleReady = true;
            ApplyScale();
        };
    }

    private void OnScaleChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!scaleReady || ScaleChoice.SelectedItem is not ComboBoxItem { Tag: string tag } || !int.TryParse(tag, out var percent)) return;
        if (percent == scalePercent) return;
        var before = TargetScale;
        scalePercent = percent;
        var after = TargetScale;
        if (AppWindow is { } window && before > 0)
            ResizeWindow(window.Size.Width * after / before, window.Size.Height * after / before);
        ApplyScale();
        try
        {
            Directory.CreateDirectory(dataDirectory);
            File.WriteAllText(ScaleFile, JsonSerializer.Serialize(new { percent }));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private void ResizeWindowFor(double scale) => ResizeWindow(BaseWidth * scale, BaseHeight * scale);

    private void ResizeWindow(double width, double height)
    {
        if (AppWindow is not { } window) return;
        if (window.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Maximized }) return;
        var area = DisplayArea.GetFromWindowId(window.Id, DisplayAreaFallback.Nearest).WorkArea;
        var w = (int)Math.Round(Math.Clamp(width, 640, Math.Max(640, area.Width)));
        var h = (int)Math.Round(Math.Clamp(height, 480, Math.Max(480, area.Height)));
        window.Resize(new Windows.Graphics.SizeInt32(w, h));
        var position = window.Position;
        var x = Math.Clamp(position.X, area.X, Math.Max(area.X, area.X + area.Width - w));
        var y = Math.Clamp(position.Y, area.Y, Math.Max(area.Y, area.Y + area.Height - h));
        if (x != position.X || y != position.Y) window.Move(new Windows.Graphics.PointInt32(x, y));
    }

    private void ApplyScale()
    {
        if (Root.XamlRoot is null) return;
        var monitor = MonitorScale;
        var factor = scalePercent == 0 ? 1 : scalePercent / 100.0 / monitor;
        if (Math.Abs(factor - 1) < 0.001)
        {
            Root.RenderTransform = null;
            Root.RasterizationScale = monitor;   // back to the monitor density (re-applied on monitor change)
            Root.Width = double.NaN;
            Root.Height = double.NaN;
            Root.HorizontalAlignment = HorizontalAlignment.Stretch;
            Root.VerticalAlignment = VerticalAlignment.Stretch;
            return;
        }
        Root.HorizontalAlignment = HorizontalAlignment.Left;
        Root.VerticalAlignment = VerticalAlignment.Top;
        Root.Width = Math.Max(1, ScaleHost.ActualWidth / factor);
        Root.Height = Math.Max(1, ScaleHost.ActualHeight / factor);
        Root.RenderTransformOrigin = new Windows.Foundation.Point(0, 0);
        Root.RenderTransform = new ScaleTransform { ScaleX = factor, ScaleY = factor };
        Root.RasterizationScale = monitor * factor;   // render text at the final pixel density: no bitmap stretch, no blur
    }
}
