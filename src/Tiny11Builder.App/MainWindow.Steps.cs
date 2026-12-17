using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>
/// The three choice steps (Choose changes, Ghost Spectre features, Tiny11 Core features). Each lists its options
/// under action headings with verb-first titles. The Tiny11 Core step also shows the lock-breaking Core items
/// greyed out with a lock icon; they are never selectable.
/// </summary>
public sealed partial class MainWindow
{
    private CheckBox? ghostRiskConsent;
    private CheckBox? coreCompactMirror, coreRedundantMirror;

    private static string GroupKey(OptionGroup group) => "Group." + group;

    private string GroupTitle(OptionGroup group) => UiText.GetOrEnglish(GroupKey(group), OptionPresentation.GroupTitleEnglish(group));

    private void BuildStepLists()
    {
        BuildStepList(ComponentsGroups, WizardStep.Components);
        BuildStepList(GhostGroups, WizardStep.GhostSpectre);
        BuildStepList(CoreGroups, WizardStep.Tiny11Core);
    }

    private void BuildStepList(StackPanel host, WizardStep step)
    {
        host.Children.Clear();
        host.Spacing = 0;
        var inStep = options.Where(choice => OptionPresentation.StepOf(choice.Option) == step &&
                                             !OptionPresentation.IsLockedId(choice.Option.Id)).ToArray();
        foreach (var group in Enum.GetValues<OptionGroup>())
        {
            var members = inStep.Where(choice => OptionPresentation.GroupOf(choice.Option) == group).ToArray();
            if (members.Length == 0) continue;
            var security = group == OptionGroup.SecurityWeakening;
            var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, host.Children.Count == 0 ? 0 : 16, 0, 0) };
            if (security)
                heading.Children.Add(new FontIcon { Glyph = "\uE7BA", FontSize = 16, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
            heading.Children.Add(new TextBlock
            {
                Text = GroupTitle(group), Style = Resource<Style>("GroupHeader"),
                Foreground = security ? Resource<Brush>("SystemFillColorCautionBrush") : Resource<Brush>("TextFillColorPrimaryBrush")
            });
            host.Children.Add(heading);
            foreach (var choice in members) host.Children.Add(OptionRow(choice, security));
            if (security)
            {
                var consent = new CheckBox { Content = NativePayloadConsent.Content, IsChecked = NativePayloadConsent.IsChecked };
                consent.Checked += OnStepRiskConsent;
                consent.Unchecked += OnStepRiskConsent;
                if (step == WizardStep.GhostSpectre) ghostRiskConsent = consent;
                else if (step == WizardStep.Tiny11Core) coreRiskConsent = consent;
                host.Children.Add(consent);
            }
        }
        if (step == WizardStep.Tiny11Core) AddCoreExtras(host);
    }

    private static bool IsInside(DependencyObject source, DependencyObject ancestor)
    {
        for (DependencyObject? current = source; current is not null; current = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(current))
            if (ReferenceEquals(current, ancestor)) return true;
        return false;
    }

    private CheckBox? coreRiskConsent;

    /// <summary>
    /// One option row: a visible CheckBox (the whole row toggles it) bound two-way to Selected, then the
    /// verb-first title (BodyStrong 14), description (Body 14, secondary) and "category · id · kind" (Caption).
    /// </summary>
    private static Border OptionRow(OptionChoice choice, bool security)
    {
        var text = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        if (security) title.Children.Add(new FontIcon { Glyph = "\uE7BA", FontSize = 14, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
        var titleText = new TextBlock { Text = choice.Title, TextWrapping = TextWrapping.Wrap, Style = Resource<Style>("BodyStrongTextBlockStyle") };
        title.Children.Add(titleText);
        // Every option shows its approximate disk saving, or "registry only, ~0 MB".
        var titleRow = new Grid { ColumnSpacing = 8 };
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var size = SizeBadge(ComponentCatalog.OptionSizeLabel(choice.Option));
        Grid.SetColumn(size, 1);
        titleRow.Children.Add(title);
        titleRow.Children.Add(size);
        text.Children.Add(titleRow);
        text.Children.Add(new TextBlock { Text = choice.Description, TextWrapping = TextWrapping.Wrap, Style = Resource<Style>("BodyTextBlockStyle"),
            Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
        // The technical line ("category · id · kind") becomes a small Caption tag under the description.
        text.Children.Add(new Border
        {
            Style = Resource<Style>("OptionTag"),
            Child = new TextBlock { Text = choice.TechnicalDetail.Replace("\r", "").Replace("\n", " · "), Style = Resource<Style>("CaptionTextBlockStyle"), TextWrapping = TextWrapping.Wrap,
                Foreground = Resource<Brush>("TextFillColorTertiaryBrush") }
        });
        // SettingsCard layout: checkbox on the left, vertically centred against the text block. The checkbox is a fixed
        // 32x32 square with no content, so its glyph cannot drop below the text.
        var box = new CheckBox
        {
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Center,
            Width = 32, Height = 32, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), Margin = new Thickness(0), Tag = choice
        };
        box.SetBinding(Microsoft.UI.Xaml.Controls.Primitives.ToggleButton.IsCheckedProperty,
            new Binding { Source = choice, Path = new PropertyPath(nameof(OptionChoice.Selected)), Mode = BindingMode.TwoWay });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, choice.Title);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(box, choice.Description);
        var layout = new Grid { ColumnSpacing = 12, VerticalAlignment = VerticalAlignment.Center };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(text, 1);
        text.VerticalAlignment = VerticalAlignment.Center;
        layout.Children.Add(box);
        layout.Children.Add(text);
        // The whole row toggles the checkbox.
        layout.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        layout.Tapped += (_, args) =>
        {
            if (args.OriginalSource is DependencyObject source && IsInside(source, box)) return;
            box.IsChecked = box.IsChecked != true;
        };
        var row = new Border { Style = Resource<Style>("OptionRowCard"), Child = layout };
        // SettingsCard behaviour: a subtle hover fill, and an accent edge while the option is ticked.
        void Paint(bool hover)
        {
            row.Background = Resource<Brush>(hover ? "CardBackgroundFillColorSecondaryBrush" : "CardBackgroundFillColorDefaultBrush");
            row.BorderBrush = Resource<Brush>(choice.Selected ? "AccentFillColorDefaultBrush" : "CardStrokeColorDefaultBrush");
        }
        row.PointerEntered += (_, _) => Paint(true);
        row.PointerExited += (_, _) => Paint(false);
        row.PointerCanceled += (_, _) => Paint(false);
        box.Checked += (_, _) => Paint(false);
        box.Unchecked += (_, _) => Paint(false);
        row.Loaded += (_, _) => Paint(false);
        return row;
    }

    private void OnStepRiskConsent(object sender, RoutedEventArgs args)
    {
        if (sender is not CheckBox box) return;
        if (NativePayloadConsent.IsChecked != box.IsChecked) NativePayloadConsent.IsChecked = box.IsChecked;
        SyncRiskConsent();
    }

    private void SyncRiskConsent()
    {
        foreach (var consent in new[] { ghostRiskConsent, coreRiskConsent })
            if (consent is not null && consent.IsChecked != NativePayloadConsent.IsChecked) consent.IsChecked = NativePayloadConsent.IsChecked;
    }

    private void AddCoreExtras(StackPanel host)
    {
        // Core-style build settings, mirrored from Build settings so they can be chosen here too.
        host.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Core.BuildSettings", "Core-style build settings (same switches as Build settings)"),
            Style = Resource<Style>("GroupHeader") });
        coreCompactMirror = MirrorSwitch(CompactCheck, UiText.GetOrEnglish("Core.Compact", "Use compact installation (Compresses system files, like Core's smaller footprint)"));
        coreRedundantMirror = MirrorSwitch(RedundantDataCheck, UiText.GetOrEnglish("Core.Redundant", "Remove redundant image data (offline cache, archived logs, crash reports)"));
        host.Children.Add(coreCompactMirror);
        host.Children.Add(coreRedundantMirror);

        var lockedHeading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        lockedHeading.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 16 });
        lockedHeading.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Core.LockedHeading", "Locked Core items"), Style = Resource<Style>("GroupHeader") });
        host.Children.Add(lockedHeading);
        foreach (var item in OptionPresentation.LockedCoreItems)
        {
            var text = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            title.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 14 });
            title.Children.Add(new TextBlock { Text = LockedTitle(item), Style = Resource<Style>("BodyStrongTextBlockStyle"), TextWrapping = TextWrapping.Wrap });
            text.Children.Add(title);
            text.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Core.LockedKept", "Locked: kept in DoomedOS") + " " + UiText.FromEnglish(item.Why),
                Style = Resource<Style>("BodyTextBlockStyle"), TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
            var box = new CheckBox
            {
                IsEnabled = false, IsChecked = false, Width = 32, Height = 32, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, LockedTitle(item) + ". " + UiText.GetOrEnglish("Core.LockedKept", "Locked: kept in DoomedOS"));
            var lockedLayout = new Grid { ColumnSpacing = 12 };
            lockedLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lockedLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(text, 1);
            lockedLayout.Children.Add(box);
            lockedLayout.Children.Add(text);
            host.Children.Add(new Border { Style = Resource<Style>("OptionRowCard"), Opacity = 0.6, Child = lockedLayout });
        }
    }

    private static string LockedTitle(OptionPresentation.LockedCoreItem item) => UiText.GetOrEnglish("Locked." + item.Id, item.Title);

    private CheckBox MirrorSwitch(ToggleSwitch source, string label)
    {
        var box = new CheckBox { Content = label, IsChecked = source.IsOn };
        box.Checked += (_, _) => { if (!source.IsOn) source.IsOn = true; };
        box.Unchecked += (_, _) => { if (source.IsOn) source.IsOn = false; };
        source.Toggled += (_, _) => { if (box.IsChecked != source.IsOn) box.IsChecked = source.IsOn; };
        return box;
    }
}

public sealed partial class MainWindow
{
    private bool syncingFooterConsent;

    /// <summary>Shows the acceptance checkbox next to Next while a ticked option needs it, naming those options.</summary>
    private void UpdateFooterRiskConsent(bool needed)
    {
        if (FooterRiskConsent is null) return;
        var risky = needed && step is >= 2 and <= 4 && !busy;
        FooterRiskConsent.Visibility = risky ? Visibility.Visible : Visibility.Collapsed;
        syncingFooterConsent = true;
        FooterRiskConsent.IsChecked = NativePayloadConsent.IsChecked == true || ExpertConsent.IsChecked == true;
        syncingFooterConsent = false;
        if (!risky) return;
        var reasons = ChoiceSteps.AcceptanceReasons(options.Where(o => o.Selected).Select(o => o.Option.Id)).ToList();
        if (inventory.Any(i => i.Selected) || pendingActions.Length > 0) reasons.Add(UiText.GetOrEnglish("Risk.IndividualRemovals", "individual component removals"));
        NavigationHint.Text = UiText.GetOrEnglish("Risk.NeededFor", "Risk acceptance needed for:") + " " + string.Join(", ", reasons);
        NavigationHint.Visibility = Visibility.Visible;
    }

    private void OnFooterRiskConsent(object sender, RoutedEventArgs args)
    {
        if (syncingFooterConsent || !initialized) return;
        NativePayloadConsent.IsChecked = FooterRiskConsent.IsChecked == true;
        if (FooterRiskConsent.IsChecked != true) ExpertConsent.IsChecked = false;
        SyncRiskConsent();
        UpdateCounts();
    }
}
