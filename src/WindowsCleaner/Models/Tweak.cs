using WindowsCleaner.Common;

namespace WindowsCleaner.Models;

public enum TweakCategory { Ai, Privacy }

/// <summary>
/// A toggleable system tweak backed by one or more registry writes.
/// "Applied" means the writes have been made (feature disabled / setting changed).
/// </summary>
public sealed class Tweak : ObservableObject
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required TweakCategory Category { get; init; }
    public required IReadOnlyList<RegistryOp> Ops { get; init; }

    /// <summary>Requires a sign-out / restart / explorer restart to take full effect.</summary>
    public bool RequiresRestart { get; init; }

    private bool _selected = true;
    public bool Selected { get => _selected; set => SetField(ref _selected, value); }

    private bool _applied;
    /// <summary>Reflects whether the registry currently matches the "applied" state.</summary>
    public bool Applied { get => _applied; set { if (SetField(ref _applied, value)) OnPropertyChanged(nameof(StatusDisplay)); } }

    public string StatusDisplay => Applied ? "Applied" : "Not applied";
}
