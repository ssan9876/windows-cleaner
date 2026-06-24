using Microsoft.Win32;

namespace WindowsCleaner.Models;

public enum Hive { HKCU, HKLM }

/// <summary>A single registry value to write when a tweak is applied.</summary>
public sealed class RegistryOp
{
    public required Hive Hive { get; init; }
    public required string SubKey { get; init; }
    public required string ValueName { get; init; }
    public required object AppliedValue { get; init; }
    public RegistryValueKind Kind { get; init; } = RegistryValueKind.DWord;

    public RegistryKey OpenBaseKey() =>
        Hive == Hive.HKCU
            ? RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default)
            : RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
}
