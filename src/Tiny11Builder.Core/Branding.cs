using System.Reflection;

namespace Tiny11Builder.Core;

/// <summary>
/// Every product-name-derived string. The name itself comes from ProductName in Branding.props (compiled in as
/// assembly metadata), so a rename is a one-line change there.
/// </summary>
public static class Branding
{
    public static string Name { get; } =
        typeof(Branding).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ProductName")?.Value
        ?? throw new InvalidOperationException("ProductName assembly metadata is missing (see Branding.props).");

    public static string ExeName => Name + ".exe";
    public static string ToolboxName => Name + " Toolbox";
    public static string SetupMenuName => Name + " Setup Menu";
    public static string SetupMenuFile => Name + "SetupMenu.cmd";
    public static string SetupMenuExe => Name + ".SetupMenu.exe";
    public static string IsoPrefix => Name.ToLowerInvariant();

    /// <summary>%LOCALAPPDATA%\&lt;Name&gt;: tools, preferences, workspaces.</summary>
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);

    /// <summary>Replaces the tokens used in embedded scripts and language files.</summary>
    public static string Expand(string text) => text
        .Replace("@@TOOLBOX@@", ToolboxName, StringComparison.Ordinal)
        .Replace("@@SETUPMENUFILE@@", SetupMenuFile, StringComparison.Ordinal)
        .Replace("@@SETUPMENU@@", SetupMenuName, StringComparison.Ordinal)
        .Replace("@@PRODUCT@@", Name, StringComparison.Ordinal)
        .Replace("{Product}", Name, StringComparison.Ordinal);
}
