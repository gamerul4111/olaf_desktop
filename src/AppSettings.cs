using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PisicaDesktop
{
    internal sealed class AppSettings
    {
        private const string StartupRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupAppName = "PisicaDesktop";

        public int Scale = 3;                 // 2 = Mic, 3 = Normal, 4 = Mare
        public int SpeedMode = 1;             // 0 = Liniștită, 1 = Normală, 2 = Energică
        public CatCoat Coat = CatCoat.Olaf;   // 0 = Olaf, 1 = Tabby, 2 = Tuxedo, 3 = British Grey
        public bool OverTaskbar = false;      // false = deasupra barei, true = peste bară
        public bool ClickThrough = false;
        public bool MouseInteractive = true;
        public bool ChaseCursor = false;
        public bool JumpOnDoubleClick = true;

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PisicaDesktop");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path)) return s;
                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int iv;
                    if (k == "Scale" && int.TryParse(v, out iv) && (iv == 2 || iv == 3 || iv == 4)) s.Scale = iv;
                    else if (k == "SpeedMode" && int.TryParse(v, out iv) && (iv >= 0 && iv <= 2)) s.SpeedMode = iv;
                    else if (k == "Coat" && int.TryParse(v, out iv) && (iv >= 0 && iv <= 3)) s.Coat = (CatCoat)iv;
                    else if (k == "OverTaskbar") s.OverTaskbar = (v == "1");
                    else if (k == "ClickThrough") s.ClickThrough = (v == "1");
                    else if (k == "MouseInteractive") s.MouseInteractive = (v == "1");
                    else if (k == "ChaseCursor") s.ChaseCursor = (v == "1");
                    else if (k == "JumpOnDoubleClick") s.JumpOnDoubleClick = (v == "1");
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, new string[]
                {
                    "Scale=" + Scale,
                    "SpeedMode=" + SpeedMode,
                    "Coat=" + (int)Coat,
                    "OverTaskbar=" + (OverTaskbar ? "1" : "0"),
                    "ClickThrough=" + (ClickThrough ? "1" : "0"),
                    "MouseInteractive=" + (MouseInteractive ? "1" : "0"),
                    "ChaseCursor=" + (ChaseCursor ? "1" : "0"),
                    "JumpOnDoubleClick=" + (JumpOnDoubleClick ? "1" : "0")
                });
            }
            catch { }
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(StartupAppName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        public static void ToggleStartup()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, true))
                {
                    if (key == null) return;
                    if (IsStartupEnabled())
                        key.DeleteValue(StartupAppName, false);
                    else
                        key.SetValue(StartupAppName, "\"" + Application.ExecutablePath + "\"");
                }
            }
            catch { }
        }
    }
}
