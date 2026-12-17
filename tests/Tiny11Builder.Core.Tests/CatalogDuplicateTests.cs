using System.Text.RegularExpressions;
using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

/// <summary>
/// Every underlying change (app package, capability, feature, service, task, file, registry path+value) must be
/// owned by exactly one choice across all three option lists (Tiny11, Ghost Spectre, Tiny11 Core) and the
/// Remove components step, so nothing is listed twice under different names.
/// </summary>
public sealed class CatalogDuplicateTests
{
    private static readonly Regex ServiceStart = new(@"^registry:system/\{controlset\}\\services\\([^/\\]+)/start$", RegexOptions.IgnoreCase);

    /// <summary>A service disabled through its Start registry value and through a first-boot script is the same change.</summary>
    private static string Normalize(string target)
    {
        var lower = target.ToLowerInvariant();
        var service = ServiceStart.Match(lower);
        return service.Success ? "service:" + service.Groups[1].Value : lower;
    }

    private static IEnumerable<(string Target, string Owner)> AllTargets() =>
        CleanupCatalog.Options.SelectMany(o => OptionTargets.For(o.Id).Select(t => (Normalize(t), "option:" + o.Id)))
            .Concat(ComponentCatalog.All.SelectMany(c => ComponentCatalog.TargetsOf(c).Select(t => (Normalize(t), "component:" + c.Id))));

    [Fact]
    public void No_target_is_owned_by_two_choices()
    {
        var shared = AllTargets().GroupBy(x => x.Target, StringComparer.Ordinal)
            .Where(g => g.Select(x => x.Owner).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(g => g.Key + " <- " + string.Join(", ", g.Select(x => x.Owner).Distinct(StringComparer.Ordinal)))
            .ToArray();
        Assert.True(shared.Length == 0, "Duplicate targets:\n" + string.Join("\n", shared));
    }

    [Fact]
    public void Capability_and_app_prefixes_never_overlap()
    {
        var caps = CleanupCatalog.Options.SelectMany(o => OptionOutcomes.CapabilityTargets(o).Select(t => (t, "option:" + o.Id)))
            .Concat(ComponentCatalog.All.Where(c => c.Kind == ComponentKind.Capability).SelectMany(c => c.Targets.Select(t => (t, "component:" + c.Id))))
            .ToArray();
        foreach (var (a, ownerA) in caps)
            foreach (var (b, ownerB) in caps)
                if (ownerA != ownerB)
                    Assert.False(a.StartsWith(b + ".", StringComparison.OrdinalIgnoreCase) || a.Equals(b, StringComparison.OrdinalIgnoreCase),
                        $"{ownerA} capability {a} overlaps {ownerB} capability {b}");
        var apps = CleanupCatalog.Options.Where(o => o.Kind == OptionKind.App).SelectMany(o => o.Targets.Select(t => (t, "option:" + o.Id)))
            .Concat(ComponentCatalog.All.Where(c => c.Kind == ComponentKind.App).SelectMany(c => c.Targets.Select(t => (t, "component:" + c.Id))))
            .GroupBy(x => x.t, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        Assert.Empty(apps);
    }

    [Fact]
    public void Titles_and_ids_are_unique_across_all_lists()
    {
        var ids = CleanupCatalog.Options.Select(o => o.Id).Concat(ComponentCatalog.All.Select(c => c.Id)).ToArray();
        Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
        var titles = CleanupCatalog.Options.Select(o => OptionPresentation.ActionTitle(o)).Concat(ComponentCatalog.All.Select(c => c.Title)).ToArray();
        var repeated = titles.GroupBy(t => t, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        Assert.Empty(repeated);
    }

    [Fact]
    public void Merged_ids_are_aliases_and_resolve_to_current_options()
    {
        foreach (var (old, owners) in OptionAliases.Map)
        {
            Assert.DoesNotContain(CleanupCatalog.Options, o => o.Id == old);
            Assert.All(owners, id => Assert.Contains(CleanupCatalog.Options, o => o.Id == id));
        }
        var recipe = new BuildRecipe { SelectedOptions = ["gs-start-web", "t11-telemetry-tasks", "copilot", "search"] };
        Assert.Equal(["search", "t11-telemetry", "copilot-app", "recall-feature"], recipe.SelectedOptions);
    }

    [Fact]
    public void Every_option_and_component_has_a_size_label()
    {
        foreach (var option in CleanupCatalog.Options)
            Assert.Matches(@"~|registry only|first-boot", ComponentCatalog.OptionSizeLabel(option));
        foreach (var item in ComponentCatalog.All)
            Assert.StartsWith(item.Kind is ComponentKind.Service or ComponentKind.Task ? "disables only" : "~", item.SizeLabel);
        Assert.Equal("registry only, ~0 MB", ComponentCatalog.OptionSizeLabel(CleanupCatalog.Options.Single(o => o.Id == "ads")));
    }

    [Fact]
    public void Removable_components_never_touch_locked_items()
    {
        string[] lockedServices = ["WinDefend", "WdFilter", "WdBoot", "WdNisDrv", "WdNisSvc", "Sense", "SecurityHealthService", "wscsvc",
            "SgrmBroker", "TrustedInstaller", "wuauserv", "UsoSvc", "WaaSMedicSvc", "BITS", "CryptSvc", "edgeupdate", "edgeupdatem"];
        foreach (var item in ComponentCatalog.All.Where(c => !c.Locked))
            foreach (var target in item.Targets)
            {
                Assert.False(LockedComponents.IsLockedApp(target), item.Id + " targets a locked app");
                Assert.False(LockedComponents.IsLockedPackageOrFeature(target), item.Id + " targets a locked package or feature");
                Assert.DoesNotContain(target, lockedServices, StringComparer.OrdinalIgnoreCase);
                Assert.DoesNotMatch("Windows Defender|UpdateOrchestrator|WindowsUpdate|WaaSMedic", target);
            }
        Assert.All(ComponentCatalog.All.Where(c => c.Kind == ComponentKind.Payload), c => Assert.True(c.Locked));
        Assert.Throws<InvalidDataException>(() => new BuildRecipe { Components = ["payload-winre"] }.ValidateOptions());
        Assert.Throws<InvalidDataException>(() => new BuildRecipe { Components = ["no-such-component"] }.ValidateOptions());
    }

    [Fact]
    public void Component_services_and_tasks_go_into_the_first_boot_script()
    {
        var recipe = new BuildRecipe { Components = ["svc-sysmain", "task-maps", "app-raw"] };
        Assert.True(PostInstallCatalog.Selected(recipe));
        var script = PostInstallCatalog.Script(recipe);
        Assert.Contains("Disable-ServiceSafely 'SysMain'", script);
        Assert.Contains(@"Disable-TaskSafely '\Microsoft\Windows\Maps\MapsUpdateTask'", script);
        Assert.DoesNotContain("RawImageExtension", script);
    }

    [Fact]
    public void Docs_catalog_is_in_sync()
    {
        static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Docs", name)).Replace("\r\n", "\n");
        Assert.Equal(ComponentCatalog.Markdown(), Read("components.md"));
        Assert.Equal(ComponentCatalog.Csv(), Read("components.csv"));
    }
}
