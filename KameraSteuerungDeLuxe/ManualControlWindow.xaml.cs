using KameraSteuerungDeLuxe.Core;
using System.Windows;
using System.Windows.Input;

namespace KameraSteuerungDeLuxe
{
    /// <summary>
    /// Interaktionslogik für ManualControlWindow.xaml
    /// </summary>
    public partial class ManualControlWindow : Window
    {
        private AppSettings _settings;

        public ManualControlWindow(AppSettings settings)
        {
            _settings = settings;
            InitializeComponent();
            Loaded += (_, _) => App.EnsureVisible(this);
            Deactivated += async (_, _) => await Stop();
            LostMouseCapture += async (_, e) => { if (e.OriginalSource is System.Windows.Controls.Button) await Stop(); };
            SpeedSlider.Value = _settings.Speed;
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _ = Stop();
            _settings.OpenManualWindowPositionLeft = this.Left;
            _settings.OpenManualWindowPositionTop = this.Top;
            AppSettingsManager.Save(_settings);
        }

        private async void Store(object sender, RoutedEventArgs e)
        {
            await Stop();
            var input = Microsoft.VisualBasic.Interaction.InputBox("Preset 0–9", "Position speichern");
            if (int.TryParse(input, out int n) && n is >= 0 and <= 9 && MessageBox.Show($"Preset {n} überschreiben?", "Speichern", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { await MainViewModel.Camera.Preset(_settings.Profile(), n, true); }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        private bool moving;
        private async Task Stop()
        {
            if (!moving) return;
            moving = false;
            try { await MainViewModel.Camera.Stop(); }
            catch (Exception ex) { moving = true; MessageBox.Show("Stopp fehlgeschlagen: " + ex.Message); }
        }
        private async Task Move(string command)
        {
            moving = true;
            try { await MainViewModel.Camera.Move(_settings.Profile(), command); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        private async void ButtonUp_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("up");
        private async void ButtonLeft_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("left");
        private async void ButtonRight_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("right");
        private async void ButtonDown_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("down");
        private async void ButtonZoomIn_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("zoomin");
        private async void ButtonZoomOut_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => await Move("zoomout");
        private async void ButtonAll_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => await Stop();
        private async void ButtonZoom_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => await Stop();

        private void SymbolFastLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            SpeedSlider.Value += 1;
        }

        private void SymbolSlowLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            SpeedSlider.Value -= 1;
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            var newValue = (int)SpeedSlider.Value;
            if (IsLoaded && newValue != _settings.Speed)
            {
                _settings.Speed = (int)SpeedSlider.Value;
                AppSettingsManager.Save(_settings);
            }
        }
    }
}
