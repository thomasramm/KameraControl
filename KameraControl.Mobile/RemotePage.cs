using KameraControl.Core;

namespace KameraControl.Mobile;

public sealed partial class RemotePage : ContentPage
{
    static readonly Color Blue = Color.FromArgb("#226084"), Navy = Color.FromArgb("#102f41");
    readonly CameraService camera = new();
    readonly Label status = Text("Kamera einrichten", 14);
    readonly Label link = Text("○ Nicht geprüft", 13);
    readonly Grid body = new();
    readonly Grid root = new()
    {
        Padding = 12,
        RowSpacing = 8,
        RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }
    };

    readonly string path = Path.Combine(FileSystem.AppDataDirectory, "camera.json");
    Profile profile = new();
    int generation;
    int? active, pending;
    int mode;
    CancellationTokenSource? preview;
    Button? pressed;
    int motionId;
    readonly Dictionary<Border, int> tiles = new();

    static Label Text(string value, int size = 16) => new() { Text = value, TextColor = Colors.White, FontSize = size, VerticalTextAlignment = TextAlignment.Center };
    static Button Key(string title, Action? action = null)
    {
        var b = new Button
        {
            Text = title,
            BackgroundColor = Blue,
            TextColor = Colors.White,
            CornerRadius = 12,
            FontSize = 16,
            Padding = 6,
            MinimumHeightRequest = 48
        };
        if (action != null) b.Clicked += (_, _) => action();
        return b;
    }

    static Grid Row(params View[] views)
    {
        var g = new Grid { ColumnSpacing = 6 };
        foreach (var v in views)
        {
            if (v.Parent is Grid previous) previous.Remove(v);
            g.ColumnDefinitions.Add(new(GridLength.Star));
            g.Add(v, g.ColumnDefinitions.Count - 1);
        }
        return g;
    }

    public RemotePage()
    {
        status.MaxLines = 3;
        BackgroundColor = Navy;
        SafeAreaEdges = SafeAreaEdges.All;
        try
        {
            // Read only the last active configuration from versions with multiple profiles.
            var legacy = Path.Combine(FileSystem.AppDataDirectory, "profiles",
                Path.GetFileName(Preferences.Get("camera", "Standard.json")));
            var source = File.Exists(path) ? path : legacy;
            if (File.Exists(source))
            {
                profile = Profile.Parse(File.ReadAllText(source));
                if (source != path) Storage.Write(path, profile.Json());
                status.Text = "Bereit";
            }
        }
        catch (Exception e) { status.Text = e.Message; }
        Content = root;
        SizeChanged += (_, _) => ArrangeScenes();
        Home();
        Loaded += Startup;
    }

    bool checking;
    public async Task Probe()
    {
        if (checking || !File.Exists(path)) return;
        checking = true;
        var current = profile;
        try
        {
            await CameraService.Test(current);
            if (profile == current) link.Text = "● HTTP-Port erreichbar · " + current.Host;
        }
        catch { if (profile == current) link.Text = "○ Nicht erreichbar · " + current.Host; }
        finally { checking = false; }
    }

    void Screen(int page, View header, View footer)
    {
        preview?.Cancel();
        mode = page;

        root.Clear();
        body.Clear();
        tiles.Clear();
        root.Add(header);
        root.Add(link, 0, 1);
        root.Add(body, 0, 2);
        root.Add(footer, 0, 3);
    }

    void Home()
    {
        Screen(0, Row(status), HomeActions());
        LayoutScenes();
        ScheduleNews();
    }

    VerticalStackLayout HomeActions()
    {
        Grid ActionTile(string title, string source, Action action, bool large = false)
        {
            var button = Key("", action);
            button.Padding = 0;
            button.MinimumWidthRequest = 0;
            SemanticProperties.SetDescription(button, title);
            var caption = Text(title, large ? 17 : 12);
            if (large) caption.FontAttributes = FontAttributes.Bold;
            caption.HorizontalTextAlignment = TextAlignment.Center;
            caption.LineBreakMode = LineBreakMode.WordWrap;
            var content = new VerticalStackLayout
            {
                InputTransparent = true, Padding = new Thickness(1, 7), Spacing = 3,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Image { Source = source, HeightRequest = large ? 38 : 28, Aspect = Aspect.AspectFit },
                    caption
                }
            };
            return new Grid { Children = { button, content } };
        }
        var actions = new List<View> { ActionTile("Manuell", "scene_manuell.png", Manual) };
        if (!string.IsNullOrWhiteSpace(profile.Snapshot))
            actions.Add(ActionTile("Bild", "preview.png", Live));
        actions.Add(ActionTile("Einstellungen", "einstellungen_weiss_128.png", async () => await Settings()));
        return new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Row(ActionTile("Kamera AN", "power_on.png", () => Power(true), large: true),
                    ActionTile("Kamera AUS", "power_off.png", () => Power(false), large: true)),
                Row(actions.ToArray())
            }
        };
    }

    void LayoutScenes()
    {
        sceneGrid = null;
        var list = profile.Scenes.Where(s => s.Visible).ToList();
        if (list.Count == 0)
        {
            body.Clear();
            body.Add(Text("Keine Szene sichtbar. Unter Einstellungen die gewünschten Szenen aktivieren."));
            return;
        }
        sceneGrid = new Grid { ColumnSpacing = 6, RowSpacing = 6 };
        tiles.Clear();

        foreach (var scene in list)
        {
            var picture = new Image { Aspect = Aspect.AspectFit };
            picture.Source = SceneIcon(scene.Icon);
            var label = Text(scene.Name);
            label.HorizontalTextAlignment = TextAlignment.Center;
            label.MaxLines = 1;
            var tile = new Grid { Padding = 4, InputTransparent = true,
                RowDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
            tile.Add(picture);
            tile.Add(label, 0, 1);
            var b = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = tile
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Recall(scene);
            b.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(b, scene.Name);
            tiles.Add(b, scene.Number);
            sceneGrid.Add(b);

        }
        Paint();
        body.Clear();
        ArrangeScenes();
        body.Add(sceneGrid);
    }

    Grid? sceneGrid;

    // Keep the tiles attached while Android measures the page or closes a modal.
    void ArrangeScenes()
    {
        if (mode != 0 || sceneGrid == null || sceneGrid.Count == 0) return;
        var count = sceneGrid.Count;
        var cols = Math.Min(count, Width > Height ? 5 : Width >= 600 ? 3 : 2);
        if (sceneGrid.ColumnDefinitions.Count == cols) return;
        sceneGrid.ColumnDefinitions.Clear();
        sceneGrid.RowDefinitions.Clear();
        for (int col = 0; col < cols; col++) sceneGrid.ColumnDefinitions.Add(new(GridLength.Star));
        for (int row = 0; row < (count + cols - 1) / cols; row++) sceneGrid.RowDefinitions.Add(new(GridLength.Star));
        for (int i = 0; i < count; i++)
        {
            sceneGrid.SetColumn(sceneGrid[i], i % cols);
            sceneGrid.SetRow(sceneGrid[i], i / cols);
        }
    }

    void Paint()
    {
        foreach (var (button, n) in tiles)
            button.BackgroundColor = n == pending ? Colors.DarkOrange : n == active ? Color.FromArgb("#c94453") : Blue;
    }

    async Task Execute(Func<Task> work, string result, int? scene = null)
    {
        var id = ++generation;
        pending = scene;
        Paint();
        status.Text = "Sende …";
        try
        {
            await work();
            if (id != generation) return;
            active = scene;
            status.Text = result;
        }
        catch (Exception e) { if (id == generation) status.Text = "⚠ " + (e is OperationCanceledException ? "Zeitüberschreitung" : e.Message); }
        finally { if (id == generation) { pending = null; Paint(); } }
    }

    async void Recall(Scene scene) => await Execute(() => camera.Preset(profile, scene.Number), "Gesendet · " + scene.Name, scene.Number);
    async void Power(bool on)
    {
        if (!on && !await DisplayAlertAsync("Ausschalten?", profile.Host, "Ausschalten", "Abbrechen")) return;
        await Execute(() => camera.Power(profile, on), on ? "Ein gesendet" : "Aus gesendet", on ? profile.On : null);
    }

    public async Task Suspend()
    {
        if (mode == 1) await Halt();
        if (mode == 2) Home();
    }

    public async Task Halt()
    {
        motionId++;
        pressed = null;
        camera.CancelPower();
        preview?.Cancel();
        await Execute(camera.Stop, "Gestoppt");
    }

    Button Move(string title, string command)
    {
        var b = Key(title, () => { });
        b.FontSize = 24;
        b.Pressed += async (_, _) =>
        {
            var id = ++motionId;
            pressed = b;
            await Execute(() => camera.Move(profile, command), "Bewegung");
            await Task.Delay(10000);
            if (id == motionId && pressed == b) await Halt();
        };
        b.Released += async (_, _) => { if (pressed == b) await Halt(); };
        var pointer = new PointerGestureRecognizer();
        pointer.PointerExited += async (_, _) => { if (pressed == b) await Halt(); };
        b.GestureRecognizers.Add(pointer);
        return b;
    }

    void Manual()
    {
        Screen(1, Row(Key("‹ Szenen", async () => { await Halt(); Home(); }), status),
            Row(Key("Speichern", SavePosition), Key("STOPP", async () => await Halt())));
        var slider = new Slider { Maximum = 9, Minimum = 1, Value = profile.Speed };
        var speed = Text("Geschwindigkeit · " + profile.Speed);
        slider.ValueChanged += (_, e) => { profile.Speed = (int)Math.Round(e.NewValue); speed.Text = "Geschwindigkeit · " + profile.Speed; };
        body.Add(new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children ={
            Row(Move("Zoom −","zoomout"),Move("▲","up"),Move("Zoom +","zoomin")),
            Row(Move("◀","left"),Move("▼","down"),Move("▶","right")),speed,slider }
            }
        });
    }

    async void SavePosition()
    {
        await Halt();
        string value = await DisplayPromptAsync("Position speichern", "Preset 0–9", keyboard: Keyboard.Numeric);
        if (int.TryParse(value, out int n) && n is >= 0 and <= 9 && await DisplayAlertAsync("Überschreiben?", "Preset " + n, "Speichern", "Abbrechen"))
            await Execute(() => camera.Preset(profile, n, true), "Speicherbefehl gesendet");
    }

    async void Live()
    {
        Screen(2, Row(Key("‹ Szenen", Home), status), Text("JPEG-Vorschau · 2 Bilder/s maximal", 14));
        var image = new Image();
        body.Add(image);
        using var cts = preview = new();
        try
        {
            while (!cts.IsCancellationRequested)
            {
                var bytes = await camera.Preview(profile, cts.Token);
                image.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
                await Task.Delay(500, cts.Token);
            }
        }
        catch (Exception e) { if (!cts.IsCancellationRequested) status.Text = e.Message; }
        finally { if (preview == cts) preview = null; }
    }

    protected override bool OnBackButtonPressed()
    {
        if (mode == 0) return base.OnBackButtonPressed();
        _ = Halt();
        Home();
        return true;
    }
}
