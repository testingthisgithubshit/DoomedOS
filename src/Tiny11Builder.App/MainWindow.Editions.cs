using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>Main-screen edition picker (Barebones / Compact / Superlite, plus the Custom card) and the About dialog.</summary>
public sealed partial class MainWindow
{
    private string? selectedEdition;

    private (Border Card, string Id, string Glyph)[] EditionSlots =>
        [(BarebonesCard, "barebones", "\uE74C"), (CompactCard, "compact", "\uE8A9"), (SuperliteCard, "superlite", "\uE945")];

    private void ApplyBranding()
    {
        Title = Branding.Name;
        AppTitle.Text = Branding.Name;
    }

    private static T Resource<T>(string key) where T : class => (T)Application.Current.Resources[key];

    /// <summary>Builds the edition cards from Editions.All, so the "what this removes" list always matches the real option set.</summary>
    private void BuildEditionCards()
    {
        foreach (var (card, id, glyph) in EditionSlots)
        {
            var edition = Editions.Get(id);
            var recipe = edition.CreateRecipe();
            var name = UiText.GetOrEnglish($"Edition.{id}.Name", edition.Name);
            var panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(new FontIcon { Glyph = glyph, FontSize = 40, HorizontalAlignment = HorizontalAlignment.Left,
                Foreground = Resource<Brush>("AccentTextFillColorPrimaryBrush") });
            panel.Children.Add(new TextBlock { Text = name, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = UiText.GetOrEnglish($"Edition.{id}.Tagline", edition.Tagline), FontSize = 13,
                TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
            panel.Children.Add(new TextBlock { Text = UiText.GetOrEnglish($"Edition.{id}.Estimate", edition.Estimate), FontSize = 12,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Resource<Brush>("AccentTextFillColorPrimaryBrush") });
            panel.Children.Add(new TextBlock { Text = UiText.Format("Edition.Count", recipe.SelectedOptions.Length), FontSize = 12,
                TextWrapping = TextWrapping.Wrap, Foreground = Resource<Brush>("TextFillColorSecondaryBrush") });
            var list = new StackPanel { Spacing = 4 };
            foreach (var (_, group) in edition.Changes())
            {
                var category = UiText.FromEnglish(group[0].Category);
                list.Children.Add(new TextBlock { Text = category, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
                foreach (var option in group)
                {
                    var title = options.FirstOrDefault(choice => choice.Option.Id == option.Id)?.Title ?? option.Title;
                    list.Children.Add(new TextBlock { Text = "• " + title, FontSize = 12, TextWrapping = TextWrapping.Wrap });
                }
            }
            panel.Children.Add(new Expander
            {
                Header = UiText.Format("Edition.Changes", recipe.SelectedOptions.Length),
                Content = new ScrollViewer { Content = list, MaxHeight = 320 },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            });
            var use = new Button
            {
                Content = UiText.Format("Edition.Use", name), Tag = id, HorizontalAlignment = HorizontalAlignment.Stretch,
                Style = Resource<Style>(selectedEdition == id ? "AccentButtonStyle" : "DefaultButtonStyle")
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(use, UiText.Format("Edition.Use", name));
            use.Click += OnEditionUse;
            panel.Children.Add(use);
            card.Child = panel;
        }
    }

    private void OnEditionUse(object sender, RoutedEventArgs args)
    {
        if (busy || modalOpen || sender is not Button { Tag: string id }) return;
        var edition = Editions.Get(id) with
        {
            Toolbox = WelcomeToolbox.IsChecked == true,
            SetupMenu = WelcomeSetupMenu.IsChecked == true
        };
        var recipe = edition.CreateRecipe();
        applyingMode = true;
        ModeChoice.SelectedIndex = (int)BuildMode.Custom;
        CustomCoreCheck.IsOn = false;
        RecipeSelection.ApplyGroups(options, recipe.SelectedOptions);
        applyingMode = false;
        LocalAccountCheck.IsOn = recipe.PreferLocalAccount;
        selectedEdition = id;
        BuildEditionCards();
        ShowNotice(UiText.Format("Edition.Selected", UiText.GetOrEnglish($"Edition.{id}.Name", edition.Name)), "", InfoBarSeverity.Success);
        GoStep(1);
    }

    /// <summary>The Toolbox and setup-menu checkboxes on the main screen drive the same catalog options as the Custom list.</summary>
    private void OnWelcomeExtraClick(object sender, RoutedEventArgs args)
    {
        foreach (var choice in options)
        {
            if (choice.Option.Id == "gs-toolbox") choice.Selected = WelcomeToolbox.IsChecked == true;
            else if (choice.Option.Id == SetupMenu.OptionId) choice.Selected = WelcomeSetupMenu.IsChecked == true;
        }
    }

    private async void OnAbout(object sender, RoutedEventArgs args)
    {
        if (busy || modalOpen || Root.XamlRoot is null) return;
        AboutProduct.Text = Branding.Name;
        AboutVersion.Text = typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "";
        modalOpen = true;
        var previousFocus = CurrentFocus();
        try
        {
            AboutDialog.XamlRoot = Root.XamlRoot;
            AboutDialog.RequestedTheme = DialogTheme();
            await AboutDialog.ShowAsync();
        }
        catch (Exception error)
        {
            ShowNotice(UiText.Get("Text.About"), ErrorText.Reason(error), InfoBarSeverity.Error);
        }
        finally
        {
            modalOpen = false;
            RestoreFocus(previousFocus);
        }
    }
}
