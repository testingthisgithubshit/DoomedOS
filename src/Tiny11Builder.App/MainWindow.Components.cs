using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>
/// The "Remove components" step: extra apps, capabilities, optional features, services and scheduled tasks from
/// <see cref="ComponentCatalog"/>, grouped, searchable and filterable by kind, with each size and the running total.
/// Locked items are listed greyed out and can never be ticked.
/// </summary>
public sealed partial class MainWindow
{
    private readonly HashSet<string> selectedComponents = new(StringComparer.Ordinal);

    private string[] SelectedComponentIds =>
        ComponentCatalog.All.Where(item => !item.Locked && selectedComponents.Contains(item.Id)).Select(item => item.Id).ToArray();

    private void OnComponentSearchChanged(object sender, TextChangedEventArgs args) => BuildComponentList();
    private void OnComponentKindChanged(object sender, SelectionChangedEventArgs args) => BuildComponentList();

    private static string ComponentKindTitle(ComponentKind kind) => kind switch
    {
        ComponentKind.App => UiText.GetOrEnglish("Kind.App", "Apps"),
        ComponentKind.Capability => UiText.GetOrEnglish("Kind.Capability", "Capabilities"),
        ComponentKind.Feature => UiText.GetOrEnglish("Kind.Feature", "Features"),
        ComponentKind.Service => UiText.GetOrEnglish("Kind.Service", "Services"),
        ComponentKind.Task => UiText.GetOrEnglish("Kind.Task", "Scheduled tasks"),
        _ => UiText.GetOrEnglish("Kind.Payload", "Other payloads")
    };

    private void BuildComponentList()
    {
        if (ComponentGroups is null || ComponentSearch is null || ComponentKindFilter is null) return;
        ComponentGroups.Children.Clear();
        ComponentGroups.Spacing = 0;
        var query = ComponentSearch.Text.Trim();
        var filter = (ComponentKindFilter.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
        var visible = ComponentCatalog.All.Where(item =>
            (filter.Length == 0 || (filter == "Locked" ? item.Locked : !item.Locked && item.Kind.ToString() == filter)) &&
            (query.Length == 0 || item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             item.Description.Contains(query, StringComparison.OrdinalIgnoreCase) || item.Group.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             item.Targets.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)))).ToArray();
        foreach (var kindGroup in visible.Where(item => !item.Locked).GroupBy(item => item.Kind))
        {
            AddComponentHeading(ComponentKindTitle(kindGroup.Key), false);
            foreach (var item in kindGroup) ComponentGroups.Children.Add(ComponentRow(item));
        }
        var locked = visible.Where(item => item.Locked).ToArray();
        if (locked.Length > 0)
        {
            AddComponentHeading(UiText.GetOrEnglish("Components.LockedHeading", "Locked (kept in DoomedOS)"), true);
            foreach (var item in locked) ComponentGroups.Children.Add(ComponentRow(item));
        }
        if (visible.Length == 0)
            ComponentGroups.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Components.NoMatch", "No component matches the search."), Style = Resource<Style>("Hint") });
        UpdateComponentTotal();
    }

    private void AddComponentHeading(string text, bool locked)
    {
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, ComponentGroups.Children.Count == 0 ? 0 : 16, 0, 0) };
        if (locked) heading.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 16 });
        heading.Children.Add(new TextBlock { Text = text, Style = Resource<Style>("GroupHeader") });
        ComponentGroups.Children.Add(heading);
    }

    private Border ComponentRow(ComponentItem item)
    {
        var text = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        var title = new Grid { ColumnSpacing = 8 };
        title.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        title.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (item.Locked) name.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 14 });
        else if (item.Caution) name.Children.Add(new FontIcon { Glyph = "\uE7BA", FontSize = 14, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
        name.Children.Add(new TextBlock { Text = item.Title, Style = Resource<Style>("BodyStrongTextBlockStyle"), TextWrapping = TextWrapping.Wrap });
        title.Children.Add(name);
        var size = SizeBadge(item.SizeLabel);
        Grid.SetColumn(size, 1);
        title.Children.Add(size);
        text.Children.Add(title);
        text.Children.Add(new TextBlock
        {
            Text = item.Locked ? UiText.GetOrEnglish("Core.LockedKept", "Locked: kept in DoomedOS") + " " + item.LockReason + " " + item.Description : item.Description,
            Style = Resource<Style>("BodyTextBlockStyle"), TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorSecondaryBrush")
        });
        text.Children.Add(new Border
        {
            Style = Resource<Style>("OptionTag"),
            Child = new TextBlock { Text = item.Group + " · " + item.Kind + " · " + string.Join(", ", item.Targets), Style = Resource<Style>("CaptionTextBlockStyle"),
                TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorTertiaryBrush") }
        });
        var box = new CheckBox
        {
            IsEnabled = !item.Locked, IsChecked = !item.Locked && selectedComponents.Contains(item.Id),
            Width = 32, Height = 32, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, item.Title + ", " + item.SizeLabel);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(box, item.Description);
        var row = new Border { Style = Resource<Style>("OptionRowCard"), Opacity = item.Locked ? 0.6 : 1 };
        void Paint() => row.BorderBrush = Resource<Brush>(box.IsChecked == true ? "AccentFillColorDefaultBrush" : "CardStrokeColorDefaultBrush");
        box.Checked += (_, _) => { selectedComponents.Add(item.Id); Paint(); UpdateComponentTotal(); };
        box.Unchecked += (_, _) => { selectedComponents.Remove(item.Id); Paint(); UpdateComponentTotal(); };
        var layout = new Grid { ColumnSpacing = 12, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(text, 1);
        layout.Children.Add(box);
        layout.Children.Add(text);
        if (!item.Locked)
            layout.Tapped += (_, args) =>
            {
                if (args.OriginalSource is DependencyObject source && IsInside(source, box)) return;
                box.IsChecked = box.IsChecked != true;
            };
        row.Child = layout;
        row.Loaded += (_, _) => Paint();
        return row;
    }

    /// <summary>The small size pill shown on every option and component row.</summary>
    private static Border SizeBadge(string label) => new()
    {
        Style = Resource<Style>("OptionTag"), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right,
        Child = new TextBlock { Text = label, Style = Resource<Style>("CaptionTextBlockStyle"), Foreground = Resource<Brush>("TextFillColorSecondaryBrush") }
    };

    private void UpdateComponentTotal()
    {
        if (ComponentTotal is null) return;
        var ids = SelectedComponentIds;
        var services = ComponentCatalog.Selected(ids).Count(item => item.Kind is ComponentKind.Service or ComponentKind.Task);
        ComponentTotal.Text = UiText.GetOrEnglish("Components.Total", "Selected: {0} components, estimated saving {1} installed ({2} services/tasks disabled only).")
            .Replace("{0}", ids.Length.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{1}", ComponentCatalog.FormatMB(ComponentCatalog.TotalMB(ids)), StringComparison.Ordinal)
            .Replace("{2}", services.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>Estimated saving of everything ticked on the option steps plus the components step.</summary>
    private string EstimatedSavings(BuildRecipe recipe)
    {
        var optionMb = recipe.SelectedOptions.Sum(ComponentCatalog.OptionSizeMB);
        var componentMb = ComponentCatalog.TotalMB(recipe.Components);
        return UiText.GetOrEnglish("Review.Savings", "Estimated saving (installed size, rounded): options {0}, extra components {1}, total {2}.")
            .Replace("{0}", ComponentCatalog.FormatMB(optionMb), StringComparison.Ordinal)
            .Replace("{1}", ComponentCatalog.FormatMB(componentMb), StringComparison.Ordinal)
            .Replace("{2}", ComponentCatalog.FormatMB(optionMb + componentMb), StringComparison.Ordinal);
    }

    private void LoadComponents(IEnumerable<string>? ids)
    {
        selectedComponents.Clear();
        foreach (var id in ids ?? []) selectedComponents.Add(id);
        BuildComponentList();
    }
}
