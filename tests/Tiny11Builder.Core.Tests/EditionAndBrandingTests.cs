using System.Text.Json;
using System.Xml.Linq;
using Tiny11Builder.App;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class EditionAndBrandingTests
{
    private static readonly string[] SecurityWeakening = ["gs-uac-never", "gs-memory-integrity-off", "gs-mrt-off", "gs-biometrics-off"];

    public static TheoryData<string> EditionIds() => new() { "barebones", "compact", "superlite" };

    [Fact]
    public void The_main_screen_offers_exactly_barebones_compact_and_superlite()
    {
        Assert.Equal(["barebones", "compact", "superlite"], Editions.All.Select(e => e.Id).ToArray());
        Assert.Throws<ArgumentException>(() => Editions.Get("core"));
    }

    [Theory]
    [MemberData(nameof(EditionIds))]
    public void Every_edition_passes_the_locked_guard_without_risk_acknowledgement(string id)
    {
        var recipe = Editions.Get(id).CreateRecipe();
        Assert.False(recipe.ExpertAcknowledged);
        Assert.Equal(BuildMode.Custom, recipe.Mode);
        Assert.Equal(BuildFlavor.Regular, recipe.Flavor);
        recipe.ValidateOptions();
        LockedComponents.Enforce(recipe);
        Assert.All(recipe.SelectedOptions, option => Assert.Contains(CleanupCatalog.Options, o => o.Id == option));
        Assert.DoesNotContain(recipe.SelectedOptions, SecurityWeakening.Contains);
        Assert.Equal(recipe.SelectedOptions.Length, recipe.SelectedOptions.Distinct().Count());
    }

    [Fact]
    public void Edition_option_mapping_is_nested_and_compact_keeps_the_daily_apps()
    {
        var compact = Editions.Get("compact").CreateRecipe().SelectedOptions;
        var superlite = Editions.Get("superlite").CreateRecipe().SelectedOptions;
        var barebones = Editions.Get("barebones").CreateRecipe().SelectedOptions;
        Assert.Subset(barebones.ToHashSet(), superlite.ToHashSet());
        Assert.Subset(superlite.ToHashSet(), compact.ToHashSet());
        Assert.True(barebones.Length > superlite.Length && superlite.Length > compact.Length);
        foreach (var kept in new[] { "gs-store", "gs-inbox-tools", "terminal", "utilities", "media", "edge-files", "xbox" })
            Assert.DoesNotContain(kept, compact);
        foreach (var removed in new[] { "gs-store", "gs-inbox-tools", "terminal", "edge-files" })
            Assert.Contains(removed, superlite);
        foreach (var deep in new[] { "t11-hyperv", "t11-sandbox", "language-extras", "reserved-storage" })
        {
            Assert.Contains(deep, barebones);
            Assert.DoesNotContain(deep, superlite);
        }
    }

    [Theory]
    [MemberData(nameof(EditionIds))]
    public void Toolbox_and_setup_menu_follow_the_main_screen_checkboxes(string id)
    {
        var edition = Editions.Get(id);
        Assert.Contains("gs-toolbox", edition.CreateRecipe().SelectedOptions);
        Assert.DoesNotContain(SetupMenu.OptionId, edition.CreateRecipe().SelectedOptions);
        var flipped = (edition with { Toolbox = false, SetupMenu = true }).CreateRecipe();
        Assert.DoesNotContain("gs-toolbox", flipped.SelectedOptions);
        Assert.Contains(SetupMenu.OptionId, flipped.SelectedOptions);
        flipped.ValidateOptions();
        Assert.NotEmpty(edition.Changes());
    }

    [Theory]
    [MemberData(nameof(EditionIds))]
    public async Task Cli_validates_each_edition(string id)
    {
        var output = new StringWriter();
        var code = await CommandLine.RunAsync(["--validate", "--edition", id], output, new StringWriter());
        Assert.Equal(CommandLine.Ok, code);
        Assert.Contains("Defender, WebView2 and servicing are kept", output.ToString());
    }

    [Fact]
    public async Task Cli_rejects_unknown_editions_and_mixed_sources_and_lists_editions()
    {
        Assert.NotEqual(CommandLine.Ok, await CommandLine.RunAsync(["--validate", "--edition", "core"], new StringWriter(), new StringWriter()));
        Assert.NotEqual(CommandLine.Ok, await CommandLine.RunAsync(["--validate", "--edition", "compact", "--profile", "tiny11-safe"], new StringWriter(), new StringWriter()));
        var list = new StringWriter();
        Assert.Equal(CommandLine.Ok, await CommandLine.RunAsync(["--list-editions"], list, new StringWriter()));
        Assert.Contains("superlite", list.ToString());
        Assert.Contains(Branding.ExeName + " --build --edition", CommandLine.HelpText);
        Assert.DoesNotContain("Tiny11Builder.exe", CommandLine.HelpText);
    }

    [Fact]
    public void The_product_name_comes_from_one_place()
    {
        Assert.Equal("DoomedOS", Branding.Name);
        Assert.Equal("DoomedOS.exe", Branding.ExeName);
        Assert.Equal("DoomedOS Toolbox", Branding.ToolboxName);
        Assert.Equal("DoomedOS Setup Menu", Branding.SetupMenuName);
        Assert.Equal("DoomedOS Toolbox / x", Branding.Expand("@@TOOLBOX@@ / x"));
        Assert.Equal("Run DoomedOS.exe", Branding.Expand("Run {Product}.exe"));
        var script = PostInstallCatalog.Script(Editions.Get("compact").CreateRecipe());
        Assert.DoesNotContain("@@", script);
        Assert.DoesNotContain("Tiny11", script);
        Assert.DoesNotContain("@@", PostInstallCatalog.ToolboxScript());
        Assert.DoesNotContain("@@", PostInstallCatalog.ToolboxLauncher());
        Assert.DoesNotContain("@@", SetupMenu.Script());
        Assert.Contains(@"Setup\Scripts\DoomedOS\PostInstall.ps1", PostInstallCatalog.SetupCompleteLines);
    }

    private static XDocument Window() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.xaml"));

    [Fact]
    public void Main_screen_shows_edition_cards_and_the_extras_but_no_upstream_modes()
    {
        var document = Window();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var names = document.Descendants().Select(e => e.Attribute(x + "Name")?.Value).Where(n => n is not null).ToHashSet();
        foreach (var name in new[] { "BarebonesCard", "CompactCard", "SuperliteCard", "CustomModeCard", "WelcomeToolbox", "WelcomeSetupMenu", "AboutButton", "AboutDialog" })
            Assert.Contains(name, names);
        foreach (var name in new[] { "RegularModeCard", "CoreModeCard", "SupportDialog", "SupportButton" })
            Assert.DoesNotContain(name, names);
        var modeCards = Assert.Single(document.Descendants(), e => e.Attribute(x + "Name")?.Value == "ModeCards");
        Assert.DoesNotContain(modeCards.Descendants(), e => e.Attribute("Tag")?.Value is "Tiny11" or "Tiny11Core");
        foreach (var gone in new[] { "Tiny11Selection", "CoreSelection", "CustomCoreCheck" })
            Assert.DoesNotContain(gone, names);
        Assert.Equal("Collapsed", Assert.Single(document.Descendants(), e => e.Attribute(x + "Name")?.Value == "CustomSelection").Attribute("Visibility")?.Value);
    }

    [Fact]
    public void No_donation_or_upstream_branding_remains_in_the_window_but_attribution_is_in_About()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.xaml"));
        foreach (var banned in new[] { "ko-fi", "patreon", "paypal", "sponsors", "Tiny11 Builder", "Support development", "donation" })
            Assert.DoesNotContain(banned, text, StringComparison.OrdinalIgnoreCase);
        var document = Window();
        XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var about = Assert.Single(document.Descendants(ns + "ContentDialog"), e => e.Attribute(x + "Name")?.Value == "AboutDialog");
        Assert.Contains(about.Descendants(ns + "HyperlinkButton"), e => e.Attribute("NavigateUri")?.Value == "https://github.com/ntdevlabs/tiny11builder");
        Assert.Contains("tiny11builder by ntdevlabs", about.ToString());
    }

    private static readonly string[] NewKeys =
    [
        "Text.ChooseAnEdition", "Text.IncludeThePostInstallToolbox", "Text.AddTheOpenSetupMenuToTheInstaller", "Text.ToolboxCheckHint",
        "Text.SetupMenuCheckHint", "Text.About", "Text.AboutAttribution", "Text.TestEveryImageInAVMBeforeInstalling",
        "Edition.Use", "Edition.Changes", "Edition.Count", "Edition.Selected"
    ];

    [Fact]
    public void Edition_and_about_strings_exist_in_every_language_file_with_english_fallback()
    {
        var keys = NewKeys.Concat(Editions.All.SelectMany(e => new[] { $"Edition.{e.Id}.Name", $"Edition.{e.Id}.Tagline", $"Edition.{e.Id}.Estimate" })).ToArray();
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Languages"), "*.json");
        Assert.True(files.Length >= 2);
        foreach (var file in files)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var strings = document.RootElement.GetProperty("strings");
            foreach (var key in keys)
                Assert.True(strings.TryGetProperty(key, out var value) && value.GetString()!.Length > 0, $"{Path.GetFileName(file)} lacks {key}");
            var catalog = LanguageCatalog.Parse(File.ReadAllText(file), LanguageCatalogs.English);
            foreach (var key in keys) Assert.False(string.IsNullOrWhiteSpace(catalog.Get(key)));
            Assert.Equal("Missing", catalog.GetOrEnglish("Edition.NoSuchKey", "Missing"));
        }
        Assert.Contains("DoomedOS", LanguageCatalogs.English.Get("Option.gs-toolbox.Title"));
        Assert.DoesNotContain("{Product}", LanguageCatalogs.English.Get("Option.gs-toolbox.Title"));
    }
}
