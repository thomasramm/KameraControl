using KameraSteuerungDeLuxe.Core;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace KameraSteuerungDeLuxe
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public AppSettings _settings;
        public MainViewModel _model;

        public MainWindow(AppSettings settings)
        {
            _settings = settings;

            InitializeComponent();
            _model = new MainViewModel(settings);
            DataContext = _model;
            PreviewKeyDown += Shortcuts;
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            timer.Tick += async (_, _) => await Probe();
            IsVisibleChanged += async (_, _) =>
            {
                if (!IsVisible) { timer.Stop(); return; }
                timer.Start();
                await Probe();
            };
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            _model.Settings.OpenPositionX = this.Left;
            _model.Settings.OpenPositionY = this.Top;
        }

        private bool checking;
        private async Task Probe()
        {
            if (checking) return;
            checking = true;
            var p = _settings.Profile();
            try
            {
                await KameraControl.Core.CameraService.Test(p);
                LinkStatus.Text = "● HTTP-Port erreichbar · " + p.Host;
            }
            catch { LinkStatus.Text = "○ Nicht erreichbar · " + p.Host; }
            finally { checking = false; }
        }

        public void Refresh()
        {
            _model.Refresh();
            _ = Probe();
        }
    }
}
