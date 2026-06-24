using System.Collections.ObjectModel;
using System.Windows;
using WindowsCleaner.Common;
using WindowsCleaner.Models;
using WindowsCleaner.Services;

namespace WindowsCleaner.ViewModels;

public sealed class CleanerViewModel : ObservableObject
{
    private readonly JunkScanner _scanner = new();

    public ObservableCollection<CleanupCategory> Categories { get; } = new(JunkScanner.BuildCategories());

    public RelayCommand ScanCommand { get; }
    public RelayCommand CleanCommand { get; }

    public CleanerViewModel()
    {
        ScanCommand = new RelayCommand(ScanAsync, () => !IsBusy);
        CleanCommand = new RelayCommand(CleanAsync, () => !IsBusy && _hasScanned);
    }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; private set { if (SetField(ref _isBusy, value)) RaiseCommands(); } }

    private bool _hasScanned;

    private string _status = "Click “Scan” to size up reclaimable junk.";
    public string Status { get => _status; private set => SetField(ref _status, value); }

    private string _totalDisplay = "";
    public string TotalDisplay { get => _totalDisplay; private set => SetField(ref _totalDisplay, value); }

    private async Task ScanAsync()
    {
        IsBusy = true;
        Status = "Scanning…";
        try
        {
            await Task.Run(() =>
            {
                foreach (var cat in Categories)
                {
                    var r = _scanner.Scan(cat);
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        cat.SizeBytes = r.Bytes;
                        cat.FileCount = r.FileCount;
                        cat.Scanned = true;
                    });
                }
            });
            _hasScanned = true;
            UpdateTotal("Scan complete.");
        }
        finally { IsBusy = false; }
    }

    private async Task CleanAsync()
    {
        long selectedBytes = Categories.Where(c => c.Selected).Sum(c => c.SizeBytes);
        var confirm = MessageBox.Show(
            $"Permanently delete the selected junk (about {Format.Bytes(selectedBytes)})?\n\n" +
            "This cannot be undone.",
            "Confirm clean", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        IsBusy = true;
        Status = "Cleaning…";
        long freed = 0;
        int errors = 0;
        try
        {
            await Task.Run(() =>
            {
                foreach (var cat in Categories.Where(c => c.Selected).ToList())
                {
                    var r = _scanner.Clean(cat);
                    freed += r.BytesFreed;
                    errors += r.Errors;
                    var rescan = _scanner.Scan(cat); // off the UI thread
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        cat.SizeBytes = rescan.Bytes;
                        cat.FileCount = rescan.FileCount;
                    });
                }
            });
            UpdateTotal($"Freed {Format.Bytes(freed)}." +
                        (errors > 0 ? $" {errors} file(s) were in use and skipped." : ""));
        }
        finally { IsBusy = false; }
    }

    private void UpdateTotal(string status)
    {
        long total = Categories.Where(c => c.Scanned).Sum(c => c.SizeBytes);
        TotalDisplay = $"Reclaimable: {Format.Bytes(total)}";
        Status = status;
    }

    private void RaiseCommands()
    {
        ScanCommand.RaiseCanExecuteChanged();
        CleanCommand.RaiseCanExecuteChanged();
    }
}
