using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;
using System.Text;
using System.Text.RegularExpressions;

namespace HuntSmith.Core.Mods.Rise;

public sealed record TeleportOptions(string GestureName);

internal sealed class TeleportHandler(string root, ModInstallStateStore? stateStore)
    : PayloadHandler([() => Load(root)], stateStore), IConfigurableMod<TeleportOptions>
{
    private static readonly Regex Comparison = new(@"(\bcurNodeID\s*==\s*)732121360\b");

    public TeleportOptions CreateDefaults()
    {
        return new("Greetings");
    }

    public IReadOnlyList<string> Validate(TeleportOptions options)
    {
        return options.GestureName is not null && GetGestures().ContainsKey(options.GestureName)
                ? [] : ["Choose a valid teleport gesture."];
    }

    public override Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return Task.FromResult(new ModOperationResult(ModOperationCode.Blocked, "Choose a teleport gesture."));
    }

    public Task<ModOperationResult> InstallAsync(ModOperationContext context, TeleportOptions options, CancellationToken ct)
    {
        return options.GestureName is not null && GetGestures().TryGetValue(options.GestureName, out string? gesture)
                ? DeployAsync(context, () => Load(root).Select(file => Render(file, gesture)).ToArray(), ct)
                : Task.FromResult(new ModOperationResult(ModOperationCode.Blocked, "Choose a valid teleport gesture."));
    }

    protected override IEnumerable<PayloadFile> UninstallPayloads()
    {
        return Load(root).SelectMany(file => GetGestures().Values.Distinct().Select(gesture => Render(file, gesture)));
    }

    private static PayloadFile[] Load(string root)
    {
        return FileDeployment.Load(root, "Teleport", "reframework/autorun");
    }

    private Dictionary<string, string> GetGestures()
    {
        return File.ReadLines(FileDeployment.Resolve(root, "GestureLUT.data"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(',', StringSplitOptions.TrimEntries))
            .ToDictionary(parts => parts[0], parts => uint.TryParse(parts[1], out _)
                ? parts[1] : throw new InvalidDataException("Invalid gesture ID."), StringComparer.Ordinal);
    }

    private static PayloadFile Render(PayloadFile file, string gesture)
    {
        if (Path.GetFileName(file.RelativePath) != "Teleport_to_target.lua" || gesture == "732121360")
        {
            return file;
        }

        string script = File.ReadAllText(file.Source);
        return Comparison.Count(script) != 2
            ? throw new InvalidDataException("Unexpected Teleport script format.")
            : (file with { Rendered = Encoding.UTF8.GetBytes(Comparison.Replace(script, match => match.Groups[1].Value + gesture)) });
    }
}
