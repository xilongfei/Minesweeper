using CommunityToolkit.Mvvm.ComponentModel;

namespace Minesweeper.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";

    [ObservableProperty]
    private MineSweeperViewModel _mineSweeper = new();
}
