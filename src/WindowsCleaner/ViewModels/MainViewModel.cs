using WindowsCleaner.Common;
using WindowsCleaner.Models;
using WindowsCleaner.Services;

namespace WindowsCleaner.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public CleanerViewModel Cleaner { get; }
    public DebloatViewModel Debloat { get; }
    public TweaksViewModel Ai { get; }
    public TweaksViewModel Privacy { get; }

    public MainViewModel()
    {
        var tweakService = new TweakService();
        var catalog = TweakService.BuildCatalog();

        Cleaner = new CleanerViewModel();
        Debloat = new DebloatViewModel();
        Ai = new TweaksViewModel(TweakCategory.Ai, tweakService, catalog);
        Privacy = new TweaksViewModel(TweakCategory.Privacy, tweakService, catalog);
    }
}
