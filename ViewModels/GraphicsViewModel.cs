using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Management;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class GraphicsTweak : INotifyPropertyChanged
{
    private bool _isApplied;
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Badge { get; init; } = "Safe";
    public bool IsApplied { get => _isApplied; set { _isApplied = value; PropertyChanged?.Invoke(this, new(nameof(IsApplied))); } }
}

public class GraphicsViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private string _gpuName = "Detecting...";
    private string _driverVersion = "--";
    private string _vram = "--";
    private bool _isNvidia;

    public event PropertyChangedEventHandler? PropertyChanged;

    public GraphicsViewModel(TweakBackupService backup)
    {
        _backup = backup;
        Tweaks = new ObservableCollection<GraphicsTweak>(GetTweaks());
        _ = DetectGpuAsync();
    }

    public ObservableCollection<GraphicsTweak> Tweaks { get; }
    public string GpuName { get => _gpuName; set { _gpuName = value; OnPropertyChanged(); } }
    public string DriverVersion { get => _driverVersion; set { _driverVersion = value; OnPropertyChanged(); } }
    public string Vram { get => _vram; set { _vram = value; OnPropertyChanged(); } }
    public bool IsNvidia { get => _isNvidia; set { _isNvidia = value; OnPropertyChanged(); } }

    private async Task DetectGpuAsync()
    {
        await Task.Run(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                var gpu = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
                if (gpu != null)
                {
                    var name = (gpu["Name"] as string ?? "").Trim();
                    var driver = (gpu["DriverVersion"] as string ?? "--");
                    var ram = gpu["AdapterRAM"] != null ? $"{Convert.ToDouble(gpu["AdapterRAM"]) / 1024 / 1024:F0} MB" : "--";
                    System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        GpuName = name;
                        DriverVersion = driver;
                        Vram = ram;
                        IsNvidia = name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase);
                    });
                }
            }
            catch { }
        });
    }

    private static List<GraphicsTweak> GetTweaks() => new()
    {
        new GraphicsTweak { Id = "DisableFullscreenOpt", Name = "Disable Fullscreen Optimizations (Global)", Description = "Prevents Windows overriding exclusive fullscreen.", Badge = "Moderate" },
        new GraphicsTweak { Id = "EnableMSIMode", Name = "Enable MSI Mode for GPU", Description = "Reduces interrupt latency for GPU.", Badge = "Advanced" },
        new GraphicsTweak { Id = "SetMaxRefreshRate", Name = "Set Maximum Refresh Rate", Description = "Auto-detects and sets max Hz.", Badge = "Safe" },
        new GraphicsTweak { Id = "DisableDWMGPU", Name = "Disable DWM GPU Usage", Description = "Reduces desktop compositor GPU overhead.", Badge = "Moderate" },
    };

    public ICommand ToggleTweakCommand => new RelayCommand<string?>(id =>
    {
        if (string.IsNullOrEmpty(id)) return;
        var t = Tweaks.FirstOrDefault(x => x.Id == id);
        if (t == null) return;
        if (_backup.IsApplied(id))
        { _backup.Remove(id); t.IsApplied = false; }
        else
        { _backup.Add(TweakEntry.Registry(id, t.Name, "HKLM\\...", "...", "0", "Graphics")); t.IsApplied = true; }
    });

    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        foreach (var e in _backup.GetByCategory("Graphics")) _backup.Remove(e.Id);
        foreach (var t in Tweaks) t.IsApplied = false;
    });

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
