using KameraControl.Core;
using System.Diagnostics;

namespace KameraControl.Mobile;

public sealed partial class RemotePage
{
    private const string ReadKey = "LastReadNewsDate";
    private const string HideKey = "HideReadNews";
    private News? pendingNews;

    private async void Startup(object? sender, EventArgs args)
    {
        Loaded -= Startup;
        var fetch = News.FetchAsync();
        if (!File.Exists(path)) await Settings();
        var news = await fetch;
        if (news != null && news.ShouldShow(Preferences.Get(ReadKey, ""), Preferences.Get(HideKey, false)))
        {
            pendingNews = news;
            ScheduleNews();
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ScheduleNews();
    }

    // Wait until setup is dismissed and the user is back on the scene page.
    private void ScheduleNews()
    {
        if (pendingNews == null) return;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), async () =>
        {
            if (pendingNews is not { } news || !IsLoaded || mode != 0 || Navigation.ModalStack.Count != 0) return;
            pendingNews = null;
            try
            {
                var page = MakeNewsPage(news);
                await Navigation.PushModalAsync(page);
            }
            catch (Exception ex) { Debug.WriteLine(ex.Message); }
        });
    }

    private ContentPage MakeNewsPage(News news)
    {
        var page = new ContentPage { BackgroundColor = Navy, SafeAreaEdges = SafeAreaEdges.All };
        var body = new VerticalStackLayout { Spacing = 12, Padding = 18 };
        body.Add(Text("Neuigkeiten  ·  " + news.DisplayDate, 14));
        foreach (var line in news.Lines)
        {
            var label = Text("", line.Level switch { 0 => 16, 1 => 26, 2 => 21, _ => 18 });
            label.LineBreakMode = LineBreakMode.WordWrap;
            if (line.Level > 0) label.Margin = new Thickness(0, 8, 0, 0);
            var formatted = new FormattedString();
            foreach (var part in line.Parts)
            {
                var span = new Span
                {
                    Text = part.Text, FontSize = label.FontSize,
                    FontAttributes = line.Level > 0 ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = Colors.White
                };
                if (part.Link is { } uri)
                {
                    span.TextColor = Color.FromArgb("#8ADAF8");
                    span.TextDecorations = TextDecorations.Underline;
                    var tap = new TapGestureRecognizer();
                    tap.Tapped += async (_, _) =>
                    {
                        try { await Browser.Default.OpenAsync(uri, BrowserLaunchMode.External); }
                        catch (Exception ex) { Debug.WriteLine(ex.Message); }
                    };
                    span.GestureRecognizers.Add(tap);
                }
                formatted.Spans.Add(span);
            }
            label.FormattedText = formatted;
            body.Add(label);
        }

        var hide = new CheckBox { Color = Colors.LightBlue };
        var caption = Text("Nicht mehr anzeigen");
        var toggle = new TapGestureRecognizer();
        toggle.Tapped += (_, _) => hide.IsChecked = !hide.IsChecked;
        caption.GestureRecognizers.Add(toggle);
        var actions = new VerticalStackLayout { Padding = new Thickness(16, 4, 16, 12) };
        actions.Add(new HorizontalStackLayout { Children = { hide, caption } });
        var close = Key("Schließen", async () =>
        {
            if (Navigation.ModalStack.LastOrDefault() == page) await Navigation.PopModalAsync();
        });
        actions.Add(close);
        var grid = new Grid { RowDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
        grid.Add(new ScrollView { Content = body });
        grid.Add(actions, 0, 1);
        page.Content = grid;
        page.Appearing += (_, _) =>
        {
            Preferences.Set(HideKey, hide.IsChecked);
            Preferences.Set(ReadKey, news.Key);
        };
        hide.CheckedChanged += (_, e) => Preferences.Set(HideKey, e.Value);
        return page;
    }
}
