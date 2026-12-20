using System.Runtime.Versioning;
using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

[SupportedOSPlatform("windows")]
public sealed class CommandLineTests
{
    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var code = CommandLine.RunAsync(args, output, error).GetAwaiter().GetResult();
        return (code, output.ToString(), error.ToString());
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("/?")]
    [InlineData("--list-locked")]
    [InlineData("--list-profiles")]
    [InlineData("--list-features")]
    public void Informational_commands_succeed(string command) => Assert.Equal(CommandLine.Ok, Run(command).Code);

    [Fact]
    public void Gui_starts_without_arguments_and_cli_with_dash_arguments()
    {
        Assert.False(CommandLine.IsCommandLine([]));
        Assert.True(CommandLine.IsCommandLine(["--validate"]));
        Assert.True(CommandLine.IsCommandLine(["/?"]));
    }

    [Fact]
    public void Json_feature_list_is_parseable_and_marks_origins()
    {
        var result = Run("--list-features", "--json");
        using var document = System.Text.Json.JsonDocument.Parse(result.Output);
        var origins = document.RootElement.EnumerateArray().Select(e => e.GetProperty("Origin").GetString()).ToHashSet();
        Assert.Contains("Ghost Spectre", origins);
        Assert.Contains("Tiny11", origins);
    }

    [Fact]
    public void Profiles_validate_and_overrides_switch_to_custom()
    {
        Assert.Equal(CommandLine.Ok, Run("--validate", "--profile", "barebones-defender").Code);
        var recipe = CommandLine.ResolveRecipe(null, "tiny11-safe", new Dictionary<string, string> { ["index"] = "6" },
            ["gs-toolbox"], ["edge-files"], false);
        Assert.Equal(BuildMode.Custom, recipe.Mode);
        Assert.Equal(6, recipe.ImageIndex);
        Assert.Contains("gs-toolbox", recipe.SelectedOptions);
        Assert.DoesNotContain("edge-files", recipe.SelectedOptions);
    }

    [Fact]
    public void Risky_options_need_accept_risk_and_locked_ones_are_refused_even_with_it()
    {
        Assert.Equal(CommandLine.Invalid, Run("--validate", "--profile", "tiny11-safe", "--enable", "gs-uac-never").Code);
        var accepted = Run("--validate", "--profile", "tiny11-safe", "--enable", "gs-uac-never", "--accept-risk");
        Assert.Equal(CommandLine.Ok, accepted.Code);
        Assert.Contains("! gs-uac-never", accepted.Output);
        var locked = Run("--validate", "--profile", "tiny11-safe", "--enable", "remove-wow64", "--accept-risk");
        Assert.Equal(CommandLine.Invalid, locked.Code);
        Assert.Contains("locked component", locked.Error);
    }

    [Fact]
    public void Recipe_files_are_validated_including_the_shipped_ones()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "Recipes"), "*.json", SearchOption.AllDirectories))
            Assert.True(Run("--validate", file).Code == CommandLine.Ok, file);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{\"SchemaVersion\":1,\"Mode\":\"Custom\",\"Flavor\":\"Core\",\"CoreAcknowledged\":true}");
            Assert.Equal(CommandLine.Invalid, Run("--validate", path).Code);
            File.WriteAllText(path, "{ not json");
            Assert.Equal(CommandLine.Invalid, Run("--validate", path).Code);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Export_round_trips_and_bad_usage_is_reported()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            Assert.Equal(CommandLine.Ok, Run("--export-profile", "ghost-style-safe", path).Code);
            Assert.Equal(BuildProfiles.Get("ghost-style-safe").Create().SelectedOptions, BuildRecipe.Read(path).SelectedOptions);
        }
        finally { File.Delete(path); }
        Assert.Equal(CommandLine.Usage, Run("--nope").Code);
        Assert.Equal(CommandLine.Usage, Run("--validate").Code);
        Assert.Equal(CommandLine.Usage, Run("--validate", "--profile", "does-not-exist").Code);
        Assert.Equal(CommandLine.Usage, Run("--build", "--profile", "tiny11-safe").Code);
    }
}
