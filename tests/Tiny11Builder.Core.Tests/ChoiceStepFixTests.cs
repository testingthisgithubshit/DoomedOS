using System.Xml.Linq;
using Tiny11Builder.App;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class ChoiceStepFixTests
{
    private static XDocument Window() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.xaml"));

    [Theory]
    [InlineData("barebones")]
    [InlineData("compact")]
    [InlineData("superlite")]
    public void Edition_recipes_need_no_risk_acceptance(string id)
    {
        var selected = Editions.Get(id).CreateRecipe().SelectedOptions;
        Assert.False(ChoiceSteps.RequiresAcceptance(selected));
        Assert.True(ChoiceSteps.CanContinue(selected, accepted: false));
    }

    [Fact]
    public void Ordinary_custom_selections_need_no_acceptance_but_warning_and_direct_payload_options_do()
    {
        string[] ordinary = ["gs-toolbox", "gs-setup-menu", "gs-store", "xbox", "edge-files", "t11-hyperv", "sec-defender-signatures", "hardware-bypass"];
        Assert.True(ChoiceSteps.CanContinue(ordinary, accepted: false));
        foreach (var warning in new[] { "gs-uac-never", "gs-memory-integrity-off", "gs-mrt-off", "gs-biometrics-off", "remove-speech-files" })
        {
            Assert.False(ChoiceSteps.CanContinue([.. ordinary, warning], accepted: false));
            Assert.True(ChoiceSteps.CanContinue([.. ordinary, warning], accepted: true));
        }
        Assert.False(ChoiceSteps.CanContinue([], accepted: false, expertActions: true));
        Assert.Contains("Turn off UAC prompts for administrators", ChoiceSteps.AcceptanceReasons(["gs-uac-never", "xbox"]));
    }

    [Fact]
    public void Per_step_collections_are_disjoint_and_their_union_is_the_unlocked_catalog()
    {
        var lists = Enum.GetValues<WizardStep>().Select(step => ChoiceSteps.OptionsFor(step).Select(o => o.Id).ToArray()).ToArray();
        var union = lists.SelectMany(x => x).ToArray();
        Assert.Equal(union.Length, union.Distinct(StringComparer.Ordinal).Count());
        var expected = CleanupCatalog.Options.Where(o => !OptionPresentation.IsLockedId(o.Id)).Select(o => o.Id).Order(StringComparer.Ordinal);
        Assert.Equal(expected, union.Order(StringComparer.Ordinal));
        Assert.All(lists, list => Assert.NotEmpty(list));
        foreach (var core in new[] { "hardware-bypass", "reserved-storage", "device-encryption" })
        {
            Assert.Contains(core, lists[(int)WizardStep.Tiny11Core]);
            Assert.DoesNotContain(core, lists[(int)WizardStep.Components]);
        }
        Assert.DoesNotContain(lists[(int)WizardStep.Components], id => id.StartsWith("gs-", StringComparison.Ordinal));
    }

    [Fact]
    public void The_app_always_uses_custom_mode_and_hides_the_read_only_preset_list()
    {
        var document = Window();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var mode = Assert.Single(document.Descendants(), e => e.Attribute(x + "Name")?.Value == "ModeChoice");
        Assert.Equal("2", mode.Attribute("SelectedIndex")?.Value);
        var preset = Assert.Single(document.Descendants(), e => e.Attribute(x + "Name")?.Value == "PresetPreview");
        Assert.Equal("Collapsed", preset.Attribute("Visibility")?.Value);
        var code = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.Steps.cs"));
        Assert.Contains("OptionRow(choice, security)", code);
    }

    [Fact]
    public void Every_option_row_has_a_checkbox_bound_two_way_to_selected()
    {
        var document = Window();
        XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        // The hidden legacy list template still binds a checkbox...
        var list = Assert.Single(document.Descendants(ns + "ItemsControl"), e => e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value == "OptionsList");
        Assert.Contains(list.Descendants(ns + "CheckBox"), c => c.Attribute("IsChecked")?.Value.Contains("Binding Selected, Mode=TwoWay") == true);
        // ...and the grouped rows built in code create a CheckBox bound two-way to OptionChoice.Selected.
        var code = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "MainWindow.Steps.cs"));
        var row = code[code.IndexOf("OptionRow(OptionChoice choice", StringComparison.Ordinal)..];
        row = row[..row.IndexOf("return row;", StringComparison.Ordinal)];
        Assert.Contains("var box = new CheckBox", row);
        Assert.Contains("nameof(OptionChoice.Selected)", row);
        Assert.Contains("Mode = BindingMode.TwoWay", row);
        Assert.DoesNotContain("IsEnabled = false", row);
        foreach (var host in new[] { "ComponentsGroups", "GhostGroups", "CoreGroups" })
            Assert.Contains(document.Descendants(), e => e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value == host);
    }

    [Fact]
    public void Footer_acceptance_scale_setting_and_dpi_awareness_exist()
    {
        var document = Window();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var names = document.Descendants().Select(e => e.Attribute(x + "Name")?.Value).ToHashSet();
        Assert.Contains("FooterRiskConsent", names);
        Assert.Contains("ScaleChoice", names);
        var scale = Assert.Single(document.Descendants(), e => e.Attribute(x + "Name")?.Value == "ScaleChoice");
        Assert.Equal(["0", "100", "125", "150", "175", "200"], scale.Elements().Select(e => e.Attribute("Tag")?.Value ?? "").ToArray());
        Assert.Contains("PerMonitorV2", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "app.manifest")));
        Assert.Contains("PerMonitorV2", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "launcher.manifest")));
        var app = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", "App.xaml"));
        Assert.Contains("Segoe UI Variable Text, Segoe UI", app);
        Assert.Contains("OptionRowCard", app);
    }
}
