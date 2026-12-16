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
        var inStep = options.Where(choice => OptionPresentation.StepOf(choice.Option) == step &&
                                             !OptionPresentation.IsLockedId(choice.Option.Id)).ToArray();
        foreach (var group in Enum.GetValues<OptionGroup>())
        {
            var members = inStep.Where(choice => OptionPresentation.GroupOf(choice.Option) == group).ToArray();
            if (members.Length == 0) continue;
            var security = group == OptionGroup.SecurityWeakening;
            var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
            if (security)
                heading.Children.Add(new FontIcon { Glyph = "\uE7BA", FontSize = 16, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
            heading.Children.Add(new TextBlock
            {
                Text = GroupTitle(group), FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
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

    private CheckBox? coreRiskConsent;

    private static Border OptionRow(OptionChoice choice, bool security)
    {
        var text = new StackPanel { Spacing = 5, Margin = new Thickness(6, 0, 0, 0) };
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (security) title.Children.Add(new FontIcon { Glyph = "\uE7BA", FontSize = 14, Foreground = Resource<Brush>("SystemFillColorCautionBrush") });
        title.Children.Add(new TextBlock { Text = choice.Title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        text.Children.Add(title);
        text.Children.Add(new TextBlock { Text = choice.Description, FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
        text.Children.Add(new TextBlock { Text = choice.Category, FontSize = 11, Foreground = Resource<Brush>("TextFillColorTertiaryBrush") });
        var box = new CheckBox { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = text };
        box.SetBinding(Microsoft.UI.Xaml.Controls.Primitives.ToggleButton.IsCheckedProperty,
            new Binding { Source = choice, Path = new PropertyPath(nameof(OptionChoice.Selected)), Mode = BindingMode.TwoWay });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, choice.Title);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(box, choice.Description);
        return new Border { Style = Resource<Style>("Card"), Padding = new Thickness(18), Child = box };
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
            FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        coreCompactMirror = MirrorSwitch(CompactCheck, UiText.GetOrEnglish("Core.Compact", "Use compact installation (Compresses system files, like Core's smaller footprint)"));
        coreRedundantMirror = MirrorSwitch(RedundantDataCheck, UiText.GetOrEnglish("Core.Redundant", "Remove redundant image data (offline cache, archived logs, crash reports)"));
        host.Children.Add(coreCompactMirror);
        host.Children.Add(coreRedundantMirror);

        var lockedHeading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        lockedHeading.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 16 });
        lockedHeading.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Core.LockedHeading", "Locked Core items"), FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        host.Children.Add(lockedHeading);
        foreach (var item in OptionPresentation.LockedCoreItems)
        {
            var text = new StackPanel { Spacing = 5, Margin = new Thickness(6, 0, 0, 0) };
            var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            title.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 14 });
            title.Children.Add(new TextBlock { Text = LockedTitle(item), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            text.Children.Add(title);
            text.Children.Add(new TextBlock { Text = UiText.GetOrEnglish("Core.LockedKept", "Locked: kept in DoomedOS") + " " + UiText.FromEnglish(item.Why),
                FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
            var box = new CheckBox { IsEnabled = false, IsChecked = false, HorizontalAlignment = HorizontalAlignment.Stretch, Content = text };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, LockedTitle(item) + ". " + UiText.GetOrEnglish("Core.LockedKept", "Locked: kept in DoomedOS"));
            host.Children.Add(new Border { Style = Resource<Style>("Card"), Padding = new Thickness(18), Opacity = 0.6, Child = box });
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
