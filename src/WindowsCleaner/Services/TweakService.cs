using Microsoft.Win32;
using WindowsCleaner.Models;

namespace WindowsCleaner.Services;

/// <summary>Catalog of AI / privacy tweaks plus apply / revert / status logic.</summary>
public sealed class TweakService
{
    private readonly TweakBackupStore _backup = new();

    private static RegistryOp Dword(Hive h, string sub, string name, int value) =>
        new() { Hive = h, SubKey = sub, ValueName = name, AppliedValue = value, Kind = RegistryValueKind.DWord };

    public static List<Tweak> BuildCatalog()
    {
        return new List<Tweak>
        {
            // ---------------- AI ----------------
            new()
            {
                Id = "ai.copilot",
                Name = "Disable Windows Copilot",
                Description = "Turns off the Copilot button and the Copilot experience.",
                Category = TweakCategory.Ai,
                RequiresRestart = true,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0),
                },
            },
            new()
            {
                Id = "ai.recall",
                Name = "Disable Windows Recall & AI data analysis",
                Description = "Blocks Recall snapshots and AI analysis of your activity.",
                Category = TweakCategory.Ai,
                RequiresRestart = true,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                },
            },
            new()
            {
                Id = "ai.clicktodo",
                Name = "Disable Click to Do",
                Description = "Turns off the on-screen AI 'Click to Do' actions overlay.",
                Category = TweakCategory.Ai,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1),
                },
            },
            new()
            {
                Id = "ai.searchbing",
                Name = "Disable web/Bing results in Start search",
                Description = "Removes Bing web suggestions from the Start menu search box.",
                Category = TweakCategory.Ai,
                RequiresRestart = true,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent", 0),
                },
            },
            new()
            {
                Id = "ai.edgecopilot",
                Name = "Disable Copilot in Microsoft Edge",
                Description = "Hides the Edge sidebar/Copilot button.",
                Category = TweakCategory.Ai,
                Ops = new[]
                {
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", 0),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "ShowMicrosoftRewards", 0),
                },
            },

            // ---------------- Privacy ----------------
            new()
            {
                Id = "priv.telemetry",
                Name = "Minimize diagnostic data (telemetry)",
                Description = "Sets telemetry to the lowest level allowed by policy.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0),
                    Dword(Hive.HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0),
                },
            },
            new()
            {
                Id = "priv.advertisingid",
                Name = "Disable advertising ID",
                Description = "Stops apps using your advertising ID for personalized ads.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", "DisabledByGroupPolicy", 1),
                },
            },
            new()
            {
                Id = "priv.activityhistory",
                Name = "Disable activity history & Timeline",
                Description = "Stops Windows collecting and uploading your activity history.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0),
                    Dword(Hive.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0),
                },
            },
            new()
            {
                Id = "priv.tailored",
                Name = "Disable tailored experiences",
                Description = "Stops Windows using diagnostic data for personalized tips and ads.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0),
                },
            },
            new()
            {
                Id = "priv.suggestions",
                Name = "Disable suggested content & tips",
                Description = "Turns off Start/Settings suggestions, tips, and 'spotlight' app pushes.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353698Enabled", 0),
                },
            },
            new()
            {
                Id = "priv.starttrack",
                Name = "Disable Start menu app-launch tracking",
                Description = "Stops Windows tracking which apps you launch to show 'most used'.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0),
                },
            },
            new()
            {
                Id = "priv.feedback",
                Name = "Disable feedback requests",
                Description = "Stops Windows periodically asking for feedback.",
                Category = TweakCategory.Privacy,
                Ops = new[]
                {
                    Dword(Hive.HKCU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0),
                    Dword(Hive.HKCU, @"Software\Microsoft\Siuf\Rules", "PeriodInNanoSeconds", 0),
                },
            },
        };
    }

    /// <summary>Reads the registry to determine whether each tweak is currently applied.</summary>
    public void RefreshStatus(IEnumerable<Tweak> tweaks)
    {
        foreach (var t in tweaks)
            t.Applied = t.Ops.All(IsOpApplied);
    }

    private static bool IsOpApplied(RegistryOp op)
    {
        try
        {
            using var baseKey = op.OpenBaseKey();
            using var sub = baseKey.OpenSubKey(op.SubKey, writable: false);
            object? current = sub?.GetValue(op.ValueName, null);
            if (current is null) return false;
            return current.ToString() == op.AppliedValue.ToString();
        }
        catch { return false; }
    }

    /// <summary>Applies a tweak, capturing original values first. Returns an error or null.</summary>
    public string? Apply(Tweak tweak)
    {
        try
        {
            foreach (var op in tweak.Ops)
            {
                _backup.CaptureIfAbsent(op);
                using var baseKey = op.OpenBaseKey();
                using var sub = baseKey.CreateSubKey(op.SubKey);
                sub?.SetValue(op.ValueName, op.AppliedValue, op.Kind);
            }
            tweak.Applied = true;
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>Reverts a tweak to its captured pre-tweak state. Returns an error or null.</summary>
    public string? Revert(Tweak tweak)
    {
        try
        {
            foreach (var op in tweak.Ops)
                _backup.Restore(op);
            tweak.Applied = tweak.Ops.All(IsOpApplied);
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }
}
