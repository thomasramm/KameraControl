using KameraControl.Core;
using KameraSteuerungDeLuxe.Core;
using QRCoder;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace KameraSteuerungDeLuxe;

public partial class SettingsWindow : Window
{
    readonly AppSettings original, draft;
    readonly CancellationTokenSource lifetime = new();
    SettingsWindowViewModel Model => (SettingsWindowViewModel)DataContext;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        original = settings;
        draft = settings.Copy();
        DataContext = new SettingsWindowViewModel(draft);
        Closed += (_, _) => lifetime.Cancel();
    }

    void Check(Action work)
    {
        try { work(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Einstellungen"); }
    }

    Profile Read()
    {
        if (Invalid(this)) throw new InvalidDataException("Eingabefehler prüfen.");
        var p = draft.Profile();
        p.Validate();
        return p;
    }

    static bool Invalid(DependencyObject element)
    {
        if (Validation.GetHasError(element)) return true;
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(element); i++)
            if (Invalid(System.Windows.Media.VisualTreeHelper.GetChild(element, i))) return true;
        return false;
    }

    void Save_Click(object sender, RoutedEventArgs e) => Check(() =>
    {
        Read();
        draft.LastReadNewsDate = original.LastReadNewsDate;
        draft.HideReadNews = original.HideReadNews;
        if (!AppSettingsManager.Save(draft, Model.SystemAutostart)) return;
        original.Commit(draft);
        DialogResult = true;
    });

    void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    async void SearchCamera_Click(object sender, RoutedEventArgs e)
    {
        try { await Model.SearchCameras(lifetime.Token); }
        catch (Exception ex) { if (!lifetime.IsCancellationRequested) MessageBox.Show(this, ex.Message); }
    }

    async void Test(object sender, RoutedEventArgs e)
    {
        try
        {
            await CameraService.Test(Read(), lifetime.Token);
            if (IsVisible) MessageBox.Show(this, "HTTP-Port erreichbar.");
        }
        catch (Exception ex) { if (IsVisible) MessageBox.Show(this, ex.Message); }
    }

    void Qr(object sender, RoutedEventArgs e) => Check(() =>
    {
        var code = Read().Transfer();
        var bytes = PngByteQRCodeHelper.GetQRCode(code, QRCodeGenerator.ECCLevel.M, 8);
        var bitmap = new BitmapImage();
        using var stream = new MemoryStream(bytes);
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        var panel = new DockPanel();
        var instructions = new TextBlock
        {
            Text = "Öffne auf dem Handy Kamerasteuerung DeLuxe.\n" +
                   "Tippe auf „Einstellungen“ → „QR scannen“.\n" +
                   "Scanne den Code, prüfe die Einstellungen und tippe auf „Speichern“.",
            FontSize = 15,
            LineHeight = 23,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 16, 16, 0)
        };
        DockPanel.SetDock(instructions, Dock.Top);
        panel.Children.Add(instructions);
        panel.Children.Add(new Image { Source = bitmap });
        new Window
        {
            Owner = this,
            Title = "Einstellungen aufs Handy übertragen",
            Width = 560,
            Height = 680,
            MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        }.ShowDialog();
    });

    void DragScene(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && e.OriginalSource is Image)
            DragDrop.DoDragDrop((Grid)sender, ((Grid)sender).DataContext, DragDropEffects.Move);
    }

    void DropScene(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(DisplayButton)) is DisplayButton item && draft.DisplayButtons.Contains(item))
            draft.DisplayButtons.Move(draft.DisplayButtons.IndexOf(item), draft.DisplayButtons.IndexOf((DisplayButton)((Grid)sender).DataContext));
    }
}
