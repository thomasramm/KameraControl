using IWshRuntimeLibrary;
using KameraControl.Core;
using System.Windows;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml.Serialization;

namespace KameraSteuerungDeLuxe.Core
{
    public class AppSettings
    {
        public string LastReadNewsDate { get; set; } = "";
        public bool HideReadNews { get; set; }
        public int HttpPort { get; set; } = 80;
        public int Timeout { get; set; } = 2;
        public string Snapshot { get; set; } = "";
        public List<string> OtherProfiles { get; set; } = [];

        public Profile Profile() => new()
        {
            Host = CameraIP,
            HttpPort = HttpPort,
            TcpPort = CameraPort,
            Timeout = Timeout,
            Snapshot = Snapshot,
            Speed = Speed,
            On = int.TryParse(PresetCameraOn, out int on) ? on : null,
            Off = int.TryParse(PresetCameraOff, out int off) ? off : null,
            Scenes = DisplayButtons.Select(b => new Scene(int.Parse(b.Preset), b.Name, b.Icon, b.Aktiviert)).ToList()
        };

        public void Apply(Profile p)
        {
            p.Validate();
            CameraIP = p.Host;
            HttpPort = p.HttpPort;
            CameraPort = p.TcpPort;
            Timeout = p.Timeout;
            Snapshot = p.Snapshot;
            Speed = p.Speed;
            PresetCameraOn = p.On?.ToString() ?? "Deaktiviert";
            PresetCameraOff = p.Off?.ToString() ?? "Deaktiviert";
            DisplayButtons.Clear();
            foreach (var s in p.Scenes)
                DisplayButtons.Add(new DisplayButton
                {
                    Position = DisplayButtons.Count + 1,
                    Name = s.Name,
                    Icon = s.Icon,
                    Preset = s.Number.ToString(),
                    Aktiviert = s.Visible
                });
        }

        public AppSettings Copy()
        {
            var copy = (AppSettings)MemberwiseClone();
            copy.DisplayButtons = [];
            copy.OtherProfiles = [.. OtherProfiles];
            copy.Apply(Profile());
            return copy;
        }

        public void Commit(AppSettings draft)
        {
            Apply(draft.Profile());
            OtherProfiles = draft.OtherProfiles;
            HideWindowOnClick = draft.HideWindowOnClick;
            ShowManualControlWindow = draft.ShowManualControlWindow;
            ShowSystemButtons = draft.ShowSystemButtons;
            OpenOnStart = draft.OpenOnStart;
        }

        public bool FirstStart { get; set; } = false;

        public bool OpenOnStart { get; set; } = true;

        public bool ShowSystemButtons { get; set; } = true;

        public bool HideWindowOnClick { get; set; } = false;

        public bool ShowManualControlWindow { get; set; } = true;

        public double OpenPositionX { get; set; } = 0;

        public double OpenPositionY { get; set; } = 0;

        public double OpenManualWindowPositionLeft { get; set; } = 0;

        public double OpenManualWindowPositionTop { get; set; } = 0;

        public string CameraIP { get; set; } = "10.0.1.41";

        public int CameraPort { get; set; } = 5678;

        public ObservableCollection<DisplayButton> DisplayButtons { get; set; } = [];

        public string PresetCameraOn { get; set; } = "1";

        public string PresetCameraOff { get; set; } = "9";

        public int Speed { get; set; } = 5;
    }

    public static class AppSettingsManager
    {
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KameraSteuerungDeLuxe",
            "Settings.xml");

        private static readonly string AppName = "KameraSteuerungDeLuxe";
        private static readonly string shortcutPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), AppName + ".lnk");

        public static bool Save(AppSettings settings, bool? autostart = null)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

                var serializer = new XmlSerializer(typeof(AppSettings));
                using var stream = new MemoryStream();
                serializer.Serialize(stream, settings);
                Storage.Write(FilePath, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
                if (autostart.HasValue) SetAutostartEnabled(autostart);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Speichern fehlgeschlagen");
                return false;
            }
        }

        public static AppSettings Load()
        {
            foreach (var file in new[] { FilePath, FilePath + ".bak" })
            {
                if (!System.IO.File.Exists(file)) continue;
                try
                {
                    using var reader = new StreamReader(file);
                    var settings = (AppSettings)new XmlSerializer(typeof(AppSettings)).Deserialize(reader)!;
                    var profile = settings.Profile();
                    profile.NormalizeLegacyScenes();
                    settings.Apply(profile);
                    return settings;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(file + "\n" + ex.Message + "\nVersuche Sicherung oder Standardwerte.", "Ladefehler");
                    try { System.IO.File.Move(file, file + ".defekt-" + Guid.NewGuid()); }
                    catch (Exception error) { MessageBox.Show(error.Message); }
                }
            }
            var defaults = new AppSettings();
            LoadDefaultConfig(defaults);
            return defaults;
        }

        private static void LoadDefaultConfig(AppSettings settings)
        {
            //Programm default Settings
            settings.DisplayButtons.Add(new DisplayButton { Position = 1, Name = "Redner", Icon = "Redner 01", Preset = "1" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 2, Name = "Redner", Icon = "Redner 02", Preset = "2" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 3, Name = "Gespräch", Icon = "2 Personen 04", Preset = "3" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 4, Name = "Redner", Icon = "Redner 03", Preset = "4" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 5, Name = "Redner", Icon = "Redner 04", Preset = "5" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 6, Name = "Aus", Icon = "Kamera Aus", Preset = "6" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 7, Name = "Leser", Icon = "2 Personen 01", Preset = "7" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 8, Name = "Tisch", Icon = "Tisch 02", Preset = "8" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 9, Name = "Bühne", Icon = "Bühne 01", Preset = "9" });
            settings.DisplayButtons.Add(new DisplayButton { Position = 10, Name = "Bühne", Icon = "Bühne 02", Preset = "0" });

            settings.FirstStart = true;
        }

        public static void SetAutostartEnabled(bool? enabled)
        {
            if (enabled == null) return;

            if (enabled == true)
            {
                WshShell shell = new();
                IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutPath);
                shortcut.Description = "Startet Kamerasteuerung DeLuxe beim Windows-Start";
                shortcut.TargetPath = Environment.ProcessPath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(shortcut.TargetPath);
                shortcut.Save();
            }
            else
            {
                System.IO.File.Delete(shortcutPath);
            }
        }

        public static bool IsAutostartEnabled()
        {
            return System.IO.File.Exists(shortcutPath);
        }
    }
}
