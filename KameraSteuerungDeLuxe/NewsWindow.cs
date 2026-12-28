using KameraControl.Core;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace KameraSteuerungDeLuxe;

public sealed class NewsWindow : Window
{
    readonly CheckBox hide = new()
    {
        Content = "Nicht mehr anzeigen", Foreground = Brushes.White,
        VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
    };

    public NewsWindow(News news, Action<bool> remember)
    {
        Title = "Neuigkeiten · Kamerasteuerung DeLuxe";
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 560;
        Height = 520;
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
        MinWidth = 350;
        MinHeight = 220;
        Background = new SolidColorBrush(Color.FromRgb(16, 47, 65));
        FontSize = 15;

        var layout = new DockPanel { Margin = new Thickness(22) };
        var actions = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        var close = new Button { Content = "Schließen", Width = 110, Height = 34, IsDefault = true };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        actions.Children.Add(close);
        actions.Children.Add(hide);
        DockPanel.SetDock(actions, Dock.Bottom);
        layout.Children.Add(actions);

        var body = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        body.Children.Add(new TextBlock { Text = "Neuigkeiten  ·  " + news.DisplayDate, Foreground = Brushes.LightBlue });
        foreach (var line in news.Lines)
        {
            var block = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White,
                FontSize = line.Level switch { 0 => 15, 1 => 25, 2 => 20, _ => 17 },
                FontWeight = line.Level == 0 ? FontWeights.Normal : FontWeights.SemiBold,
                Margin = new Thickness(0, line.Level == 0 ? 10 : 18, 0, 0)
            };
            foreach (var part in line.Parts)
            {
                var run = new Run(part.Text);
                if (part.Link is not { } uri) { block.Inlines.Add(run); continue; }
                var link = new Hyperlink(run) { Foreground = Brushes.LightSkyBlue, ToolTip = uri.AbsoluteUri };
                link.Click += (_, _) =>
                {
                    try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
                    catch (Exception ex) { Debug.WriteLine(ex.Message); }
                };
                block.Inlines.Add(link);
            }
            body.Children.Add(block);
        }
        layout.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = layout;
        ContentRendered += (_, _) => remember(hide.IsChecked == true);
        hide.Checked += (_, _) => remember(true);
        hide.Unchecked += (_, _) => remember(false);
    }
}
