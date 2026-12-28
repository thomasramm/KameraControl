using KameraSteuerungDeLuxe.Core;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using KameraControl.Core;

namespace KameraSteuerungDeLuxe
{
    public class MainViewModel : INotifyPropertyChanged
    {
        internal static CameraService Camera { get; } = new();
        private int version;
        private string status = string.Empty;
        public string Status { get => status; set { status = value; OnPropertyChanged(); } }
        private ManualControlWindow? _manualWindow;

        public event PropertyChangedEventHandler? PropertyChanged;

        public AppSettings Settings { get; set; }

        public ObservableCollection<DisplayButton> Buttons => Settings.DisplayButtons;

        public RelayCommand ButtonClickCommand { get; }

        public RelayCommand ButtonPowerOffCommand { get; }

        public RelayCommand ButtonPowerOnCommand { get; }

        public RelayCommand ButtonManualMoveCommand { get; }

        public RelayCommand ButtonProgramHideCommand { get; set; }

        public RelayCommand ButtonSettingsShowCommand { get; set; }

        public RelayCommand ButtonProgramExitCommand { get; set; }

        public MainViewModel(AppSettings settings)
        {
            Settings = settings;
            ButtonClickCommand = new RelayCommand(OnButtonClicked);
            ButtonPowerOffCommand = new RelayCommand(PowerOff);
            ButtonPowerOnCommand = new RelayCommand(PowerOn);
            ButtonManualMoveCommand = new RelayCommand(ShowManualMoveWindow);
            ButtonProgramHideCommand = new RelayCommand(HideProgramWindow);
            ButtonSettingsShowCommand = new RelayCommand(SettingsShow);
            ButtonProgramExitCommand = new RelayCommand(ExitProgram);
        }

        private void ExitProgram(object? obj)
        {
            Application.Current.MainWindow.Close();
        }

        private void SettingsShow(object? obj)
        {
            // ein Settings-Fenster öffnen
            var settingsWindow = new SettingsWindow(Settings);
            var result = settingsWindow.ShowDialog();
            if (result == true)
                Refresh();
        }

        public void Refresh()
        {
            version++;
            Camera.CancelPower();
            Status = string.Empty;
            OnPropertyChanged(nameof(ManualControlButtonIsEnabled));
            OnPropertyChanged(nameof(ShowSystemButtons));
        }

        private void HideProgramWindow(object? obj)
        {
            Application.Current.MainWindow?.Hide();
        }

        public bool ManualControlButtonIsEnabled
        {
            get
            {
                return Settings.ShowManualControlWindow;
            }
            set
            {
                OnPropertyChanged();
            }
        }

        public bool ShowSystemButtons
        {
            get
            {
                return Settings.ShowSystemButtons;
            }
            set
            {
                OnPropertyChanged();
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private void MarkActivePreset(string preset)
        {
            foreach (DisplayButton b in Buttons)
            {
                b.Aktiv = b.Preset == preset;
            }
        }

        public async Task Send(Func<Task> action, string label, string preset = "", bool hide = false)
        {
            var id = ++version;
            Status = "Sende …";
            foreach (var b in Buttons) b.Pending = b.Preset == preset;
            try
            {
                await action();
                if (id != version) return;
                MarkActivePreset(preset);
                Status = "Gesendet · " + label;
                foreach (var b in Buttons) b.Pending = false;
                if (hide && Settings.HideWindowOnClick)
                {
                    await Task.Delay(2000);
                    if (id == version) Application.Current.MainWindow?.Hide();
                }
            }
            catch (Exception e)
            {
                if (id != version) return;
                foreach (var b in Buttons) b.Pending = false;
                Status = "⚠ " + (e is OperationCanceledException ? "Zeitüberschreitung" : e.Message);
            }
        }

        private async void OnButtonClicked(object? param)
        {
            if (param is DisplayButton b)
                await Send(() => Camera.Preset(Settings.Profile(), int.Parse(b.Preset)), b.Name, b.Preset, true);
        }

        private async void PowerOff(object? param) =>
            await Send(() => Camera.Power(Settings.Profile(), false), "Aus");
        private async void PowerOn(object? param) =>
            await Send(() => Camera.Power(Settings.Profile(), true), "Ein", Settings.PresetCameraOn);

        private void ShowManualMoveWindow(object? param)
        {
            if (_manualWindow is null)
            {
                _manualWindow = new(Settings)
                {
                    Left = Settings.OpenManualWindowPositionLeft,
                    Top = Settings.OpenManualWindowPositionTop
                };
                _manualWindow.Closed += (_, _) => _manualWindow = null;
                _manualWindow.Show();
            }
            else
            {
                _manualWindow.Close();
                _manualWindow = null;
            }
        }
    }
}
