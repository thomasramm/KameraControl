namespace KameraControl.Mobile;

public sealed partial class RemotePage
{
    static readonly string[] Icons =
    [
        "Bühne 01", "Bühne 02", "Bühne 03", "Bühne 04",
        "2 Personen 01", "2 Personen 02", "2 Personen 03", "2 Personen 04",
        "Redner 01", "Redner 02", "Redner 03", "Redner 04", "Redner 05",
        "Redner Leser 01", "Redner Leser 02",
        "Stil B 01", "Stil B 02", "Stil B 03", "Stil B 04", "Stil B 05", "Stil B 06",
        "Tisch 01", "Tisch 02", "Tisch 03", "Tisch 04",
        "Kamera An", "Kamera Aus", "Manuell"
    ];

    static string SceneIcon(string name)
    {
        if (name == "Leser 01") name = "Redner Leser 01";
        if (!Icons.Contains(name)) name = "Redner 01";
        return "scene_" + name.ToLowerInvariant().Replace("ü", "ue").Replace(' ', '_') + ".png";
    }

    static ImageButton IconButton(string name)
    {
        var button = new ImageButton
        {
            Source = SceneIcon(name), HeightRequest = 64, BackgroundColor = Blue,
            CornerRadius = 10, Padding = 5, Aspect = Aspect.AspectFit
        };
        SemanticProperties.SetDescription(button, name);
        return button;
    }

    static void FillGallery(Grid grid, Action<string> select)
    {
        const int columns = 4;
        for (int i = 0; i < columns; i++) grid.ColumnDefinitions.Add(new(GridLength.Star));
        for (int i = 0; i < Icons.Length; i++)
        {
            if (i % columns == 0) grid.RowDefinitions.Add(new(GridLength.Auto));
            var name = Icons[i];
            var option = IconButton(name);
            option.Clicked += (_, _) => select(name);
            grid.Add(option, i % columns, i / columns);
        }
    }
}
