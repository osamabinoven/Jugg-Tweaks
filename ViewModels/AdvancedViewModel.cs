using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Security.Principal;
using System.ServiceProcess;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class ServiceEntry : INotifyPropertyChanged
{
    private string _status = "";
    private string _startupType = "";
    public event PropertyChangedEventHandler? PropertyChanged;
    public string ServiceName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Status { get => _status; set { _status = value; PropertyChanged?.Invoke(this, new(nameof(Status))); } }
    public string StartupType { get => _startupType; set { _startupType = value; PropertyChanged?.Invoke(this, new(nameof(StartupType))); } }
    public string Safety { get; set; } = "Safe";
    public bool IsCritical { get; set; }
}

public class UndoEntry
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Key { get; set; } = "";
    public string ValueName { get; set; } = "";
}

public class AdvancedViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private string _regPath = "";
    private string _regName = "";
    private string _regValue = "";
    private string _regOutput = "";
    private string _serviceFilter = "";
    private string _cleanResult = "";
    private bool _isServicesLoaded;
    private int _regTypeIndex;
    private int _selectedPowerScheme;

    public event PropertyChangedEventHandler? PropertyChanged;

    public AdvancedViewModel(TweakBackupService backup)
    {
        _backup = backup;
    }

    public static bool IsAdmin =>
        new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);

    public string RegPath { get => _regPath; set { _regPath = value; OnPropertyChanged(); } }
    public string RegName { get => _regName; set { _regName = value; OnPropertyChanged(); } }
    public string RegValue { get => _regValue; set { _regValue = value; OnPropertyChanged(); } }
    public string RegOutput { get => _regOutput; set { _regOutput = value; OnPropertyChanged(); } }
    public string ServiceFilter { get => _serviceFilter; set { _serviceFilter = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredServices)); } }
    public string CleanResult { get => _cleanResult; set { _cleanResult = value; OnPropertyChanged(); } }
    public bool IsServicesLoaded { get => _isServicesLoaded; set { _isServicesLoaded = value; OnPropertyChanged(); } }
    public int RegTypeIndex { get => _regTypeIndex; set { _regTypeIndex = value; OnPropertyChanged(); } }

    public string[] PowerSchemes { get; } = { "Balanced", "High Performance", "Power Saver", "Ultimate Performance" };
    public int SelectedPowerScheme { get => _selectedPowerScheme; set { _selectedPowerScheme = value; OnPropertyChanged(); } }

    public ObservableCollection<ServiceEntry> Services { get; } = new();
    public ObservableCollection<UndoEntry> UndoLog { get; } = new();

    public IEnumerable<ServiceEntry> FilteredServices =>
        string.IsNullOrWhiteSpace(ServiceFilter) ? Services :
        Services.Where(s => s.DisplayName.Contains(ServiceFilter, StringComparison.OrdinalIgnoreCase)
                         || s.ServiceName.Contains(ServiceFilter, StringComparison.OrdinalIgnoreCase));

    public ICommand ReadRegistryCommand => new RelayCommand(async _ =>
    {
        await Task.Run(() =>
        {
            try
            {
                using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(RegPath);
                if (k == null) { RegOutput = "Key not found"; return; }
                var v = k.GetValue(RegName);
                RegOutput = v != null ? $"Value: {v}" : "Value not found";
            }
            catch (Exception ex) { RegOutput = $"Error: {ex.Message}"; }
        });
    });

    public ICommand WriteRegistryCommand => new RelayCommand(async _ =>
    {
        await Task.Run(() =>
        {
            try
            {
                using var k = Microsoft.Win32.Registry.LocalMachine.CreateSubKey(RegPath, true);
                if (k == null) { RegOutput = "Cannot open key"; return; }
                k.SetValue(RegName, RegValue);
                RegOutput = $"Written: {RegPath}\\{RegName} = {RegValue}";
                UndoLog.Insert(0, new UndoEntry { Id = Guid.NewGuid().ToString("N"), Label = $"{RegName} = {RegValue}", Key = RegPath, ValueName = RegName });
                if (UndoLog.Count > 10) UndoLog.RemoveAt(UndoLog.Count - 1);
                _backup.Add(TweakEntry.Registry($"adv_{RegName}", $"Reg Write: {RegName}", RegPath, RegName, "", "Advanced"));
                Logger.Info($"Registry write: {RegPath}\\{RegName} = {RegValue}");
            }
            catch (Exception ex) { RegOutput = $"Error: {ex.Message}"; }
        });
    });

    public ICommand UndoRegCommand => new RelayCommand<string?>(id =>
    {
        if (string.IsNullOrEmpty(id)) return;
        var entry = UndoLog.FirstOrDefault(u => u.Id == id);
        if (entry == null) return;
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(entry.Key, true);
            k?.DeleteValue(entry.ValueName, false);
            UndoLog.Remove(entry);
            Logger.Info($"Undo registry: {entry.ValueName}");
        }
        catch (Exception ex) { Logger.Error($"Undo failed: {ex.Message}"); }
    });

    public ICommand LoadServicesCommand => new RelayCommand(async _ =>
    {
        await Task.Run(() =>
        {
            try
            {
                var critical = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "RpcSs", "Winlogon", "PlugPlay", "DcomLaunch", "SystemEvents", "Power", "EventLog", "Wlansvc" };
                var services = ServiceController.GetServices()
                    .Select(s => new ServiceEntry
                    {
                        ServiceName = s.ServiceName,
                        DisplayName = s.DisplayName,
                        Status = s.Status == ServiceControllerStatus.Running ? "Running" : "Stopped",
                        StartupType = GetStartupType(s.ServiceName),
                        Safety = critical.Contains(s.ServiceName) ? "Critical" : "Safe",
                        IsCritical = critical.Contains(s.ServiceName)
                    }).ToList();
                System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    Services.Clear();
                    foreach (var s in services) Services.Add(s);
                    IsServicesLoaded = true;
                });
            }
            catch (Exception ex) { Logger.Error($"Failed to load services: {ex.Message}"); }
        });
    });

    private static string GetStartupType(string name)
    {
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{name}");
            if (k == null) return "Unknown";
            var start = k.GetValue("Start");
            return start switch
            {
                2 => "Automatic",
                3 => "Manual",
                4 => "Disabled",
                _ => "Unknown"
            };
        }
        catch { return "Unknown"; }
    }

    public ICommand ToggleServiceCommand => new RelayCommand<string?>(name =>
    {
        if (string.IsNullOrEmpty(name)) return;
        var entry = Services.FirstOrDefault(s => s.ServiceName == name);
        if (entry == null || entry.IsCritical) return;
        try
        {
            using var sc = new ServiceController(name);
            if (sc.Status == ServiceControllerStatus.Running)
            { sc.Stop(); entry.Status = "Stopped"; Logger.Info($"Service stopped: {name}"); }
            else
            { sc.Start(); entry.Status = "Running"; Logger.Info($"Service started: {name}"); }
        }
        catch (Exception ex) { Logger.Error($"Service toggle failed for {name}: {ex.Message}"); }
    });

    public ICommand CleanTempCommand => new RelayCommand(async _ =>
    {
        await Task.Run(() =>
        {
            long freed = 0;
            var dirs = new[] { Path.GetTempPath(), @"C:\Windows\Temp" };
            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                try
                {
                    foreach (var f in Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly))
                    { try { freed += new FileInfo(f).Length; File.Delete(f); } catch { } }
                }
                catch { }
            }
            CleanResult = $"Cleaned ~{freed / 1024 / 1024} MB";
            Logger.Info($"Temp cleanup freed {freed / 1024 / 1024} MB");
        });
    });

    private static bool RunSilent(string exe, string args)
    {
        try
        {
            using var p = new Process();
            p.StartInfo = new ProcessStartInfo("cmd.exe", $"/c {exe} {args}")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
            p.Start(); p.WaitForExit(30000);
            var ok = p.ExitCode == 0;
            Logger.Info($"{exe} {args} exit={p.ExitCode}");
            return ok;
        }
        catch (Exception ex) { Logger.Error($"Command failed: {exe} {args} => {ex.Message}"); return false; }
    }

    public ICommand FlushDnsCommand => new RelayCommand(_ =>
    {
        var ok = RunSilent("ipconfig", "/flushdns");
        CleanResult = ok ? "DNS cache flushed" : "Flush failed";
    });

    public ICommand ClearWerCommand => new RelayCommand(async _ =>
    {
        await Task.Run(() =>
        {
            try
            {
                var wer = @"C:\ProgramData\Microsoft\Windows\WER\ReportArchive";
                if (Directory.Exists(wer))
                {
                    foreach (var d in Directory.GetDirectories(wer))
                    { try { Directory.Delete(d, true); } catch { } }
                }
                CleanResult = "Windows Error Reports cleared";
            }
            catch { }
        });
    });

    public ICommand ApplyPowerSchemeCommand => new RelayCommand(_ =>
    {
        if (!IsAdmin) { CleanResult = "Admin privileges required"; return; }
        var scheme = SelectedPowerScheme switch
        {
            1 => "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c",
            2 => "a1841308-3541-4fab-bc81-f71556f20b4a",
            3 => "e9a42b02-d5df-448d-aa00-03f14749eb61",
            _ => "381b4222-f694-41f0-9685-ff5bb260df2e"
        };
        var ok = RunSilent("powercfg", $"/setactive {scheme}");
        CleanResult = ok
            ? $"Power scheme changed to: {PowerSchemes[SelectedPowerScheme]}"
            : "Power scheme change failed";
        Logger.Info($"Power scheme changed to: {PowerSchemes[SelectedPowerScheme]}, ok={ok}");
    });

    public ICommand ToggleLargeCacheCommand => new RelayCommand(_ =>
    {
        var id = "LargeSystemCache";
        if (_backup.IsApplied(id))
        { _backup.Remove(id); Logger.Info($"Reverted: {id}"); }
        else
        { _backup.Add(TweakEntry.Registry(id, id, "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management", "LargeSystemCache", "1", "Advanced")); Logger.Info($"Applied: {id}"); }
    });

    public ICommand ToggleMemoryCompressCommand => new RelayCommand(_ =>
    {
        var id = "DisableMemoryCompression";
        if (_backup.IsApplied(id))
        { _backup.Remove(id); Logger.Info($"Reverted: {id}"); }
        else
        { _backup.Add(TweakEntry.Registry(id, id, "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management", "DisablePagingExecutive", "1", "Advanced")); Logger.Info($"Applied: {id}"); }
    });

    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        foreach (var e in _backup.GetByCategory("Advanced")) _backup.Remove(e.Id);
        Logger.Info("Advanced tweaks restored to defaults");
    });

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
