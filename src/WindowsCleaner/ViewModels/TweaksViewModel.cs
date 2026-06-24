using System.Collections.ObjectModel;
using System.Windows;
using WindowsCleaner.Common;
using WindowsCleaner.Models;
using WindowsCleaner.Services;

namespace WindowsCleaner.ViewModels;

/// <summary>Drives one category (AI or Privacy) of registry tweaks.</summary>
public sealed class TweaksViewModel : ObservableObject
{
    private readonly TweakService _service;
    private readonly RestorePointService _restore = new();
    private readonly TweakCategory _category;

    public ObservableCollection<Tweak> Tweaks { get; }

    public RelayCommand ApplyCommand { get; }
    public RelayCommand RevertCommand { get; }

    public TweaksViewModel(TweakCategory category, TweakService service, IEnumerable<Tweak> all)
    {
        _category = category;
        _service = service;
        Tweaks = new ObservableCollection<Tweak>(all.Where(t => t.Category == category));
        _service.RefreshStatus(Tweaks);

        ApplyCommand = new RelayCommand(ApplyAsync, () => !IsBusy && Tweaks.Any(t => t.Selected));
        RevertCommand = new RelayCommand(RevertAsync, () => !IsBusy && Tweaks.Any(t => t.Selected));
    }

    public bool CreateRestorePoint { get; set; } = true;

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; private set { if (SetField(ref _isBusy, value)) RaiseCommands(); } }

    private string _status = "Select tweaks, then Apply. A restore point is created first by default.";
    public string Status { get => _status; private set => SetField(ref _status, value); }

    private async Task ApplyAsync()
    {
        var targets = Tweaks.Where(t => t.Selected).ToList();
        if (targets.Count == 0) return;

        IsBusy = true;
        try
        {
            if (CreateRestorePoint)
            {
                Status = "Creating system restore point…";
                var rpErr = await _restore.CreateAsync($"Windows Cleaner – before {_category} tweaks");
                if (rpErr is not null)
                {
                    var go = MessageBox.Show(
                        $"Could not create a restore point:\n{rpErr}\n\nApply tweaks anyway?",
                        "Restore point failed", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (go != MessageBoxResult.Yes) { Status = "Cancelled."; return; }
                }
            }

            int ok = 0;
            string? lastErr = null;
            await Task.Run(() =>
            {
                foreach (var t in targets)
                {
                    var err = _service.Apply(t);
                    if (err is null) ok++; else lastErr = err;
                }
            });

            bool needsRestart = targets.Any(t => t.RequiresRestart && t.Applied);
            Status = $"Applied {ok}/{targets.Count} tweak(s)." +
                     (needsRestart ? " Sign out or restart for full effect." : "") +
                     (lastErr is not null ? $" Last error: {lastErr}" : "");
        }
        finally { IsBusy = false; }
    }

    private async Task RevertAsync()
    {
        var targets = Tweaks.Where(t => t.Selected).ToList();
        if (targets.Count == 0) return;

        IsBusy = true;
        try
        {
            int ok = 0;
            await Task.Run(() =>
            {
                foreach (var t in targets)
                    if (_service.Revert(t) is null) ok++;
            });
            Status = $"Reverted {ok}/{targets.Count} tweak(s) to their original values.";
        }
        finally { IsBusy = false; }
    }

    private void RaiseCommands()
    {
        ApplyCommand.RaiseCanExecuteChanged();
        RevertCommand.RaiseCanExecuteChanged();
    }
}
