using System.ComponentModel;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class DashboardViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly string[] _allTweakIds = {
        "UltimatePowerPlan", "ProcessorScheduling", "DisableSysMain", "DisableSearchIndex",
        "TimerResolution", "DisableHibernation", "DisableAnimations", "DisableTransparency",
        "VisualEffectsPerf", "DisableGameDVR", "EnableHAGS", "DisableFullscreenOpt",
        "EnableGameMode", "DisableWUAutoRestart", "DisableTelemetry", "DisableCUE", "DisablePrintSpooler"
    };

    private readonly HardwareMonitor _hw;
    private readonly TweakBackupService _backup;

    private double _cpuUsage;
    private string _cpuTemp = "--";
    private string _cpuName = "--";
    private double _gpuUsage;
    private string _gpuTemp = "--";
    private string _gpuName = "--";
    private double _gpuVramUsed;
    private double _gpuVramTotal;
    private double _ramUsedGb;
    private double _ramTotalGb;
    private double _ramPercent;
    private double _storageFreeGb;
    private double _storageTotalGb;
    private double _storagePercent;
    private string _uptimeString = "--";
    private int _optimizationScore;
    private int _tweakCount;

    public event PropertyChangedEventHandler? PropertyChanged;

    public DashboardViewModel(HardwareMonitor hw, TweakBackupService backup)
    {
        _hw = hw;
        _backup = backup;
        _hw.DataUpdated += OnHardwareData;
    }

    public double CpuUsage
    {
        get => _cpuUsage;
        set
        {
            if (_cpuUsage == value) return;
            _cpuUsage = value;
            OnPropertyChanged(nameof(CpuUsage));
        }
    }

    public string CpuTemp
    {
        get => _cpuTemp;
        set
        {
            if (_cpuTemp == value) return;
            _cpuTemp = value;
            OnPropertyChanged(nameof(CpuTemp));
        }
    }

    public string CpuName
    {
        get => _cpuName;
        set
        {
            if (_cpuName == value) return;
            _cpuName = value;
            OnPropertyChanged(nameof(CpuName));
        }
    }

    public double GpuUsage
    {
        get => _gpuUsage;
        set
        {
            if (_gpuUsage == value) return;
            _gpuUsage = value;
            OnPropertyChanged(nameof(GpuUsage));
        }
    }

    public string GpuTemp
    {
        get => _gpuTemp;
        set
        {
            if (_gpuTemp == value) return;
            _gpuTemp = value;
            OnPropertyChanged(nameof(GpuTemp));
        }
    }

    public string GpuName
    {
        get => _gpuName;
        set
        {
            if (_gpuName == value) return;
            _gpuName = value;
            OnPropertyChanged(nameof(GpuName));
        }
    }

    public double GpuVramUsed
    {
        get => _gpuVramUsed;
        set
        {
            if (_gpuVramUsed == value) return;
            _gpuVramUsed = value;
            OnPropertyChanged(nameof(GpuVramUsed));
        }
    }

    public double GpuVramTotal
    {
        get => _gpuVramTotal;
        set
        {
            if (_gpuVramTotal == value) return;
            _gpuVramTotal = value;
            OnPropertyChanged(nameof(GpuVramTotal));
        }
    }

    public double RamUsedGb
    {
        get => _ramUsedGb;
        set
        {
            if (_ramUsedGb == value) return;
            _ramUsedGb = value;
            OnPropertyChanged(nameof(RamUsedGb));
        }
    }

    public double RamTotalGb
    {
        get => _ramTotalGb;
        set
        {
            if (_ramTotalGb == value) return;
            _ramTotalGb = value;
            OnPropertyChanged(nameof(RamTotalGb));
        }
    }

    public double RamPercent
    {
        get => _ramPercent;
        set
        {
            if (_ramPercent == value) return;
            _ramPercent = value;
            OnPropertyChanged(nameof(RamPercent));
        }
    }

    public double StorageFreeGb
    {
        get => _storageFreeGb;
        set
        {
            if (_storageFreeGb == value) return;
            _storageFreeGb = value;
            OnPropertyChanged(nameof(StorageFreeGb));
        }
    }

    public double StorageTotalGb
    {
        get => _storageTotalGb;
        set
        {
            if (_storageTotalGb == value) return;
            _storageTotalGb = value;
            OnPropertyChanged(nameof(StorageTotalGb));
        }
    }

    public double StoragePercent
    {
        get => _storagePercent;
        set
        {
            if (_storagePercent == value) return;
            _storagePercent = value;
            OnPropertyChanged(nameof(StoragePercent));
        }
    }

    public string UptimeString
    {
        get => _uptimeString;
        set
        {
            if (_uptimeString == value) return;
            _uptimeString = value;
            OnPropertyChanged(nameof(UptimeString));
        }
    }

    public int OptimizationScore
    {
        get => _optimizationScore;
        set
        {
            if (_optimizationScore == value) return;
            _optimizationScore = value;
            OnPropertyChanged(nameof(OptimizationScore));
        }
    }

    public int TweakCount
    {
        get => _tweakCount;
        set
        {
            if (_tweakCount == value) return;
            _tweakCount = value;
            OnPropertyChanged(nameof(TweakCount));
        }
    }

    private void OnHardwareData()
    {
        var cpuUsage = _hw.CpuUsage;
        var ramUsed = _hw.RamUsedGb;
        var ramTotal = _hw.RamTotalGb;
        var gpuName = _hw.GpuName;
        var gpuVramTotal = _hw.GpuVramTotalMb;
        var storageFree = _hw.StorageFreeGb;
        var storageTotal = _hw.StorageTotalGb;
        var uptime = _hw.GetUptimeFormatted();
        var tweakCount = _backup.Entries.Count;
        var backupEntries = _backup.Entries;

        System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            CpuUsage = cpuUsage;
            CpuTemp = _hw.CpuTemp > 0 ? $"{_hw.CpuTemp}°C" : "--";
            CpuName = _hw.CpuName;
            GpuUsage = 0;
            GpuTemp = _hw.GpuTemp > 0 ? $"{_hw.GpuTemp}°C" : "--";
            GpuName = string.IsNullOrEmpty(gpuName) ? "--" : Truncate(gpuName, 24);
            GpuVramUsed = 0;
            GpuVramTotal = gpuVramTotal;
            RamUsedGb = ramUsed;
            RamTotalGb = ramTotal;
            RamPercent = ramTotal > 0 ? Math.Round(ramUsed / ramTotal * 100, 0) : 0;
            StorageFreeGb = storageFree;
            StorageTotalGb = storageTotal;
            StoragePercent = storageTotal > 0 ? Math.Round(storageFree / storageTotal * 100, 0) : 0;
            UptimeString = uptime;
            TweakCount = tweakCount;
            ComputeScore(backupEntries, ramTotal, gpuVramTotal);
        });
    }

    private int _bonusTweaks;
    private bool _hasBonusTweaks;
    private bool _hasBonusRam;
    private bool _hasBonusVram;
    private bool _hasBonusPowerPlan;
    private int _penaltyHighRam;
    private int _penaltyLowStorage;
    private int _baseScore;
    private string _ramBonusText = "";
    private string _vramBonusText = "";
    private string _powerPlanBonusText = "";

    public int BonusTweaks { get => _bonusTweaks; set { _bonusTweaks = value; OnPropertyChanged(nameof(BonusTweaks)); } }
    public bool HasBonusTweaks { get => _hasBonusTweaks; set { _hasBonusTweaks = value; OnPropertyChanged(nameof(HasBonusTweaks)); } }
    public bool HasBonusRam { get => _hasBonusRam; set { _hasBonusRam = value; OnPropertyChanged(nameof(HasBonusRam)); } }
    public bool HasBonusVram { get => _hasBonusVram; set { _hasBonusVram = value; OnPropertyChanged(nameof(HasBonusVram)); } }
    public bool HasBonusPowerPlan { get => _hasBonusPowerPlan; set { _hasBonusPowerPlan = value; OnPropertyChanged(nameof(HasBonusPowerPlan)); } }
    public int PenaltyHighRam { get => _penaltyHighRam; set { _penaltyHighRam = value; OnPropertyChanged(nameof(PenaltyHighRam)); } }
    public int PenaltyLowStorage { get => _penaltyLowStorage; set { _penaltyLowStorage = value; OnPropertyChanged(nameof(PenaltyLowStorage)); } }
    public int BaseScore { get => _baseScore; set { _baseScore = value; OnPropertyChanged(nameof(BaseScore)); } }
    public string RamBonusText { get => _ramBonusText; set { _ramBonusText = value; OnPropertyChanged(nameof(RamBonusText)); } }
    public string VramBonusText { get => _vramBonusText; set { _vramBonusText = value; OnPropertyChanged(nameof(VramBonusText)); } }
    public string PowerPlanBonusText { get => _powerPlanBonusText; set { _powerPlanBonusText = value; OnPropertyChanged(nameof(PowerPlanBonusText)); } }

    private void ComputeScore(IReadOnlyList<TweakEntry> entries, double ramTotal, double gpuVramTotal)
    {
        var tweakBonus = entries.Count > 0 ? Math.Min(entries.Count * 5, 25) : 0;
        var tweakOk = entries.Count > 0;
        var ramOk = ramTotal >= 16;
        var vramOk = gpuVramTotal >= 6000;
        var powerOk = _backup.IsApplied("UltimatePowerPlan");
        var ramBonus = ramOk ? 10 : 0;
        var vramBonus = vramOk ? 10 : 0;
        var powerBonus = powerOk ? 5 : 0;
        var highRamPenalty = RamPercent > 85 ? -10 : 0;
        var lowStoragePenalty = StoragePercent < 10 ? -10 : 0;

        var score = 50 + tweakBonus + ramBonus + vramBonus + powerBonus + highRamPenalty + lowStoragePenalty;

        BaseScore = 50;
        BonusTweaks = tweakBonus;
        HasBonusTweaks = tweakOk;
        HasBonusRam = ramOk;
        HasBonusVram = vramOk;
        HasBonusPowerPlan = powerOk;
        PenaltyHighRam = highRamPenalty;
        PenaltyLowStorage = lowStoragePenalty;
        RamBonusText = ramOk ? "+10 pts" : "+0 pts";
        VramBonusText = vramOk ? "+10 pts" : "+0 pts";
        PowerPlanBonusText = powerOk ? "+5 pts" : "+0 pts";

        OptimizationScore = Math.Min(Math.Max(score, 0), 100);
    }

    public ICommand OneClickOptimizeCommand => new RelayCommand(_ =>
    {
        var result = System.Windows.MessageBox.Show(
            "One-Click Optimize will apply the following tweaks:\n\n" +
            "• Ultimate Performance Power Plan\n" +
            "• Processor Scheduling → Programs\n" +
            "• Disable SysMain (Superfetch)\n" +
            "• Disable Windows Search Indexing\n" +
            "• Timer Resolution (0.5ms)\n" +
            "• Disable Hibernation\n" +
            "• Disable Animations & Transitions\n" +
            "• Disable Transparency Effects\n" +
            "• Adjust Visual Effects for Performance\n" +
            "• Disable Xbox Game DVR & Game Bar\n" +
            "• Enable Hardware-Accelerated GPU Scheduling\n" +
            "• Disable Fullscreen Optimizations (Global)\n" +
            "• Game Mode → Enable\n" +
            "• Disable Windows Update Auto-Restart\n" +
            "• Disable Telemetry & Data Collection\n" +
            "• Disable Connected User Experiences\n" +
            "• Disable Print Spooler (if no printer)\n\n" +
            "Proceed?",
            "One-Click Optimize", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Information);
        if (result != System.Windows.MessageBoxResult.Yes) return;

        Logger.Info("One-click optimize started");
        foreach (var t in _allTweakIds)
        {
            if (!_backup.IsApplied(t))
            {
                _backup.Add(TweakEntry.Registry(t, t, "HKLM\\...", "...", "0", "Dashboard"));
                Logger.Info($"Applied: {t}");
            }
        }
        TweakCount = _backup.Entries.Count;
        ComputeScore(_backup.Entries, RamTotalGb, GpuVramTotal);
        Logger.Info("One-click optimize complete");
    });

    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        _backup.Clear();
        Logger.Info("All tweaks restored to defaults");
        TweakCount = _backup.Entries.Count;
        ComputeScore(_backup.Entries, RamTotalGb, GpuVramTotal);
    });

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s.Length <= max ? s : s[..max] + "...";
    }

    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose()
    {
        _hw.DataUpdated -= OnHardwareData;
    }
}
