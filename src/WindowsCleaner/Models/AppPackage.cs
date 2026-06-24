using WindowsCleaner.Common;

namespace WindowsCleaner.Models;

/// <summary>An installed UWP/Appx package that can be removed for the current user.</summary>
public sealed class AppPackage : ObservableObject
{
    public required string PackageFullName { get; init; }
    public required string Name { get; init; }       // e.g. Microsoft.XboxGamingOverlay
    public required string DisplayName { get; init; } // friendly name when available
    public string Publisher { get; init; } = "";

    /// <summary>True for packages widely considered safe-ish bloatware to remove.</summary>
    public bool IsCommonBloat { get; init; }

    /// <summary>True for packages that are risky to remove (Store, .NET runtimes, frameworks).</summary>
    public bool IsProtected { get; init; }

    private bool _selected;
    public bool Selected
    {
        get => _selected;
        set { if (!IsProtected) SetField(ref _selected, value); }
    }
}
