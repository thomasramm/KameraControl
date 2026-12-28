using Android.App;
using Android.Content.PM;
using Android.OS;

namespace KameraControl.Mobile;

[Activity(Exported = true, Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (!hasFocus || Window == null) return;
        var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (controller == null) return;
        controller.Hide(AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars());
        controller.SystemBarsBehavior = 2;
    }
}
