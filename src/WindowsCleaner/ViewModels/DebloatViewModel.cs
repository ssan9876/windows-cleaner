using System.Collections.ObjectModel;
using System.Windows;
using WindowsCleaner.Common;
using WindowsCleaner.Models;
using WindowsCleaner.Services;

namespace WindowsCleaner.ViewModels;

public sealed class DebloatViewModel : ObservableObject
{
    private readonly AppxService _appx = new();

    public ObservableCollection<AppPackage> Packages { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand SelectBloatCommand { get; }
    public RelayCommand RemoveCommand { get; }

    public DebloatViewModel()
    {
        RefreshCommand = new RelayCommand(RefreshAsync, () => !IsBusy);
        SelectBloatCommand = new RelayCommand(SelectBloat, () => !IsBusy && Packages.Count > 0);
        RemoveCommand = new RelayCommand(RemoveAsync, () => !IsBusy && Packages.Any(p => p.Selected));
    }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; private set { if (SetField(ref _isBusy, value)) RaiseCommands(); } }

    private bool _loaded;

    private string _status = "Click “Refresh” to list installed apps.";
    public string Status { get => _status; private set => SetField(ref _status, value); }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        _loaded = true;
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        Status = "Listing installed packages…";
        try
        {
            var list = await _appx.ListAsync();
            Packages.Clear();
            foreach (var p in list) Packages.Add(p);
            int bloat = Packages.Count(p => p.IsCommonBloat);
            Status = $"{Packages.Count} removable apps found ({bloat} flagged as common bloat).";
        }
        catch (Exception ex) { Status = "Failed to list apps: " + ex.Message; }
        finally { IsBusy = false; RaiseCommands(); }
    }

    private void SelectBloat()
    {
        foreach (var p in Packages)
            p.Selected = p.IsCommonBloat;
        RaiseCommands();
    }

    private async Task RemoveAsync()
    {
        var targets = Packages.Where(p => p.Selected).ToList();
        if (targets.Count == 0) return;

        var confirm = MessageBox.Show(
            $"Uninstall {targets.Count} app(s) for the current user?\n\n" +
            string.Join("\n", targets.Take(15).Select(t => "• " + t.DisplayName)) +
            (targets.Count > 15 ? $"\n…and {targets.Count - 15} more" : ""),
            "Confirm uninstall", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        IsBusy = true;
        int removed = 0, failed = 0;
        try
        {
            foreach (var pkg in targets)
            {
                Status = $"Removing {pkg.DisplayName}…";
                var err = await _appx.RemoveAsync(pkg);
                if (err is null)
                {
                    removed++;
                    Application.Current.Dispatcher.Invoke(() => Packages.Remove(pkg));
                }
                else failed++;
            }
            Status = $"Removed {removed} app(s)." + (failed > 0 ? $" {failed} failed." : "");
        }
        finally { IsBusy = false; RaiseCommands(); }
    }

    private void RaiseCommands()
    {
        RefreshCommand.RaiseCanExecuteChanged();
        SelectBloatCommand.RaiseCanExecuteChanged();
        RemoveCommand.RaiseCanExecuteChanged();
    }
}
