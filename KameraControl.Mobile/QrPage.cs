using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace KameraControl.Mobile;

internal sealed class QrPage : ContentPage
{
    readonly CameraBarcodeReaderView reader = new()
    {
        Options = new BarcodeReaderOptions { Formats = BarcodeFormats.TwoDimensional, Multiple = false }
    };
    readonly TaskCompletionSource<string?> result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    bool closing;

    public QrPage()
    {
        SafeAreaEdges = SafeAreaEdges.All;
        BackgroundColor = Colors.Black;
        var cancel = new Button { Text = "Abbrechen" };
        cancel.Clicked += async (_, _) => await Finish(null);
        var grid = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        grid.Add(new Label { Text = "QR-Code vom PC vollständig ins Bild halten", Padding = 16, TextColor = Colors.White });
        grid.Add(reader, 0, 1);
        grid.Add(cancel, 0, 2);
        Content = grid;
        reader.BarcodesDetected += Detected;
    }

    void Detected(object? sender, BarcodeDetectionEventArgs args)
    {
        var code = args.Results?.FirstOrDefault()?.Value;
        if (!string.IsNullOrWhiteSpace(code))
            MainThread.BeginInvokeOnMainThread(async () => await Finish(code));
    }

    protected override bool OnBackButtonPressed()
    {
        _ = Finish(null);
        return true;
    }

    async Task Finish(string? code)
    {
        if (closing) return;
        closing = true;
        try
        {
            reader.BarcodesDetected -= Detected;
            reader.IsDetecting = false;
            if (Navigation.ModalStack.LastOrDefault() == this) await Navigation.PopModalAsync();
            result.TrySetResult(code);
        }
        catch (Exception ex) { result.TrySetException(ex); }
    }

    public static async Task<string?> Scan(ContentPage owner)
    {
        if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            throw new InvalidOperationException("Kamerazugriff nicht erlaubt. Bitte in den Systemeinstellungen erlauben.");
        if (!owner.IsLoaded) return null;
        var scanner = new QrPage();
        await owner.Navigation.PushModalAsync(scanner);
        return await scanner.result.Task;
    }
}
