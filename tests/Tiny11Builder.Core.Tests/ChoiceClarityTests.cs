using System.Text.Json;
using System.Xml.Linq;
using Tiny11Builder.App;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class ChoiceClarityTests
{
    private static readonly CleanupOption[] Visible = CleanupCatalog.Options.Where(o => !OptionPresentation.IsLockedId(o.Id)).ToArray();

    private static XDocument Window() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.xaml"));

    [Fact]
    public void Every_title_starts_with_the_verb_that_matches_its_kind()
    {
        foreach (var option in CleanupCatalog.Options)
        {
            var title = OptionPresentation.ActionTitle(option);
            var expected = option.Kind is OptionKind.App or OptionKind.Feature or OptionKind.Capability or OptionKind.File ? "Remove " :
                option.Id is "gs-toolbox" or "gs-setup-menu" or "sec-defender-signatures" ? "Add " :
                option.Id is "gs-context-menu" or "gs-taskbar" or "cleanup" ? "Use " : "Turn off ";
            Assert.StartsWith(expected, title);
            Assert.Equal(expected.Trim(), OptionPresentation.EnglishVerb(OptionPresentation.ActionOf(option)));
            Assert.DoesNotContain("(warning)", title);
            Assert.DoesNotMatch(@"^(Remove|Add|Turn off|Use) (Remove|Disable|Add|Turn off) ", title);
        }
        Assert.Equal("Add DoomedOS Toolbox (Ghost Toolbox replacement)", OptionPresentation.ActionTitle(CleanupCatalog.Options.Single(o => o.Id == "gs-toolbox")));
        Assert.Equal("Turn off UAC prompts for administrators", OptionPresentation.ActionTitle(CleanupCatalog.Options.Single(o => o.Id == "gs-uac-never")));
        Assert.Equal("Remove Edge browser files (WebView2 kept)", OptionPresentation.ActionTitle(CleanupCatalog.Options.Single(o => o.Id == "edge-files")));
    }

    [Fact]
    public void Every_option_belongs_to_exactly_one_action_group_and_one_step()
    {
        foreach (var option in CleanupCatalog.Options)
        {
            Assert.Single(Enum.GetValues<OptionGroup>(), g => g == OptionPresentation.GroupOf(option));
            Assert.Single(Enum.GetValues<WizardStep>(), s => s == OptionPresentation.StepOf(option));
        }
        var steps = Enum.GetValues<WizardStep>().SelectMany(step => Visible.Where(o => OptionPresentation.StepOf(o) == step)).ToArray();
        Assert.Equal(Visible.Length, steps.Length);
        Assert.Equal(Visible.Length, steps.Distinct().Count());
    }

    [Fact]
    public void Warning_options_sit_only_in_the_security_group_and_ghost_options_only_on_the_ghost_step()
    {
        foreach (var option in CleanupCatalog.Options)
            Assert.Equal(option.WeakensSecurity, OptionPresentation.GroupOf(option) == OptionGroup.SecurityWeakening);
        Assert.All(CleanupCatalog.Options.Where(o => o.Id.StartsWith("gs-", StringComparison.Ordinal)),
            o => Assert.Equal(WizardStep.GhostSpectre, OptionPresentation.StepOf(o)));
        Assert.All(CleanupCatalog.Options.Where(o => o.Id.StartsWith("t11-", StringComparison.Ordinal)),
            o => Assert.Equal(WizardStep.Tiny11Core, OptionPresentation.StepOf(o)));
        Assert.DoesNotContain(Visible.Where(o => OptionPresentation.StepOf(o) == WizardStep.Components),
            o => o.Id.StartsWith("gs-", StringComparison.Ordinal));
    }

    [Fact]
    public void Locked_core_items_cannot_be_selected_from_recipes_or_the_cli()
    {
        Assert.Contains(OptionPresentation.LockedCoreItems, i => i.Id == "core-locked-winsxs");
        Assert.Contains(OptionPresentation.LockedCoreItems, i => i.Id == "core-locked-defender");
        Assert.Contains(OptionPresentation.LockedCoreItems, i => i.Id == "core-locked-webview2");
        Assert.Contains(OptionPresentation.LockedCoreItems, i => i.Id == "core-locked-updates");
        foreach (var item in OptionPresentation.LockedCoreItems)
        {
            Assert.True(OptionPresentation.IsLockedId(item.Id));
            var recipe = new BuildRecipe { Mode = BuildMode.Custom, SelectedOptions = [item.Id], ExpertAcknowledged = true };
            var error = Assert.Throws<InvalidDataException>(() => recipe.ValidateOptions());
            Assert.Contains("locked", error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("core-locked-defender")]
    [InlineData("remove-wow64")]
    public async Task Cli_refuses_locked_core_items(string id)
    {
        var error = new StringWriter();
        var code = await CommandLine.RunAsync(["--validate", "--edition", "compact", "--enable", id, "--accept-risk"], new StringWriter(), error);
        Assert.Equal(CommandLine.Invalid, code);
    }

    [Fact]
    public async Task Cli_list_options_uses_verb_first_titles_grouped_by_step()
    {
        var output = new StringWriter();
        Assert.Equal(CommandLine.Ok, await CommandLine.RunAsync(["--list-options"], output, new StringWriter()));
        var text = output.ToString();
        Assert.Contains("== Ghost Spectre features", text);
        Assert.Contains("== Tiny11 Core features", text);
        Assert.Contains("Add DoomedOS Toolbox", text);
        Assert.Contains("Locked: kept in DoomedOS", text);
    }

    [Theory]
    [InlineData("barebones")]
    [InlineData("compact")]
    [InlineData("superlite")]
    public void Edition_preselection_carries_across_all_three_choice_steps(string id)
    {
        var selected = Editions.Get(id).CreateRecipe().SelectedOptions.ToHashSet(StringComparer.Ordinal);
        var choices = Visible.Select(o => new OptionChoice(o)).ToArray();
        RecipeSelection.ApplyGroups(choices, selected);
        foreach (var step in Enum.GetValues<WizardStep>())
        {
            var inStep = choices.Where(c => OptionPresentation.StepOf(c.Option) == step).ToArray();
            Assert.NotEmpty(inStep);
            Assert.All(inStep, c => Assert.Equal(selected.Contains(c.Option.Id), c.Selected));
        }
        Assert.Contains(choices, c => c.Selected && OptionPresentation.StepOf(c.Option) == WizardStep.GhostSpectre);
        if (id != "compact") Assert.Contains(choices, c => c.Selected && OptionPresentation.StepOf(c.Option) == WizardStep.Tiny11Core);
    }

    [Fact]
    public void Rail_order_legend_and_removed_core_switch()
    {
        var document = Window();
        XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var rail = Assert.Single(document.Descendants(ns + "ListView"), e => e.Attribute(x + "Name")?.Value == "StepRail");
        var labels = rail.Elements(ns + "ListViewItem").Select(item => item.Descendants(ns + "TextBlock").Last().Attribute("Text")!.Value).ToArray();
        Assert.Equal(["Welcome", "Windows image", "Choose changes", "Ghost Spectre features", "Tiny11 Core features", "Remove components", "Build settings", "Review", "Create image"], labels);
        var names = document.Descendants().Select(e => e.Attribute(x + "Name")?.Value).Where(n => n is not null).ToHashSet();
        foreach (var name in new[] { "ComponentsGroups", "GhostPanel", "GhostGroups", "CorePanel", "CoreGroups" }) Assert.Contains(name, names);
        Assert.DoesNotContain("CustomCoreCheck", names);
        Assert.Equal(3, document.ToString().Split("Text=Legend.TickedApplied").Length - 1);
        var xml = document.ToString();
        Assert.DoesNotContain("Apply Core removals", xml);
    }

    [Fact]
    public void New_strings_exist_in_every_language_and_localized_titles_are_verb_first()
    {
        string[] keys = ["Text.ChooseChanges", "Legend.TickedApplied", "Step.GhostSpectre", "Step.Tiny11Core", "Group.RemoveAppsAndFeatures",
            "Group.AddTools", "Group.TurnOffOrTweak", "Group.SecurityWeakening", "Verb.Remove", "Verb.Add", "Verb.TurnOff", "Verb.Use", "Core.LockedKept"];
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Languages"), "*.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var strings = document.RootElement.GetProperty("strings");
            foreach (var key in keys) Assert.True(strings.TryGetProperty(key, out _), $"{Path.GetFileName(file)} lacks {key}");
            var catalog = LanguageCatalog.Parse(File.ReadAllText(file), LanguageCatalogs.English);
            var id = catalog.Info.Id;
            var verbs = new[] { "Verb.Remove", "Verb.Add", "Verb.TurnOff", "Verb.Use" }.Select(k => catalog.GetOrEnglish(k, "")).Where(v => v.Length > 0).ToArray();
            Assert.Equal(4, verbs.Length);
            foreach (var option in Visible)
            {
                var title = OptionPresentation.ActionTitle(option, catalog.GetOrEnglish($"Option.{option.Id}.Title", option.Title), id, k => catalog.GetOrEnglish(k, ""));
                Assert.Contains(verbs, v => title.StartsWith(v, StringComparison.Ordinal));
            }
            Assert.Equal("Missing", catalog.GetOrEnglish("Legend.NoSuchKey", "Missing"));
        }
    }
}
