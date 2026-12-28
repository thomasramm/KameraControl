using Hardcodet.Wpf.TaskbarNotification;
using KameraSteuerungDeLuxe.Core;
using System.ComponentModel;
using System.Windows;

namespace KameraSteuerungDeLuxe
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private TaskbarIcon? _trayIcon;
        private MainWindow? mainWindow = null;
        private AppSettings _settings = null!;
        private Mutex? instance;

        private async void Application_Startup(object sender, StartupEventArgs e)
        {
            instance = new Mutex(false, @"Local\KameraControl.Desktop", out var first);
            if (!first) { Shutdown(); return; }
            _settings = AppSettingsManager.Load();
            _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
            _trayIcon.TrayLeftMouseUp += TrayIcon_TrayLeftMouseUp;

            if (_settings.FirstStart)
            {
                new FirstStartWindow().ShowDialog();
                _settings.FirstStart = false;
                AppSettingsManager.Save(_settings, true);
            }

            if (_settings.OpenOnStart)
            {
                MainWindowShow();
            }

            var news = await KameraControl.Core.News.FetchAsync();
            if (exiting || Dispatcher.HasShutdownStarted || news == null ||
                !news.ShouldShow(_settings.LastReadNewsDate, _settings.HideReadNews)) return;

            var window = new NewsWindow(news, hidden =>
            {
                if (_settings.LastReadNewsDate == news.Key && _settings.HideReadNews == hidden) return;
                _settings.LastReadNewsDate = news.Key;
                _settings.HideReadNews = hidden;
                AppSettingsManager.Save(_settings);
            });
            window.Show();
        }

        private void TrayIcon_TrayLeftMouseUp(object? sender, RoutedEventArgs e)
        {
            MainWindowShow();
        }

        private bool exiting;
        private async void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            e.Cancel = true;
            if (exiting) return;
            exiting = true;
            await Task.Yield();
            MainViewModel.Camera.CancelPower();
            try { await MainViewModel.Camera.Stop(); }
            catch (Exception ex) { MessageBox.Show("Kamerastopp fehlgeschlagen: " + ex.Message); }
            if (mainWindow != null)
            {
                _settings.OpenPositionX = mainWindow.Left;
                _settings.OpenPositionY = mainWindow.Top;
                mainWindow.Closing -= MainWindow_Closing;
                mainWindow = null;
            }

            _trayIcon?.Dispose();
            AppSettingsManager.Save(_settings);
            Shutdown(); // Beendet die gesamte App
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _trayIcon?.Dispose();
            instance?.Dispose();
            base.OnExit(e);
        }

        private void MenuItem_ToggleWindow_Click(object sender, RoutedEventArgs e)
        {
            if (mainWindow == null)
            {
                MainWindowShow();
            }
            else
            {
                if (mainWindow.Visibility == Visibility.Visible)
                    mainWindow.Hide();
                else
                    mainWindow.Show();
            }
        }

        private void MenuItem_Settings_Click(object sender, RoutedEventArgs e)
        {
            // Beispiel: ein Settings-Fenster öffnen
            var settingsWindow = new SettingsWindow(_settings);
            var result = settingsWindow.ShowDialog();
            if (result == true)
                mainWindow?.Refresh();
        }

        private void MenuItem_Exit_Click(object sender, RoutedEventArgs e)
        {
            if (mainWindow != null) mainWindow.Close();
            else Shutdown();
        }

        private void MainWindowShow()
        {
            if (mainWindow == null || !mainWindow.IsVisible)
            {
                if (mainWindow == null)
                {
                    mainWindow = new MainWindow(_settings);
                    MainWindow = mainWindow;
                    mainWindow.Loaded += (_, _) => EnsureVisible(mainWindow);
                    mainWindow.Closing += MainWindow_Closing;

                    mainWindow.Left = _settings.OpenPositionX;
                    mainWindow.Top = _settings.OpenPositionY;
                }

                mainWindow.Show();
                mainWindow.Activate();
            }
            else
            {
                mainWindow.Hide();
            }
        }
    }
}
