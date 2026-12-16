using System.Text.Json;
using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class OptionTargetTests
{
    // Concrete target sets of each edition as of fe812f0, before the duplicate targets were merged.
    private static readonly Dictionary<string, int> BeforeCounts = new() { ["barebones"] = 246, ["compact"] = 150, ["superlite"] = 224 };

    [Fact]
    public void No_concrete_target_belongs_to_more_than_one_option()
    {
        var shared = OptionTargets.Shared();
        Assert.True(shared.Count == 0, string.Join("; ", shared.Select(s => s.Target + " <- " + string.Join(",", s.Options))));
    }

    [Fact]
    public void Every_selectable_option_has_at_least_one_concrete_target()
    {
        foreach (var option in CleanupCatalog.Options.Where(o => !LockedComponents.LockedOptionIds.Contains(o.Id)))
            Assert.True(OptionTargets.For(option.Id).Count > 0, option.Id + " has no target");
    }

    [Fact]
    public void Shared_targets_moved_to_the_base_step_owner()
    {
        Assert.DoesNotContain("appx:microsoft.xboxidentityprovider", OptionTargets.For("t11-gaming-identity"));
        Assert.Contains("appx:microsoft.xboxidentityprovider", OptionTargets.For("xbox"));
        Assert.DoesNotContain(OptionTargets.For("gs-taskbar"), t => t.EndsWith("/taskbarmn", StringComparison.Ordinal) || t.EndsWith("/taskbarda", StringComparison.Ordinal));
        Assert.Contains(OptionTargets.For("oobe"), t => t.EndsWith("/taskbarmn", StringComparison.Ordinal));
        Assert.DoesNotContain(OptionTargets.For("gs-start-web"), t => t.EndsWith("/systempanesuggestionsenabled", StringComparison.Ordinal));
        Assert.DoesNotContain("capability:media.windowsmediaplayer", OptionTargets.For("legacy-capabilities"));
        Assert.Contains("feature:windowsmediaplayer", OptionTargets.For("t11-media-features"));
    }

    [Theory]
    [InlineData("barebones")]
    [InlineData("compact")]
    [InlineData("superlite")]
    public void Editions_keep_the_same_effective_targets(string id)
    {
        var targets = OptionTargets.TargetSet(Editions.Get(id).CreateRecipe().SelectedOptions);
        // Removing the protected TaskbarDa write (it failed with access denied) is the only intended loss,
        // and only for editions that hid Widgets through gs-taskbar; Widgets stay hidden by the widgets policy.
        Assert.Equal(BeforeCounts[id], targets.Count);
        Assert.DoesNotContain(targets, t => t.EndsWith("/taskbarda", StringComparison.Ordinal));
        Assert.Contains(targets, t => t.EndsWith("/allownewsandinterests", StringComparison.Ordinal));
        Assert.Contains(targets, t => t.EndsWith("/taskbarmn", StringComparison.Ordinal));
    }
}
