using System.Text.Json;
using WindowsCleaner.Models;

namespace WindowsCleaner.Services;

/// <summary>Lists and removes UWP/Appx packages via PowerShell.</summary>
public sealed class AppxService
{
    // Known removable bloat — matched case-insensitively against the package Name.
    private static readonly string[] CommonBloat =
    {
        "Microsoft.BingNews", "Microsoft.BingWeather", "Microsoft.BingSearch",
        "Microsoft.GamingApp", "Microsoft.Xbox", "Microsoft.XboxGamingOverlay",
        "Microsoft.XboxGameOverlay", "Microsoft.XboxIdentityProvider",
        "Microsoft.XboxSpeechToTextOverlay", "Microsoft.Xbox.TCUI",
        "Microsoft.ZuneMusic", "Microsoft.ZuneVideo",
        "Microsoft.MicrosoftSolitaireCollection", "Microsoft.People",
        "Microsoft.windowscommunicationsapps", "Microsoft.YourPhone",
        "Microsoft.MicrosoftOfficeHub", "Microsoft.Office.OneNote",
        "Microsoft.SkypeApp", "Microsoft.Getstarted", "Microsoft.GetHelp",
        "Microsoft.WindowsFeedbackHub", "Microsoft.Microsoft3DViewer",
        "Microsoft.MixedReality.Portal", "Microsoft.Wallet",
        "Microsoft.Todos", "Microsoft.PowerAutomateDesktop",
        "Microsoft.Clipchamp", "MicrosoftTeams", "MSTeams",
        "Microsoft.MicrosoftStickyNotes", "Microsoft.WindowsMaps",
        "Microsoft.Copilot", "Microsoft.Windows.Ai.Copilot.Provider",
        "Microsoft.OutlookForWindows", "Microsoft.549981C3F5F10", // Cortana
        "Microsoft.QuickAssist",
    };

    // Never offer to remove these — removing them breaks Windows.
    private static readonly string[] Protected =
    {
        "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp",
        "Microsoft.DesktopAppInstaller", "Microsoft.VCLibs",
        "Microsoft.NET", "Microsoft.UI.Xaml", "Microsoft.Services.Store",
        "Microsoft.WindowsAppRuntime", "Microsoft.Windows.ShellExperienceHost",
        "Microsoft.Windows.StartMenuExperienceHost", "Microsoft.Windows.SecHealthUI",
        "Microsoft.Windows.CloudExperienceHost", "Microsoft.AAD.BrokerPlugin",
        "Microsoft.Windows.Photos", "Microsoft.WindowsTerminal",
        "Microsoft.WindowsCalculator", "Microsoft.Windows.Search",
        "Microsoft.LockApp", "Microsoft.Windows.ContentDeliveryManager",
        "Microsoft.AccountsControl", "Microsoft.AsyncTextService",
        "Microsoft.CredDialogHost", "Microsoft.ECApp", "Microsoft.Win32WebViewHost",
        "MicrosoftWindows.Client", "Microsoft.SecHealthUI",
        "NcsiUwpApp", "Microsoft.Windows.NarratorQuickStart",
    };

    public async Task<List<AppPackage>> ListAsync(CancellationToken ct = default)
    {
        // Wrap in an array so a single result still serializes as a JSON array.
        const string cmd =
            "$ErrorActionPreference='SilentlyContinue'; " +
            "@(Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable } | " +
            "Select-Object Name, PackageFullName, Publisher, " +
            "@{N='DisplayName';E={ (Get-AppxPackageManifest $_ -ErrorAction SilentlyContinue).Package.Properties.DisplayName }}) | " +
            "ConvertTo-Json -Depth 3 -Compress";

        var (_, stdout, _) = await PowerShellRunner.RunAsync(cmd, ct);
        var result = new List<AppPackage>();
        if (string.IsNullOrWhiteSpace(stdout)) return result;

        try
        {
            using var doc = JsonDocument.Parse(stdout.Trim());
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                foreach (var el in root.EnumerateArray())
                    AddPackage(result, el);
            else if (root.ValueKind == JsonValueKind.Object)
                AddPackage(result, root);
        }
        catch (JsonException) { /* malformed output — return what we have */ }

        return result
            .OrderByDescending(p => p.IsCommonBloat)
            .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddPackage(List<AppPackage> list, JsonElement el)
    {
        string name = GetString(el, "Name");
        string full = GetString(el, "PackageFullName");
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(full)) return;

        string display = GetString(el, "DisplayName");
        if (string.IsNullOrEmpty(display) || display.StartsWith("ms-resource"))
            display = name;

        bool prot = Protected.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        bool bloat = !prot && CommonBloat.Any(b => name.StartsWith(b, StringComparison.OrdinalIgnoreCase));

        list.Add(new AppPackage
        {
            Name = name,
            PackageFullName = full,
            DisplayName = display,
            Publisher = GetString(el, "Publisher"),
            IsCommonBloat = bloat,
            IsProtected = prot,
            Selected = false,
        });
    }

    private static string GetString(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    /// <summary>Removes a single package for the current user. Returns null on success or an error message.</summary>
    public async Task<string?> RemoveAsync(AppPackage pkg, CancellationToken ct = default)
    {
        if (pkg.IsProtected) return "Protected package — removal blocked.";

        string cmd = $"Remove-AppxPackage -Package '{Escape(pkg.PackageFullName)}' -ErrorAction Stop";
        var (exit, _, stderr) = await PowerShellRunner.RunAsync(cmd, ct);
        if (exit == 0) return null;
        return string.IsNullOrWhiteSpace(stderr) ? $"Exit code {exit}" : stderr.Trim();
    }

    private static string Escape(string s) => s.Replace("'", "''");
}
