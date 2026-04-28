using Android.App;
using Android.Runtime;
using Avalonia.Android;

namespace AvaloniaApplication9.Android
{
    [Application]
    public class App : AvaloniaAndroidApplication<AvaloniaApplication9.App>
    {
        protected App(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }
    }
}
