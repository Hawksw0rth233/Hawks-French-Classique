using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.RSC1917;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "team.aminus.rsc1917";
    public string Name { get; init; } = "Hawks's French Classique - RSC1917";
    public string Author { get; init; } = "Hawks";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.1.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } = new() { ["team.aminus.chauchat"] = new(">=0.1.0") };
    public string? Url { get; init; } = "https://github.com/Hawksw0rth233/Hawks-French-Classique";
    public string License { get; init; } = "All rights reserved";
    public bool HasPrepatcher { get; init; } = false;
}
