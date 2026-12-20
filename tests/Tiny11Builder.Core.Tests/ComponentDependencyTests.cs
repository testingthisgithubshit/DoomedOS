using Tiny11Builder.Core;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class ComponentDependencyTests
{
    [Fact]
    public void Dependencies_are_valid_and_acyclic()
    {
        Assert.Empty(ComponentCatalog.DependencyProblems());
        Assert.All(ComponentCatalog.All.SelectMany(i => i.DependsOn), dep => Assert.NotNull(ComponentCatalog.Find(dep)));
    }

    [Fact]
    public void Locked_items_are_essential_and_never_pulled_in_by_removable_ones()
    {
        Assert.All(ComponentCatalog.All.Where(i => i.Locked), i => Assert.Equal(ComponentNecessity.Essential, i.Necessity));
        Assert.All(ComponentCatalog.All.Where(i => !i.Locked), i => Assert.NotEqual(ComponentNecessity.Essential, i.Necessity));
        foreach (var item in ComponentCatalog.All.Where(i => !i.Locked))
            Assert.All(ComponentCatalog.Dependents(item.Id), d => Assert.False(d.Locked));
        foreach (var locked in ComponentCatalog.All.Where(i => i.Locked))
            Assert.DoesNotContain(ComponentCatalog.WithDependents(ComponentCatalog.All.Where(i => !i.Locked).Select(i => i.Id)), id => id == locked.Id);
    }

    [Fact]
    public void Necessary_items_explain_what_needs_them()
    {
        Assert.All(ComponentCatalog.All.Where(i => i.Necessity == ComponentNecessity.Necessary), i => Assert.False(string.IsNullOrWhiteSpace(i.NecessityNote)));
        Assert.Contains(ComponentCatalog.All, i => i.Necessity == ComponentNecessity.Optional);
        Assert.Contains(ComponentCatalog.All, i => i.Necessity == ComponentNecessity.Necessary);
    }

    [Fact]
    public void Removing_a_base_component_also_removes_what_requires_it()
    {
        Assert.Contains("svc-wsearch", ComponentCatalog.WithDependents(["feat-search-indexer"]));
        Assert.Contains("task-xbox-save", ComponentCatalog.WithDependents(["svc-xbox"]));
        Assert.Contains("feat-wsl", ComponentCatalog.WithDependents(["feat-vmp"]));
        Assert.Contains("svc-nettcp", ComponentCatalog.WithDependents(["feat-wcf-port-sharing"]));
        Assert.DoesNotContain("feat-search-indexer", ComponentCatalog.WithDependents(["svc-wsearch"]));
        Assert.Equal(["feat-vmp", "feat-wsl"], ComponentCatalog.StackOrder("Linux and virtualization").Take(2).Select(i => i.Id));
    }
}
