using System.Xml.Linq;
using Xunit;

namespace Tiny11Builder.Core.Tests;

/// <summary>Release layout: <Product>.exe (native launcher) alone at the top, the app and all runtime files in lib\.</summary>
public sealed class PackagingLayoutTests
{
    private static string Deployed(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Deployment", name));

    [Fact]
    public void App_is_published_as_a_readytorun_folder_named_after_the_product()
    {
        var project = XDocument.Parse(Deployed("Tiny11Builder.App.csproj"));
        string? Property(string name) => project.Descendants(name).Select(e => e.Value).FirstOrDefault();
        Assert.Equal("false", Property("PublishSingleFile"));
        Assert.Equal("true", Property("PublishReadyToRun"));
        Assert.Equal("false", Property("PublishTrimmed"));
        Assert.Equal("$(ProductName).App", Property("AssemblyName"));
        Assert.Null(Property("IncludeAllContentForSelfExtract"));
    }

    [Fact]
    public void Launcher_forwards_to_lib_and_requires_the_same_elevation_as_the_app()
    {
        var source = Deployed("launcher.c");
        Assert.Contains("L\"\\\\lib\\\\\" PRODUCT_NAME L\".App.exe\"", source);
        Assert.Contains("GetExitCodeProcess", source);
        Assert.Contains("STARTF_USESTDHANDLES", source);
        Assert.Contains("ATTACH_PARENT_PROCESS", source);
        Assert.DoesNotContain("%TEMP%", source);
        var manifest = Deployed("launcher.manifest");
        Assert.Contains("requireAdministrator", manifest);
        Assert.Contains("requireAdministrator", Deployed("app.manifest"));
    }

    [Fact]
    public void Package_script_enforces_the_top_level_layout_and_reads_the_name_from_branding()
    {
        var script = Deployed("package.ps1");
        Assert.Contains("Branding.props", script);
        Assert.Contains("@($launcherName, 'extras', 'lib')", script);
        Assert.Contains("-p:PublishSingleFile=false", script);
        Assert.Contains("-p:PublishReadyToRun=true", script);
        Assert.Contains("/MT", script);
        Assert.DoesNotContain("Tiny11Builder.exe", script);
    }
}
