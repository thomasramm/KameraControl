using KameraControl.Core;
using Microsoft.Maui.Controls.Shapes;

namespace KameraControl.Mobile;

public sealed partial class RemotePage
{
    static readonly Color Panel = Color.FromArgb("#183F56");

    static Border Card(View content) => new()
    {
        BackgroundColor = Panel, StrokeThickness = 0, Padding = 12,
        StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = content
    };

    static Grid WithTrailing(View left, View right)
    {
        var row = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
        row.Add(left);
        row.Add(right, 1);
        return row;
    }

    static Entry Input(object? value, bool numeric = false) => new()
    {
        Text = value?.ToString() ?? "", TextColor = Colors.White, BackgroundColor = Blue,
        Keyboard = numeric ? Keyboard.Numeric : Keyboard.Default,
        IsSpellCheckEnabled = false, IsTextPredictionEnabled = false
    };

    static View Field(string caption, Entry input) => new VerticalStackLayout
    {
        Spacing = 3, Children = { Text(caption, 13), input }
    };

    static bool CanDecode(byte[] bytes)
    {
#if ANDROID
        using var options = new Android.Graphics.BitmapFactory.Options { InSampleSize = 4 };
        using var bitmap = Android.Graphics.BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length, options);
        return bitmap != null;
#elif IOS
        using var data = Foundation.NSData.FromArray(bytes);
        using var image = UIKit.UIImage.LoadFromData(data);
        return image != null;
#else
        return false;
#endif
    }

    async Task Settings()
    {
        if (Navigation.ModalStack.Count != 0) return;
        var draft = Profile.Parse(profile.Json());
        var page = new ContentPage { BackgroundColor = Navy, SafeAreaEdges = SafeAreaEdges.All };
        var fields = new VerticalStackLayout { Spacing = 10, Padding = 14 };
        var feedback = Text("", 14);
        feedback.IsVisible = false;
        var results = new VerticalStackLayout { Spacing = 4 };
        var lifetime = new CancellationTokenSource();
        page.Disappearing += (_, _) => lifetime.Cancel();
        page.Appearing += (_, _) =>
        {
            if (lifetime.IsCancellationRequested) lifetime = new CancellationTokenSource();
        };
        bool busy = false;
        void Notify(string message, bool error = false)
        {
            feedback.Text = message;
            feedback.TextColor = error ? Colors.LightSalmon : Colors.LightCyan;
            feedback.IsVisible = message.Length > 0;
        }
        async Task Guard(Func<Task> work)
        {
            if (busy) return;
            busy = true;
            Notify("");
            try { await work(); }
            catch (Exception e)
            {
                if (!lifetime.IsCancellationRequested)
                    Notify(e is OperationCanceledException ? "Zeitüberschreitung" : e.Message, true);
            }
            finally { busy = false; }
        }

        var host = Input(draft.Host);
        var http = Input(draft.HttpPort, true);
        var tcp = Input(draft.TcpPort, true);
        var wait = Input(draft.Timeout, true);
        var jpeg = Input(draft.Snapshot);
        var on = Input(draft.On, true);
        var off = Input(draft.Off, true);
        var scenes = new VerticalStackLayout { Spacing = 8 };
        var sort = new Switch { OnColor = Colors.Teal };
        var hint = Text("Griff gedrückt halten und auf das gewünschte Preset ziehen.", 13);
        hint.IsVisible = false;

        void Draw()
        {
            scenes.Clear();
            hint.IsVisible = sort.IsToggled;
            for (int i = 0; i < draft.Scenes.Count; i++)
                scenes.Add(PresetCard(draft.Scenes, i, sort.IsToggled, Draw));
        }
        sort.Toggled += (_, _) => Draw();
        Draw();

        async Task Import()
        {
            var code = await QrPage.Scan(page);
            if (code == null || lifetime.IsCancellationRequested) return;
            draft = Profile.Receive(code.Trim());
            host.Text = draft.Host;
            http.Text = draft.HttpPort.ToString();
            tcp.Text = draft.TcpPort.ToString();
            wait.Text = draft.Timeout.ToString();
            jpeg.Text = draft.Snapshot;
            on.Text = draft.On?.ToString() ?? "";
            off.Text = draft.Off?.ToString() ?? "";
            sort.IsToggled = false;
            Draw();
            results.Clear();
            Notify("QR-Code gelesen. Angaben prüfen und speichern.");
        }

        async Task Search()
        {
            results.Clear();
            Notify("Suche im lokalen Netzwerk …");
            var token = lifetime.Token;
            var found = await Task.Run(() => CameraSearch.Find(token));
            if (token.IsCancellationRequested) return;
            Notify(found.Length == 0 ? "Keine Kamera gefunden. IP manuell eingeben." : "Kamera auswählen");
            foreach (var address in found)
                results.Add(Key(address, () =>
                {
                    host.Text = address;
                    results.Clear();
                    Notify("IP übernommen");
                }));
        }

        static int Number(Entry input, string label, int min, int max)
        {
            if (int.TryParse(input.Text, out int n) && n >= min && n <= max) return n;
            throw new InvalidDataException($"{label} muss zwischen {min} und {max} liegen.");
        }

        Profile Connection() => new()
        {
            Host = host.Text.Trim(),
            HttpPort = Number(http, "HTTP-Port", 1, 65535),
            TcpPort = Number(tcp, "TCP-Port", 1, 65535),
            Timeout = Number(wait, "Timeout", 1, 30)
        };

        async Task Test()
        {
            var p = Connection();
            Notify("Prüfe Verbindung …");
            await CameraService.Test(p, lifetime.Token);
            Notify($"HTTP-Port erreichbar · {p.Host}:{p.HttpPort}");
        }

        var sample = new Image { HeightRequest = 160, Aspect = Aspect.AspectFit, IsVisible = false };
        CancellationTokenSource? lookup = null;
        var detect = Key("Vorschau automatisch erkennen");
        foreach (var input in new[] { host, http, wait, jpeg })
            input.TextChanged += (_, _) =>
            {
                lookup?.Cancel();
                sample.IsVisible = false;
                sample.Source = null;
                Notify("");
            };

        async Task ShowPreview(bool automatic)
        {
            var p = Connection();
            using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            lookup = request;
            sample.IsVisible = false;
            detect.Text = "Suche stoppen";
            try
            {
                byte[] bytes;
                if (automatic)
                {
                    Notify("Suche JPEG-Vorschau …");
                    var result = await camera.FindPreview(p, CanDecode, request.Token);
                    if (request.IsCancellationRequested) return;
                    if (result == null)
                    {
                        Notify("Keine Vorschau gefunden. JPEG-Pfad manuell eingeben oder leer lassen.", true);
                        return;
                    }
                    lookup = null;
                    jpeg.Text = result.Value.Path;
                    bytes = result.Value.Image;
                }
                else
                {
                    p.Snapshot = jpeg.Text.Trim();
                    Notify("Prüfe JPEG-Pfad …");
                    bytes = await camera.Preview(p, request.Token);
                    if (request.IsCancellationRequested) return;
                    if (!CanDecode(bytes)) throw new InvalidDataException("JPEG konnte nicht geöffnet werden.");
                }
                sample.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
                sample.IsVisible = true;
                Notify("Vorschau verfügbar. Mit „Speichern“ übernehmen.");
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            finally
            {
                lookup = null;
                detect.Text = "Vorschau automatisch erkennen";
            }
        }
        detect.Clicked += async (_, _) =>
        {
            if (lookup != null) { lookup.Cancel(); Notify(""); }
            else await Guard(() => ShowPreview(true));
        };

        async Task Save()
        {
            var p = Connection();
            p.Speed = draft.Speed;
            p.Scenes = draft.Scenes;
            p.Snapshot = jpeg.Text.Trim();
            p.On = string.IsNullOrWhiteSpace(on.Text) ? null : Number(on, "Start-Preset", 0, 9);
            p.Off = string.IsNullOrWhiteSpace(off.Text) ? null : Number(off, "Park-Preset", 0, 9);
            p.Validate();
            Storage.Write(path, p.Json());
            camera.CancelPower();
            generation++;
            profile = p;
            status.Text = "Bereit";
            link.Text = "○ Prüfe Verbindung";
            active = pending = null;
            Home();
            await Navigation.PopModalAsync();
            _ = Probe();
        }

        fields.Add(Text("Verbindung", 22));
        fields.Add(Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Row(Key("Kamera suchen", async () => await Guard(Search)), Key("QR scannen", async () => await Guard(Import))),
                results, Field("IP-Adresse oder Host", host),
                Row(Field("HTTP-Port", http), Field("TCP-Port", tcp), Field("Timeout (s)", wait)),
                Key("Verbindung testen", async () => await Guard(Test))
            }
        }));
        fields.Add(Text("Kameravorschau (optional)", 22));
        fields.Add(Card(new VerticalStackLayout
        {
            Spacing = 8, Children =
            {
                detect, Field("JPEG-Pfad", jpeg),
                Key("Pfad testen", async () => await Guard(() => ShowPreview(false))),
                sample, Text("Pfad leer lassen, um „Bild“ auszublenden.", 13)
            }
        }));
        fields.Add(Text("Presets", 22));
        fields.Add(Card(new VerticalStackLayout
        {
            Spacing = 5, Children =
            {
                Row(Field("Start-Preset", on), Field("Park-Preset", off)),
                Text("0–9 oder leer lassen zum Deaktivieren", 13)
            }
        }));
        fields.Add(WithTrailing(Text("Sortieren"), sort));
        fields.Add(hint);
        fields.Add(scenes);

        var layout = new Grid { RowDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
        layout.Add(new ScrollView { Content = fields });
        var save = Key("Speichern", async () => await Guard(Save));
        save.BackgroundColor = Color.FromArgb("#08796D");
        layout.Add(new VerticalStackLayout
        {
            Padding = new Thickness(14, 6, 14, 10), Spacing = 6,
            Children = { feedback, Row(Key("Abbrechen", async () => await Navigation.PopModalAsync()), save) }
        }, 0, 1);
        page.Content = layout;
        await Navigation.PushModalAsync(page);
    }

    static Border PresetCard(List<Scene> items, int index, bool sorting, Action redraw)
    {
        var scene = items[index];
        var caption = Text($"Taste {scene.Number}", 16);
        caption.FontAttributes = FontAttributes.Bold;
        if (sorting)
        {
            var grip = Text("☰", 24);
            grip.WidthRequest = 48;
            grip.HeightRequest = 48;
            grip.HorizontalTextAlignment = TextAlignment.Center;
            SemanticProperties.SetDescription(grip, $"Taste {scene.Number} verschieben");
            var drag = new DragGestureRecognizer();
            drag.DragStarting += (_, e) =>
            {
                e.Data.Properties["list"] = items;
                e.Data.Properties["index"] = index;
                e.Data.Text = scene.Name;
            };
            grip.GestureRecognizers.Add(drag);
            var name = Text(scene.Name, 14);
            name.MaxLines = 1;
            var details = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { caption, name } };
            details.Opacity = scene.Visible ? 1 : 0.5;
            var target = Card(WithTrailing(details, grip));
            target.Padding = new Thickness(12, 3);
            var drop = new DropGestureRecognizer { AllowDrop = true };
            drop.DragOver += (_, e) =>
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                target.BackgroundColor = Blue;
            };
            drop.DragLeave += (_, _) => target.BackgroundColor = Panel;
            drop.Drop += (_, e) =>
            {
                target.BackgroundColor = Panel;
                if (!e.Data.Properties.TryGetValue("list", out var list) || !ReferenceEquals(list, items)
                    || !e.Data.Properties.TryGetValue("index", out var source) || source is not int from
                    || from == index || from < 0 || from >= items.Count) return;
                var moved = items[from];
                items.RemoveAt(from);
                items.Insert(index, moved);
                target.Dispatcher.Dispatch(redraw);
            };
            target.GestureRecognizers.Add(drop);
            return target;
        }

        var title = Input(scene.Name);
        var icon = IconButton(scene.Icon);
        icon.WidthRequest = 82;
        var visible = new Switch { IsToggled = scene.Visible, OnColor = Colors.Teal };
        var state = Text("", 14);
        var gallery = new Grid { ColumnSpacing = 6, RowSpacing = 6, IsVisible = false };
        var editor = WithTrailing(title, icon);
        void SetVisibility(bool show)
        {
            state.Text = show ? "Sichtbar" : "Ausgeblendet";
            editor.IsEnabled = show;
            caption.Opacity = editor.Opacity = show ? 1 : 0.45;
            if (!show) gallery.IsVisible = false;
        }
        SetVisibility(scene.Visible);
        visible.Toggled += (_, e) =>
        {
            items[index] = items[index] with { Visible = e.Value };
            SetVisibility(e.Value);
        };
        title.TextChanged += (_, e) => items[index] = items[index] with { Name = e.NewTextValue ?? "" };
        icon.Clicked += (_, _) =>
        {
            if (gallery.Count == 0)
                FillGallery(gallery, choice =>
                {
                    items[index] = items[index] with { Icon = choice };
                    icon.Source = SceneIcon(choice);
                    SemanticProperties.SetDescription(icon, choice);
                    gallery.IsVisible = false;
                });
            gallery.IsVisible = !gallery.IsVisible;
        };
        var toggle = new HorizontalStackLayout { Spacing = 6, Children = { state, visible } };
        return Card(new VerticalStackLayout { Spacing = 6, Children = { WithTrailing(caption, toggle), editor, gallery } });
    }
}
