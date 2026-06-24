# Windows Cleaner

A free, open desktop app for Windows 11 that helps you:

- **Clean junk files** — temp folders, Windows Update cache, prefetch, error reports, thumbnail cache, browser caches, and the Recycle Bin, with a size preview before you delete anything.
- **Debloat** — list and uninstall preinstalled Microsoft Store apps (Xbox, Bing, Teams, Solitaire, …). System-critical packages are hidden; common bloat is highlighted and selectable in one click.
- **Disable AI features** — Copilot, Windows Recall, Click to Do, and Bing/AI results in Start search.
- **Privacy & telemetry** — minimize diagnostic data, disable advertising ID, activity history, tailored experiences, suggested content, and feedback prompts.

A lightweight, transparent alternative to tools like CCleaner. WPF + .NET 8, no telemetry, no bundled extras.

## Safety

- The app runs **as administrator** (required to clean system folders and write machine-wide policy keys).
- Tweaks are **reversible**: before applying, the original registry value is recorded to
  `%LocalAppData%\WindowsCleaner\tweak-backup.json`, and **Revert selected** restores it exactly.
- A **System Restore point** is created before applying tweaks (toggle on each tweak tab; requires System Protection to be enabled on `C:`).
- Cleaning is **not** reversible — you confirm an estimated size before deletion, and files in use are skipped.

## Build & run

Requires the .NET 8 SDK. If you don't have it:

```powershell
winget install Microsoft.DotNet.SDK.8
```

Then from the repo root:

```powershell
dotnet build
dotnet run --project src/WindowsCleaner
```

> Running via `dotnet run` will prompt for UAC elevation because the app manifest requests administrator rights.

### Publish a single self-contained .exe

```powershell
dotnet publish src/WindowsCleaner -c Release -r win-x64 `
  -p:PublishSingleFile=true -p:SelfContained=true --output publish
```

The resulting `publish\WindowsCleaner.exe` runs on any Windows 10/11 x64 machine without installing .NET.

## Project layout

```
src/WindowsCleaner/
  Common/      ObservableObject, RelayCommand, byte formatting
  Models/      CleanupCategory, AppPackage, Tweak, RegistryOp
  Services/    JunkScanner, AppxService, TweakService + backup, RestorePointService
  ViewModels/  Cleaner, Debloat, Tweaks (AI/Privacy), Main
  Views/       CleanerView, DebloatView, TweaksView
  Theme.xaml   dark theme
```

## Notes & caveats

- App removal uses `Remove-AppxPackage` for the **current user**. Some apps reprovision for new users; this app does not deprovision system-wide.
- A few tweaks (Copilot, Recall, web search) need a sign-out, restart, or Explorer restart to fully take effect — these are tagged **needs restart**.
- Telemetry level `0` (Security) is fully honored only on Enterprise/Education editions; on Home/Pro it's clamped to Basic by Windows.

## License

MIT. Use at your own risk — this tool changes system settings and deletes files.
