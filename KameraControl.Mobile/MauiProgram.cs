using ZXing.Net.Maui.Controls;
using KameraControl.Core;
namespace KameraControl.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().UseBarcodeReader().Build();
}

public class App : Application
{
    protected override Window CreateWindow(IActivationState? state)
    {
        var page = new RemotePage();
        var window = new Window(page);
        var timer = page.Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(15);
        timer.Tick += async (_, _) => await page.Probe();
        window.Activated += async (_, _) =>
        {
            DeviceDisplay.Current.KeepScreenOn = true;
            timer.Start();
            await page.Probe();
        };
        window.Deactivated += async (_, _) =>
        {
            timer.Stop();
            DeviceDisplay.Current.KeepScreenOn = false;
            await page.Suspend();
        };
        return window;
    }
}
