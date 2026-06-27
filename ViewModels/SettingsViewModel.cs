using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using JuggTweaks.Core;
using Microsoft.Win32;

namespace JuggTweaks.ViewModels;

public class SettingsViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private bool _showTooltips = true;
    private bool _confirmBeforeApply = true;
    private bool _startMinimized;
    private bool _runAtStartup;
    private bool _enableAnimations = true;
    private bool _alwaysOnTop;
    private bool _starfieldEnabled = false;
    private int _starCount = 25;
    private double _starSizeMult = 1.0;
    private double _starSpeedMult = 1.0;
    private int _tweakCount;

    public event PropertyChangedEventHandler? PropertyChanged;

    public SettingsViewModel(TweakBackupService backup)
    {
        _backup = backup;
        RunAtStartup = CheckRunAtStartup();
        _enableAnimations = LoadSetting("EnableAnimations", "True") == "True";
        _alwaysOnTop = LoadSetting("AlwaysOnTop", "False") == "True";
        _starfieldEnabled = LoadSetting("StarfieldEnabled", "False") == "True";
        _starCount = int.TryParse(LoadSetting("StarCount", "25"), out var sc) ? sc : 25;
        _starSizeMult = double.TryParse(LoadSetting("StarSizeMult", "1.0"), out var ss) ? ss : 1.0;
        _starSpeedMult = double.TryParse(LoadSetting("StarSpeedMult", "1.0"), out var sp) ? sp : 1.0;
        App.StarCount = _starCount;
        App.StarSizeMult = _starSizeMult;
        App.StarSpeedMult = _starSpeedMult;
        App.StarfieldEnabled = _starfieldEnabled;
        App.IsAlwaysOnTop = _alwaysOnTop;
        RefreshTweakCount();
    }

    public bool ShowTooltips { get => _showTooltips; set { _showTooltips = value; OnPropertyChanged(); } }
    public bool ConfirmBeforeApply { get => _confirmBeforeApply; set { _confirmBeforeApply = value; App.ConfirmBeforeApply = value; OnPropertyChanged(); } }
    public bool StartMinimized { get => _startMinimized; set { _startMinimized = value; OnPropertyChanged(); } }

    public bool RunAtStartup
    {
        get => _runAtStartup;
        set
        {
            _runAtStartup = value;
            OnPropertyChanged();
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (k == null) return;
                if (value)
                    k.SetValue("JuggTweaks", $"\"{System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? ""}\"");
                else
                    k.DeleteValue("JuggTweaks", false);
            }
            catch { }
        }
    }

    public bool EnableAnimations
    {
        get => _enableAnimations;
        set
         {
             _enableAnimations = value;
             OnPropertyChanged();
             App.AnimationsEnabled = value;
             SaveSetting("EnableAnimations", value.ToString());
         }
    }

    public bool AlwaysOnTop
    {
        get => _alwaysOnTop;
        set
        {
            _alwaysOnTop = value;
            OnPropertyChanged();
            App.SetAlwaysOnTop(value);
            SaveSetting("AlwaysOnTop", value.ToString());
        }
    }

    public bool StarfieldEnabled
    {
        get => _starfieldEnabled;
        set
        {
            _starfieldEnabled = value;
            OnPropertyChanged();
            App.SetStarfield(value);
            SaveSetting("StarfieldEnabled", value.ToString());
        }
    }

    public int StarCount
    {
        get => _starCount;
        set { _starCount = value; OnPropertyChanged(); App.StarCount = value; SaveSetting("StarCount", value.ToString()); }
    }

    public double StarSizeMult
    {
        get => _starSizeMult;
        set { _starSizeMult = value; OnPropertyChanged(); App.StarSizeMult = value; SaveSetting("StarSizeMult", value.ToString()); }
    }

    public double StarSpeedMult
    {
        get => _starSpeedMult;
        set { _starSpeedMult = value; OnPropertyChanged(); App.StarSpeedMult = value; SaveSetting("StarSpeedMult", value.ToString()); }
    }

    public int TweakCount { get => _tweakCount; private set { _tweakCount = value; OnPropertyChanged(); } }

    public string BackupPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JuggTweaks", "backup.json");
    public string Version => "1.0.0";

    private void RefreshTweakCount() => TweakCount = _backup.Entries.Count;

    private static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JuggTweaks", "settings.json");

    private void SaveSetting(string key, string value)
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath);
            if (dir != null) Directory.CreateDirectory(dir);
            var settings = new Dictionary<string, string>();
            if (File.Exists(SettingsPath))
            {
                var existing = File.ReadAllText(SettingsPath);
                settings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(existing) ?? new();
            }
            settings[key] = value;
            File.WriteAllText(SettingsPath, System.Text.Json.JsonSerializer.Serialize(settings));
        }
        catch { }
    }

    private string LoadSetting(string key, string defaultValue = "")
    {
        try
        {
            if (!File.Exists(SettingsPath)) return defaultValue;
            var json = File.ReadAllText(SettingsPath);
            var settings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return settings != null && settings.TryGetValue(key, out var val) ? val : defaultValue;
        }
        catch { return defaultValue; }
    }

    public ICommand OpenBackupFolderCommand => new RelayCommand(_ =>
    {
        try
        {
            var dir = Path.GetDirectoryName(BackupPath);
            if (dir != null) System.Diagnostics.Process.Start("explorer.exe", dir);
        }
        catch { }
    });

    public ICommand ExportBackupCommand => new RelayCommand(_ =>
    {
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog();
            dialog.Filter = "JSON files (*.json)|*.json";
            dialog.FileName = $"jugg_backup_{DateTime.Now:yyyyMMdd}.json";
            if (dialog.ShowDialog() == true)
                File.Copy(BackupPath, dialog.FileName, true);
        }
        catch { }
    });

    public ICommand ImportBackupCommand => new RelayCommand(_ =>
    {
        try
        {
            var dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Filter = "JSON files (*.json)|*.json";
            if (dialog.ShowDialog() == true)
                File.Copy(dialog.FileName, BackupPath, true);
        }
        catch { }
    });

    public ICommand ApplyStarsCommand => new RelayCommand(_ =>
    {
        App.SetStarfield(_starfieldEnabled);
    });

    private static bool CheckRunAtStartup()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            return k?.GetValue("JuggTweaks") != null;
        }
        catch { return false; }
    }

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
