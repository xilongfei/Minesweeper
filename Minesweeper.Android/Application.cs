using Android.App;
using Android.Runtime;
using Avalonia.Android;

namespace Minesweeper.Android
{
    [Application]
    public class App : AvaloniaAndroidApplication<Minesweeper.App>
    {
        protected App(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }
    }
}
