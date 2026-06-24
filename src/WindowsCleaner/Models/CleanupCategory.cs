using WindowsCleaner.Common;

namespace WindowsCleaner.Models;

public enum CleanupKind
{
    /// <summary>Delete every file under the given directories.</summary>
    Directories,
    /// <summary>Special handling: empty the Recycle Bin via shell API.</summary>
    RecycleBin
}

/// <summary>One scannable / cleanable junk category shown as a checkbox row.</summary>
public sealed class CleanupCategory : ObservableObject
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public CleanupKind Kind { get; init; } = CleanupKind.Directories;

    /// <summary>Root directories whose contents are removed. Missing dirs are ignored.</summary>
    public IReadOnlyList<string> Directories { get; init; } = Array.Empty<string>();

    /// <summary>Only delete files older than this many days (0 = no age filter).</summary>
    public int MinAgeDays { get; init; }

    /// <summary>When true this row is potentially disruptive (e.g. clears browser cache → re-login).</summary>
    public bool Risky { get; init; }

    private bool _selected = true;
    public bool Selected { get => _selected; set => SetField(ref _selected, value); }

    private long _sizeBytes;
    public long SizeBytes { get => _sizeBytes; set { if (SetField(ref _sizeBytes, value)) OnPropertyChanged(nameof(SizeDisplay)); } }

    private int _fileCount;
    public int FileCount { get => _fileCount; set { if (SetField(ref _fileCount, value)) OnPropertyChanged(nameof(SizeDisplay)); } }

    private bool _scanned;
    public bool Scanned { get => _scanned; set { if (SetField(ref _scanned, value)) OnPropertyChanged(nameof(SizeDisplay)); } }

    public string SizeDisplay => !Scanned ? "—" : $"{Format.Bytes(SizeBytes)} ({FileCount:N0} files)";
}
