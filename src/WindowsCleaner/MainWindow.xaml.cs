using System.Windows;
using System.Windows.Controls;
using WindowsCleaner.ViewModels;

namespace WindowsCleaner;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private async void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.OriginalSource is not TabControl) return; // ignore inner selection changes
        if (DataContext is MainViewModel vm && Tabs.SelectedIndex == 1)
            await vm.Debloat.EnsureLoadedAsync();
    }
}
