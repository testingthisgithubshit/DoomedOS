using System.Text.Json;

namespace Tiny11Builder.Core;

/// <summary>
/// Headless mode of the app exe (Branding.ExeName). Any first argument starting with '-' or '/' selects it; otherwise the GUI starts.
/// </summary>
public static class CommandLine
{
    public const int Ok = 0, Usage = 1, Invalid = 2, Failed = 3;

    public static bool IsCommandLine(IReadOnlyList<string> args) =>
        args.Count > 0 && (args[0].StartsWith('-') || args[0].StartsWith('/'));

    public static string HelpText => HelpTemplate.Replace("{exe}", Branding.ExeName, StringComparison.Ordinal);

    private const string HelpTemplate = """
        {exe}                        start the GUI
        {exe} --help                 this help
        {exe} --list-features [--json]   also --list-options: verb-first titles grouped by step and action
        {exe} --list-locked          components that can never be removed
        {exe} --list-editions           barebones, compact, superlite (the main-screen editions)
        {exe} --list-profiles
        {exe} --export-profile <name> <recipe.json>
        {exe} --validate <recipe.json> | --validate --edition <id> | --validate --profile <name>
        {exe} --build <recipe.json> [options]
        {exe} --build --edition <barebones|compact|superlite> --source <windows.iso> --output <out.iso> [options]
        {exe} --build --profile <name> --source <windows.iso> --output <out.iso> [options]

        Build options (override the recipe):
          --source <iso|folder>   Windows 11 ISO or extracted media
          --index <n>             image index (edition), default from the recipe
          --output <iso>          output ISO path
          --workspace <folder>    working folder on an NTFS drive with ~25 GB free
          --enable <id[,id]>      add cleanup options
          --disable <id[,id]>     remove cleanup options
          --accept-risk           acknowledge advanced / security-weakening options you enabled

        Exit codes: 0 ok, 1 usage error, 2 recipe refused (invalid or touches a locked component), 3 build failed.
        """;

    private sealed record Arguments(string Command, string? Recipe, string? Profile, Dictionary<string, string> Values,
        List<string> Enable, List<string> Disable, bool Json, bool AcceptRisk, string? ExportPath, string? Edition);

    private static Arguments Parse(IReadOnlyList<string> args)
    {
        var command = args[0].TrimStart('-', '/').ToLowerInvariant();
        string? recipe = null, profile = null, export = null, edition = null;
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<string> enable = [], disable = [];
        bool json = false, risk = false;
        string Next(ref int i, string name) =>
            ++i < args.Count ? args[i] : throw new ArgumentException($"{name} needs a value.");
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg.ToLowerInvariant())
            {
                case "--profile": profile = Next(ref i, arg); break;
                case "--edition": edition = Next(ref i, arg); break;
                case "--json": json = true; break;
                case "--accept-risk": risk = true; break;
                case "--enable": enable.AddRange(Next(ref i, arg).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); break;
                case "--disable": disable.AddRange(Next(ref i, arg).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); break;
                case "--source": case "--index": case "--output": case "--workspace": case "--dism":
                    values[arg[2..]] = Next(ref i, arg); break;
                default:
                    if (arg.StartsWith('-')) throw new ArgumentException($"Unknown option {arg}.");
                    if (command == "export-profile" && profile is null) profile = arg;
                    else if (command == "export-profile") export = arg;
                    else if (recipe is null) recipe = arg;
                    else throw new ArgumentException($"Unexpected argument {arg}.");
                    break;
            }
        }
        return new(command, recipe, profile, values, enable, disable, json, risk, export, edition);
    }

    /// <summary>Builds the effective recipe from a file and/or profile plus overrides, then validates it (locks included).</summary>
    public static BuildRecipe ResolveRecipe(string? recipePath, string? profile, IReadOnlyDictionary<string, string> values,
        IReadOnlyList<string> enable, IReadOnlyList<string> disable, bool acceptRisk, string? edition = null)
    {
        var sources = (recipePath is null ? 0 : 1) + (profile is null ? 0 : 1) + (edition is null ? 0 : 1);
        if (sources == 0) throw new ArgumentException("Give a recipe file, --edition <id> or --profile <name>.");
        if (sources > 1) throw new ArgumentException("Use only one of a recipe file, --edition or --profile.");
        var recipe = edition is not null ? Editions.Get(edition).CreateRecipe() :
            profile is not null ? BuildProfiles.Get(profile).Create() :
            JsonSerializer.Deserialize<BuildRecipe>(File.ReadAllText(recipePath!), JsonDefaults.Options)
            ?? throw new InvalidDataException("The recipe is empty.");
        var options = recipe.SelectedOptions.Except(disable, StringComparer.Ordinal).Concat(enable)
            .Distinct(StringComparer.Ordinal).ToArray();
        recipe = recipe with
        {
            SelectedOptions = options,
            Mode = enable.Count > 0 || disable.Count > 0 ? BuildMode.Custom : recipe.Mode,
            ExpertAcknowledged = recipe.ExpertAcknowledged || acceptRisk,
            SourcePath = values.TryGetValue("source", out var source) ? source : recipe.SourcePath,
            OutputPath = values.TryGetValue("output", out var output) ? output : recipe.OutputPath,
            WorkspacePath = values.TryGetValue("workspace", out var workspace) ? workspace : recipe.WorkspacePath,
            DismPath = values.TryGetValue("dism", out var dism) ? dism : recipe.DismPath,
            ImageIndex = values.TryGetValue("index", out var index)
                ? int.TryParse(index, out var parsed) ? parsed : throw new ArgumentException("--index must be a number.")
                : recipe.ImageIndex
        };
        recipe.ValidateOptions();
        return recipe;
    }

    public static async Task<int> RunAsync(IReadOnlyList<string> args, TextWriter output, TextWriter error,
        Func<BuildRecipe, IProgress<BuildProgress>, CancellationToken, Task<BuildResult>>? build = null,
        CancellationToken token = default)
    {
        Arguments parsed;
        try { parsed = Parse(args); }
        catch (ArgumentException e) { error.WriteLine(e.Message); error.WriteLine(HelpText); return Usage; }
        try
        {
            switch (parsed.Command)
            {
                case "help": case "h": case "?":
                    output.WriteLine(HelpText);
                    return Ok;
                case "list-options":
                case "list-features":
                    ListFeatures(output, parsed.Json);
                    return Ok;
                case "list-locked":
                    foreach (var item in LockedComponents.Summary)
                        output.WriteLine($"[{item.Group}] {item.Name}\n    {item.Why}");
                    return Ok;
                case "list-editions":
                    foreach (var edition in Editions.All)
                        output.WriteLine($"{edition.Id}  ({edition.Name}, {edition.CreateRecipe().SelectedOptions.Length} options)\n    {edition.Tagline}");
                    return Ok;
                case "list-profiles":
                    foreach (var profile in BuildProfiles.All)
                        output.WriteLine($"{profile.Name}\n    {profile.Description}");
                    return Ok;
                case "export-profile":
                {
                    if (parsed.Profile is null || parsed.ExportPath is null) throw new ArgumentException("Usage: --export-profile <name> <recipe.json>");
                    var recipe = BuildProfiles.Get(parsed.Profile).Create();
                    recipe.Write(parsed.ExportPath);
                    output.WriteLine($"Wrote {parsed.ExportPath} ({recipe.SelectedOptions.Length} options).");
                    return Ok;
                }
                case "validate":
                {
                    var recipe = ResolveRecipe(parsed.Recipe, parsed.Profile, parsed.Values, parsed.Enable, parsed.Disable, parsed.AcceptRisk, parsed.Edition);
                    output.WriteLine($"OK: {recipe.SelectedOptions.Length} options, mode {CleanupCatalog.ModeForRecipe(recipe)}. " +
                                     "Defender, WebView2 and servicing are kept.");
                    foreach (var id in recipe.SelectedOptions.Order(StringComparer.Ordinal))
                    {
                        var option = CleanupCatalog.Options.First(o => o.Id == id);
                        output.WriteLine($"  {(option.WeakensSecurity ? "!" : "+")} {id}  {option.Title}");
                    }
                    return Ok;
                }
                case "build":
                {
                    var recipe = ResolveRecipe(parsed.Recipe, parsed.Profile, parsed.Values, parsed.Enable, parsed.Disable, parsed.AcceptRisk, parsed.Edition);
                    if (string.IsNullOrWhiteSpace(recipe.SourcePath) || string.IsNullOrWhiteSpace(recipe.OutputPath))
                        throw new ArgumentException("--build needs --source and --output (or a recipe that sets them).");
                    if (build is null) throw new InvalidOperationException("Building is only available in " + Branding.ExeName + " on Windows.");
                    var progress = new Progress<BuildProgress>(p =>
                        output.WriteLine(p.Percent is { } percent ? $"[{p.Stage}] {percent:0}% {p.Message}" : $"[{p.Stage}] {p.Message}"));
                    var result = await build(recipe, progress, token).ConfigureAwait(false);
                    output.WriteLine($"ISO: {result.IsoPath}\nSHA-256: {result.Sha256}\nReport: {result.ReportPath}");
                    foreach (var warning in result.Warnings) output.WriteLine("Warning: " + warning);
                    return Ok;
                }
                default:
                    error.WriteLine($"Unknown command --{parsed.Command}.");
                    error.WriteLine(HelpText);
                    return Usage;
            }
        }
        catch (ArgumentException e) { error.WriteLine(e.Message); return Usage; }
        catch (InvalidDataException e) { error.WriteLine(e.Message); return Invalid; }
        catch (JsonException e) { error.WriteLine("Recipe JSON is invalid: " + e.Message); return Invalid; }
        catch (OperationCanceledException) { error.WriteLine("Cancelled."); return Failed; }
        catch (Exception e) when (parsed.Command == "build") { error.WriteLine("Build failed: " + e.Message); return Failed; }
    }

    private static void ListFeatures(TextWriter output, bool json)
    {
        var visible = CleanupCatalog.Options.Where(o => !LockedComponents.LockedOptionIds.Contains(o.Id)).ToArray();
        var tiny11 = CleanupCatalog.ForMode(BuildMode.Tiny11).ToHashSet(StringComparer.Ordinal);
        if (json)
        {
            output.WriteLine(JsonSerializer.Serialize(visible.Select(o => new
            {
                o.Id, o.Title, ActionTitle = OptionPresentation.ActionTitle(o), Step = OptionPresentation.StepOf(o).ToString(),
                ActionGroup = OptionPresentation.GroupOf(o).ToString(), o.Description, o.Category, Kind = o.Kind.ToString(),
                Origin = o.Origin.Length > 0 ? o.Origin : "Tiny11 (upstream builder)",
                o.WeakensSecurity, InTiny11Preset = tiny11.Contains(o.Id), o.CustomOnly
            }), new JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        foreach (var step in Enum.GetValues<WizardStep>())
        {
            output.WriteLine("== " + OptionPresentation.StepTitleEnglish(step));
            var inStep = visible.Where(o => OptionPresentation.StepOf(o) == step).ToArray();
            foreach (var group in Enum.GetValues<OptionGroup>())
            {
                var members = inStep.Where(o => OptionPresentation.GroupOf(o) == group).ToArray();
                if (members.Length == 0) continue;
                output.WriteLine("  " + OptionPresentation.GroupTitleEnglish(group));
                foreach (var o in members)
                    output.WriteLine($"    {(o.WeakensSecurity ? "!" : " ")} {o.Id,-26} {OptionPresentation.ActionTitle(o)}  [{o.Category}; {(o.Origin.Length > 0 ? o.Origin : "upstream")}]");
            }
            if (step == WizardStep.Tiny11Core)
                foreach (var item in OptionPresentation.LockedCoreItems)
                    output.WriteLine($"    [locked] {(LockedComponents.LockedOptionIds.Contains(item.Id) ? "(hidden option)" : item.Id),-26} {item.Title}  (Locked: kept in DoomedOS)");
        }
        output.WriteLine();
        output.WriteLine("By category:");
        foreach (var group in visible.GroupBy(o => o.Category))
        {
            output.WriteLine(group.Key);
            foreach (var o in group)
                output.WriteLine($"  {(o.WeakensSecurity ? "!" : " ")} {o.Id,-26} {OptionPresentation.ActionTitle(o)}" +
                                 $"  [{(o.Origin.Length > 0 ? o.Origin : "upstream")}{(tiny11.Contains(o.Id) ? ", in Tiny11 preset" : "")}]");
        }
        output.WriteLine();
        output.WriteLine("! = weakens security: off by default and needs --accept-risk.");
    }
}
