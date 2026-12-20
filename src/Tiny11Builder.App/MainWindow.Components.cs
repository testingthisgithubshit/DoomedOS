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

    // Loaded recipes may list a component without the components that need it; those are removed with it.
    private string[] SelectedComponentIds => ComponentCatalog.WithDependents(selectedComponents);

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
        // Rows created ticked raise Checked while the list is built; they must not cascade or rebuild the list.
        var wasSyncing = syncingComponents;
        syncingComponents = true;
        try { BuildComponentListCore(); }
        finally { syncingComponents = wasSyncing; }
    }

    private void BuildComponentListCore()
    {
        if (ComponentGroups is null || ComponentSearch is null || ComponentKindFilter is null) return;
        ComponentGroups.Children.Clear();
        ComponentGroups.Spacing = 0;
        var query = ComponentSearch.Text.Trim();
        var filter = (ComponentKindFilter.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
        bool Matches(ComponentItem item) =>
            (filter.Length == 0 || (filter == "Locked" ? item.Locked : filter == "Necessary" ? item.Necessity == ComponentNecessity.Necessary :
                filter == "Optional" ? !item.Locked && item.Necessity == ComponentNecessity.Optional : !item.Locked && item.Kind.ToString() == filter)) &&
            (query.Length == 0 || item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             item.Description.Contains(query, StringComparison.OrdinalIgnoreCase) || item.Group.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             item.StackGroup.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             item.Targets.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)));
        var matched = ComponentCatalog.All.Where(Matches).ToHashSet();
        // Stacks stay together: when one member matches, its whole stack is shown.
        var stackHits = matched.Where(item => item.StackGroup.Length > 0).Select(item => item.StackGroup).ToHashSet(StringComparer.Ordinal);
        bool Shown(ComponentItem item) => matched.Contains(item) || stackHits.Contains(item.StackGroup);
        var placed = new HashSet<string>(StringComparer.Ordinal);

        void Place(ComponentItem item)
        {
            if (!placed.Add(item.Id)) return;
            if (item.StackGroup.Length == 0) { ComponentGroups.Children.Add(ComponentRow(item)); return; }
            var members = ComponentCatalog.StackOrder(item.StackGroup).Where(Shown).ToArray();
            foreach (var member in members) placed.Add(member.Id);
            ComponentGroups.Children.Add(members.Length > 1 ? ComponentStack(item.StackGroup, members) : ComponentRow(members.Length == 1 ? members[0] : item));
        }

        foreach (var kind in Enum.GetValues<ComponentKind>())
        {
            var inKind = ComponentCatalog.All.Where(item => !item.Locked && item.Kind == kind && Shown(item)).ToArray();
            if (inKind.Length == 0) continue;
            AddComponentHeading(ComponentKindTitle(kind), false);
            foreach (var item in inKind) Place(item);
        }
        var locked = ComponentCatalog.All.Where(item => item.Locked && Shown(item)).ToArray();
        if (locked.Length > 0)
        {
            AddComponentHeading(UiText.GetOrEnglish("Components.LockedHeading", "Locked (kept in DoomedOS)"), true);
            foreach (var item in locked) Place(item);
        }
        if (matched.Count == 0 && stackHits.Count == 0)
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

    /// <summary>A connected stack: the base component on top, the related or dependent components indented beneath it.</summary>
    private Border ComponentStack(string group, IReadOnlyList<ComponentItem> members)
    {
        var stack = new StackPanel { Spacing = 0 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(4, 6, 4, 2) };
        header.Children.Add(new FontIcon { Glyph = "\uE8FD", FontSize = 14, Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
        header.Children.Add(new TextBlock
        {
            Text = UiText.GetOrEnglish("Components.Stack", "Stack") + ": " + group + " · " + members.Count + " " + UiText.GetOrEnglish("Components.Linked", "linked components"),
            Style = Resource<Style>("BodyStrongTextBlockStyle"), Foreground = Resource<Brush>("TextFillColorSecondaryBrush")
        });
        stack.Children.Add(header);
        foreach (var member in members)
        {
            var row = ComponentRow(member, inStack: true);
            if (!ReferenceEquals(member, members[0]))
            {
                var linked = new Grid();
                linked.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                linked.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var bar = new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Center, Background = Resource<Brush>("AccentFillColorDefaultBrush"), Opacity = 0.5, Margin = new Thickness(0, 0, 0, 0) };
                linked.Children.Add(bar);
                Grid.SetColumn(row, 1);
                linked.Children.Add(row);
                stack.Children.Add(linked);
            }
            else stack.Children.Add(row);
        }
        return new Border { Style = Resource<Style>("Card"), Padding = new Thickness(6, 2, 6, 6), Margin = new Thickness(0, 4, 0, 4), Child = stack };
    }

    private static Border NecessityBadge(ComponentItem item)
    {
        var necessary = item.Necessity == ComponentNecessity.Necessary;
        var badge = new Border
        {
            Style = Resource<Style>("OptionTag"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0),
            Background = Resource<Brush>(item.Locked ? "SubtleFillColorTertiaryBrush" : necessary ? "SystemFillColorCautionBackgroundBrush" : "SubtleFillColorSecondaryBrush"),
            Child = new TextBlock
            {
                Text = item.NecessityLabel, Style = Resource<Style>("CaptionTextBlockStyle"),
                Foreground = Resource<Brush>(necessary && !item.Locked ? "SystemFillColorCautionBrush" : "TextFillColorSecondaryBrush")
            }
        };
        if (item.NecessityNote.Length > 0) ToolTipService.SetToolTip(badge, item.NecessityNote);
        return badge;
    }

    private Border ComponentRow(ComponentItem item, bool inStack = false)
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
        var badges = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top };
        badges.Children.Add(NecessityBadge(item));
        var size = SizeBadge(item.SizeLabel);
        size.Margin = new Thickness(0);
        badges.Children.Add(size);
        Grid.SetColumn(badges, 1);
        title.Children.Add(badges);
        text.Children.Add(title);
        if (item.Necessity == ComponentNecessity.Necessary && item.NecessityNote.Length > 0)
            text.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Components.NeededBy", "Needed for:") + " " + item.NecessityNote,
                Style = Resource<Style>("CaptionTextBlockStyle"), TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
        foreach (var dep in item.DependsOn)
            if (ComponentCatalog.Find(dep) is { } parent)
                text.Children.Add(new TextBlock { Text = "↳ " + UiText.GetOrEnglish("Components.Requires", "Requires") + " " + parent.Title +
                    (selectedComponents.Contains(parent.Id) ? " · " + UiText.GetOrEnglish("Components.RemovedWithParent", "removed with it") : ""),
                    Style = Resource<Style>("CaptionTextBlockStyle"), TextWrapping = TextWrapping.Wrap });
        var dependents = ComponentCatalog.Dependents(item.Id);
        if (dependents.Count > 0)
            text.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Components.RequiredBy", "Required by:") + " " + string.Join(", ", dependents.Select(d => d.Title)) +
                " · " + UiText.GetOrEnglish("Components.RemovesDependents", "removing this also removes them"),
                Style = Resource<Style>("CaptionTextBlockStyle"), TextWrapping = TextWrapping.Wrap });
        else if (inStack && item.DependsOn.Length == 0 && item.StackGroup.Length > 0)
            text.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Components.PartOf", "Part of") + " " + item.StackGroup,
                Style = Resource<Style>("CaptionTextBlockStyle"), Foreground = Resource<Brush>("TextFillColorTertiaryBrush") });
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
        box.Checked += (_, _) =>
        {
            if (syncingComponents) return;
            selectedComponents.Add(item.Id);
            // Dependents cannot work without this component, so they are removed with it.
            var added = ComponentCatalog.Dependents(item.Id).Where(d => selectedComponents.Add(d.Id)).ToArray();
            Paint(); UpdateComponentTotal();
            if (added.Length > 0) { ShowComponentNotice(item.Title + ": " + UiText.GetOrEnglish("Components.AlsoSelected", "also selected for removal because they require it:") + " " + string.Join(", ", added.Select(d => d.Title))); RefreshComponentList(); }
        };
        box.Unchecked += (_, _) =>
        {
            if (syncingComponents) return;
            selectedComponents.Remove(item.Id);
            // Keeping a component also keeps the components it requires.
            var kept = item.DependsOn.SelectMany(dep => new[] { dep }.Concat(Parents(dep))).Distinct(StringComparer.Ordinal)
                .Where(id => selectedComponents.Remove(id)).Select(id => ComponentCatalog.Find(id)?.Title ?? id).ToArray();
            Paint(); UpdateComponentTotal();
            if (kept.Length > 0) { ShowComponentNotice(item.Title + ": " + UiText.GetOrEnglish("Components.AlsoKept", "also kept because it requires:") + " " + string.Join(", ", kept)); RefreshComponentList(); }
        };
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
        if (inStack) row.Margin = new Thickness(0, 2, 0, 2);
        return row;
    }

    private bool syncingComponents;
    private TextBlock? componentNotice;

    private static IEnumerable<string> Parents(string id) =>
        (ComponentCatalog.Find(id)?.DependsOn ?? []).SelectMany(dep => new[] { dep }.Concat(Parents(dep)));

    private void ShowComponentNotice(string message)
    {
        if (componentNotice is null)
        {
            componentNotice = new TextBlock { Style = Resource<Style>("Hint"), TextWrapping = TextWrapping.Wrap };
            var index = ComponentGroups.Parent is StackPanel panel ? panel.Children.IndexOf(ComponentGroups) : -1;
            if (index >= 0 && ComponentGroups.Parent is StackPanel host) host.Children.Insert(index, componentNotice);
        }
        componentNotice.Text = message;
        componentNotice.Visibility = Visibility.Visible;
    }

    /// <summary>Rebuilds the list after linked selections changed, without re-entering the checkbox handlers.</summary>
    private void RefreshComponentList()
    {
        syncingComponents = true;
        try { BuildComponentList(); }
        finally { syncingComponents = false; }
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
