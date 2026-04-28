using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaApplication9.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";

    [ObservableProperty]
    private MineSweeperViewModel _mineSweeper = new();
}
