using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;
using Microsoft.Win32;

namespace JuggTweaks.ViewModels;

public class TweakItem : INotifyPropertyChanged
{
    private bool _isApplied;
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Badge { get; init; } = "Safe";
    public string Group { get; init; } = "";
    public bool IsApplied
    {
        get => _isApplied;
        set { _isApplied = value; PropertyChanged?.Invoke(this, new(nameof(IsApplied))); }
    }
}

public class SystemTweaksViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<TweakItem> Tweaks { get; } = new();

    public SystemTweaksViewModel(TweakBackupService backup)
    {
        _backup = backup;
        LoadTweaks();
    }

    private void LoadTweaks()
    {
        var all = new[]
        {
            new TweakItem { Id = "UltimatePowerPlan", Name = "Ultimate Performance Power Plan", Description = "Sets power plan to maximum performance.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "ProcessorScheduling", Name = "Processor Scheduling → Programs", Description = "Prioritizes foreground apps over background services.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableSysMain", Name = "Disable SysMain (Superfetch)", Description = "Stops pre-loading apps, reduces RAM overhead.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableSearchIndex", Name = "Disable Windows Search Indexing", Description = "Stops background disk indexing. Frees up drive read/write speeds on older HDDs, but makes searching files in Windows Explorer slower.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "TimerResolution", Name = "Timer Resolution (0.5ms)", Description = "Reduces timer interval for smoother frame pacing. Lowers input lag in games by increasing the system tick rate from 64Hz to 2000Hz. Minimal CPU overhead.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableHibernation", Name = "Disable Hibernation", Description = "Removes hiberfil.sys, frees several GB of disk space and stops background disk writes. Fast Startup will still work. Re-enable if you use hibernate.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableAnimations", Name = "Disable Animations & Transitions", Description = "Removes UI animations for snappier feel. Reduces GPU load from window animations and minimizes context-switching overhead on lower-end CPUs.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableTransparency", Name = "Disable Transparency Effects", Description = "Stops Acrylic/blur effects, reduces GPU overhead. Frees ~200-500MB GPU memory on systems without dedicated VRAM (integrated graphics).", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "VisualEffectsPerf", Name = "Adjust Visual Effects for Performance", Description = "Sets all visual effects to performance preset. Disables animations, shadows, and transparency to maximize responsiveness. Makes Windows look more utilitarian.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableGameDVR", Name = "Disable Xbox Game DVR & Game Bar", Description = "Stops background recording, reduces input lag and GPU overhead by up to 5-10%. Prevents Windows from reserving GPU encoding resources for game capture.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "EnableHAGS", Name = "Enable Hardware-Accelerated GPU Scheduling", Description = "Reduces CPU-GPU latency by letting the GPU manage its own memory. Requires reboot. Benefits high-refresh-rate gaming (144Hz+). May cause issues on older GPU drivers.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableFullscreenOpt", Name = "Disable Fullscreen Optimizations (Global)", Description = "Prevents Windows from overriding exclusive fullscreen mode. Eliminates input lag introduced by the flip-model DWM integration. Best for competitive shooters.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "EnableGameMode", Name = "Game Mode → Enable", Description = "Focuses CPU resources on the active game process. Windows will deprioritize background apps and Windows Update during gameplay. Built-in Windows feature.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableWUAutoRestart", Name = "Disable Windows Update Auto-Restart", Description = "Prevents forced system reboots after updates. Active hours still respected, but no more surprise restarts during gaming sessions or overnight downloads.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableTelemetry", Name = "Disable Telemetry & Data Collection", Description = "Stops Microsoft diagnostic data reporting. Reduces background network traffic and CPU usage from CompatTelRunner and similar services. Does not affect Windows Update.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableCUE", Name = "Disable Connected User Experiences", Description = "Stops DiagTrack (Connected User Experiences and Telemetry) from collecting usage data. Frees ~50-150MB RAM and reduces disk writes from the telemetry cache.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisablePrintSpooler", Name = "Disable Print Spooler (if no printer)", Description = "Removes the print spooler service entirely. If you don't own a printer, this frees ~30MB RAM and removes a potential attack vector (PrintNightmare). Re-enable if you need to print.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisablePrefetch", Name = "Disable Prefetch & Superfetch", Description = "Stops pre-loading app data into RAM. Frees memory on systems with 8GB RAM or less. May increase app launch times by 1-2 seconds. Recommended for SSDs where prefetch provides minimal benefit.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableBgApps", Name = "Disable Background Apps", Description = "Prevents Metro/Store apps from running in background. Stops apps like Xbox, Calculator, and Photos from consuming CPU time when not in use. Does not affect desktop applications.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableMouseAccel", Name = "Disable Mouse Acceleration", Description = "Turns off enhanced pointer precision (mouse acceleration) for raw, 1:1 input. Essential for competitive FPS players. Your mouse DPI and in-game sensitivity will feel different.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableNagles", Name = "Disable Nagle's Algorithm (TCP)", Description = "Reduces network latency by disabling packet coalescing. Packets are sent immediately instead of being buffered. Best for competitive online games. Minimal impact on download speeds.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableSysRestore", Name = "Disable System Restore", Description = "Frees disk space (typically 3-15 GB) by removing System Restore points and disabling future snapshots. You will lose the ability to roll back driver updates or system changes. Keep enabled if you frequently install new software.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableCortana", Name = "Disable Cortana", Description = "Stops Cortana from running in background. Frees ~100-200MB RAM and prevents voice assistant telemetry. Does not affect Windows Search functionality.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableTipsSuggestions", Name = "Disable Windows Tips & Suggestions", Description = "Stops Windows from showing tips, suggestions, and ads in the Start Menu, lock screen, and notifications. Reduces background network calls.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableWidgets", Name = "Disable Taskbar Widgets", Description = "Removes the Widgets button from the taskbar and stops the Widgets process. Frees ~150MB RAM and reduces news-feed-related network usage.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableLockScreen", Name = "Disable Lock Screen", Description = "Skips the lock screen wallpaper and goes directly to the login prompt. Saves 1-2 seconds on every boot and wake. Does not affect Windows Hello or PIN login.", Badge = "Moderate", Group = "ADVANCED / GAMING" },
            new TweakItem { Id = "DisableStartupDelay", Name = "Disable Startup App Delay", Description = "Removes the 10-second delay before startup applications launch. Your desktop will be ready faster, and apps like Discord/Spotify will start immediately.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "ShowFileExtensions", Name = "Show File Extensions in Explorer", Description = "Makes Windows always show file extensions (.exe, .pdf, .txt). Essential for security — reveals disguised malware files and makes file management clearer.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
            new TweakItem { Id = "DisableStickyKeys", Name = "Disable Sticky Keys Shortcut", Description = "Prevents the Shift-key spam popup (Sticky Keys dialog) during gaming sessions. The accessibility feature is disabled but can be re-enabled in Ease of Access settings.", Badge = "Safe", Group = "SAFE & RECOMMENDED" },
        };

        foreach (var t in all)
        {
            t.IsApplied = _backup.IsApplied(t.Id);
            Tweaks.Add(t);
        }
    }

    public ICommand ToggleTweakCommand => new RelayCommand<string?>(id =>
    {
        if (string.IsNullOrEmpty(id)) return;
        var tweak = Tweaks.FirstOrDefault(t => t.Id == id);
        if (tweak == null) return;

            if (!_backup.IsApplied(id))
            {
                if (tweak.Badge == "Advanced")
                {
                    var warn = System.Windows.MessageBox.Show(
                        $"WARNING: \"{tweak.Name}\" is an Advanced tweak that modifies system-level settings.\n\n{tweak.Description}\n\nThis may affect system stability. Only proceed if you understand the impact.",
                        "Advanced Tweak Warning", System.Windows.MessageBoxButton.YesNo,
                        System.Windows.MessageBoxImage.Warning);
                    if (warn != System.Windows.MessageBoxResult.Yes) { tweak.IsApplied = tweak.IsApplied; return; }
                }
                else if (App.ConfirmBeforeApply)
                {
                    var result = System.Windows.MessageBox.Show(
                        $"Apply \"{tweak.Name}\"?\n\n{tweak.Description}",
                        "Confirm Tweak", System.Windows.MessageBoxButton.YesNo,
                        System.Windows.MessageBoxImage.Question);
                    if (result != System.Windows.MessageBoxResult.Yes) { tweak.IsApplied = tweak.IsApplied; return; }
                }
            }

        if (_backup.IsApplied(id))
        {
            _backup.Remove(id);
            tweak.IsApplied = false;
            Logger.Info($"Reverted tweak: {tweak.Name}");
        }
        else
        {
            _backup.Add(TweakEntry.Registry(id, tweak.Name, "HKLM\\...", "...", "0", "SystemTweaks"));
            _backup.Add(TweakEntry.Service(id, tweak.Name, "...", "0", "SystemTweaks"));
            tweak.IsApplied = true;
            Logger.Info($"Applied tweak: {tweak.Name}");
        }
    });
    
    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        foreach (var entry in _backup.GetByCategory("SystemTweaks"))
            _backup.Remove(entry.Id);
        foreach (var t in Tweaks)
            t.IsApplied = false;
        Logger.Info("All system tweaks restored");
    });

    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
