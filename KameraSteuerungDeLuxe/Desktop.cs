using System.Windows;
using System.Windows.Input;

namespace KameraSteuerungDeLuxe;

public partial class App
{
    internal static void EnsureVisible(Window? window)
    {
        if (window == null) return;
        var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        if (MonitorFromWindow(handle, 0) == IntPtr.Zero)
        {
            window.Left = SystemParameters.WorkArea.Left;
            window.Top = SystemParameters.WorkArea.Top;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
}

public partial class MainWindow
{
    void Shortcuts(object sender, KeyEventArgs e)
    {
        int n = (int)e.Key - (int)Key.D0;
        if (n is < 0 or > 9) n = (int)e.Key - (int)Key.NumPad0;
        if (n is < 0 or > 9 || e.IsRepeat || Keyboard.Modifiers != ModifierKeys.None) return;
        var b = _settings.DisplayButtons.FirstOrDefault(b => b.Aktiviert && b.Preset == n.ToString());
        if (b != null) _model.ButtonClickCommand.Execute(b);
    }
}
