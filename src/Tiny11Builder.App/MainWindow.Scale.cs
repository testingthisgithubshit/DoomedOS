using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Tiny11Builder.App;

/// <summary>
/// "Interface scale" (Auto / 100-200 %). Auto follows Windows display scaling (the app is PerMonitorV2 aware).
/// A fixed value multiplies the Windows scale: the root is laid out at 1/scale of the window and rendered
/// with a ScaleTransform, so text is re-laid out at the new size rather than bitmap-stretched.
/// The choice is saved in %LOCALAPPDATA%\<Product>\ui-scale.json.
/// </summary>
public sealed partial class MainWindow
{
    private double uiScale = 1;
    private bool loadingScale;

    private string ScaleFile => Path.Combine(dataDirectory, "ui-scale.json");

    private void InitializeScale()
    {
        var percent = 0;
        try
        {
            if (File.Exists(ScaleFile))
                percent = JsonDocument.Parse(File.ReadAllText(ScaleFile)).RootElement.GetProperty("percent").GetInt32();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException) { }
        loadingScale = true;
        ScaleChoice.SelectedIndex = percent switch { 100 => 1, 125 => 2, 150 => 3, 175 => 4, 200 => 5, _ => 0 };
        loadingScale = false;
        uiScale = percent == 0 ? 1 : percent / 100.0;
        Root.SizeChanged += (_, _) => ApplyScale();
        ApplyScale();
    }

    private void OnScaleChanged(object sender, SelectionChangedEventArgs args)
    {
        if (loadingScale || ScaleChoice.SelectedItem is not ComboBoxItem { Tag: string tag } || !int.TryParse(tag, out var percent)) return;
        uiScale = percent == 0 ? 1 : percent / 100.0;
        ApplyScale();
        try { File.WriteAllText(ScaleFile, JsonSerializer.Serialize(new { percent })); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private void ApplyScale()
    {
        if (Root.Parent is not FrameworkElement host) return;
        if (Math.Abs(uiScale - 1) < 0.001)
        {
            Root.RenderTransform = null;
            Root.Width = double.NaN;
            Root.Height = double.NaN;
            Root.HorizontalAlignment = HorizontalAlignment.Stretch;
            Root.VerticalAlignment = VerticalAlignment.Stretch;
            return;
        }
        Root.HorizontalAlignment = HorizontalAlignment.Left;
        Root.VerticalAlignment = VerticalAlignment.Top;
        Root.Width = host.ActualWidth / uiScale;
        Root.Height = host.ActualHeight / uiScale;
        Root.RenderTransformOrigin = new Windows.Foundation.Point(0, 0);
        Root.RenderTransform = new ScaleTransform { ScaleX = uiScale, ScaleY = uiScale };
    }
}
