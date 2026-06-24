using Microsoft.Win32;

namespace WindowsCleaner.Services;

/// <summary>Creates a System Restore point so tweaks can be rolled back at the OS level.</summary>
public sealed class RestorePointService
{
    public async Task<string?> CreateAsync(string description, CancellationToken ct = default)
    {
        // Windows throttles restore points to once per 24h by default; relax it for this run.
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore");
            key?.SetValue("SystemRestorePointCreationFrequency", 0, RegistryValueKind.DWord);
        }
        catch { /* best effort */ }

        string cmd =
            $"Checkpoint-Computer -Description '{description.Replace("'", "''")}' " +
            "-RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop";

        var (exit, _, stderr) = await PowerShellRunner.RunAsync(cmd, ct);
        if (exit == 0) return null;

        string msg = string.IsNullOrWhiteSpace(stderr) ? $"Exit code {exit}" : stderr.Trim();
        if (msg.Contains("disabled", StringComparison.OrdinalIgnoreCase))
            msg += " (System Protection appears to be turned off for the system drive.)";
        return msg;
    }
}
