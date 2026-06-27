using System.Diagnostics;
using System.IO;
using System.Management;
using System.Timers;
using Timer = System.Timers.Timer;

namespace JuggTweaks.Core;

public class HardwareMonitor : IDisposable
{
    private Timer? _timer;
    private PerformanceCounter? _cpuCounter;
    private readonly object _lock = new();

    public double CpuUsage { get; private set; }
    public double CpuTemp { get; private set; }
    public string CpuName { get; private set; } = "";
    public double GpuUsage { get; private set; }
    public double GpuTemp { get; private set; }
    public string GpuName { get; private set; } = "";
    public double GpuVramUsedMb { get; private set; }
    public double GpuVramTotalMb { get; private set; }
    public double RamUsedGb { get; private set; }
    public double RamTotalGb { get; private set; }
    public double StorageFreeGb { get; private set; }
    public double StorageTotalGb { get; private set; }

    public event Action? DataUpdated;

    public void Start(int intervalMs = 2000)
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _ = _cpuCounter.NextValue();
        }
        catch { }

        Task.Run(() =>
        {
            try { QueryStaticInfo(); }
            catch { }
        });

        _timer = new Timer(intervalMs);
        _timer.Elapsed += OnTimer;
        _timer.AutoReset = true;
        _timer.Start();
    }

    private void OnTimer(object? sender, ElapsedEventArgs e)
    {
        try
        {
            lock (_lock)
            {
                try { CpuUsage = Math.Round(_cpuCounter?.NextValue() ?? 0, 1); }
                catch { }

                try
                {
                    var mem = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem").Get().Cast<ManagementObject>().FirstOrDefault();
                    if (mem != null)
                    {
                        var total = Convert.ToDouble(mem["TotalVisibleMemorySize"]) / 1024 / 1024;
                        var free = Convert.ToDouble(mem["FreePhysicalMemory"]) / 1024 / 1024;
                        RamTotalGb = Math.Round(total, 1);
                        RamUsedGb = Math.Round(total - free, 1);
                    }
                }
                catch { }

                try
                {
                    var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed);
                    StorageTotalGb = Math.Round(drives.Sum(d => (double)(d.TotalSize / (1024.0 * 1024 * 1024))), 1);
                    StorageFreeGb = Math.Round(drives.Sum(d => (double)(d.AvailableFreeSpace / (1024.0 * 1024 * 1024))), 1);
                }
                catch { }

                try
                {
                    var gpu = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController").Get().Cast<ManagementObject>().FirstOrDefault();
                    if (gpu != null)
                    {
                        GpuName = (gpu["Name"] as string ?? "").Trim();
                        if (gpu["AdapterRAM"] != null)
                            GpuVramTotalMb = Math.Round(Convert.ToDouble(gpu["AdapterRAM"]) / 1024 / 1024, 0);
                    }
                }
                catch { }

                try
                {
                    using var ts = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
                    var t = ts.Get().Cast<ManagementObject>().FirstOrDefault();
                    if (t != null)
                    {
                        var raw = Convert.ToDouble(t["CurrentTemperature"]);
                        CpuTemp = Math.Round((raw - 2732) / 10.0, 0);
                    }
                }
                catch { }
            }

            DataUpdated?.Invoke();
        }
        catch { }
    }

    private void QueryStaticInfo()
    {
        try
        {
            var cpu = new ManagementObjectSearcher("SELECT Name,NumberOfCores,NumberOfLogicalProcessors FROM Win32_Processor").Get().Cast<ManagementObject>().FirstOrDefault();
            if (cpu != null)
                CpuName = (cpu["Name"] as string ?? "").Trim();
        }
        catch { }

        try
        {
            var gpu = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController").Get().Cast<ManagementObject>().FirstOrDefault();
            if (gpu != null)
            {
                GpuName = (gpu["Name"] as string ?? "").Trim();
                if (gpu["AdapterRAM"] != null)
                    GpuVramTotalMb = Math.Round(Convert.ToDouble(gpu["AdapterRAM"]) / 1024 / 1024, 0);
            }
        }
        catch { }
    }

    public string GetUptimeFormatted()
    {
        try
        {
            var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
            var hours = (int)uptime.TotalHours;
            var minutes = uptime.Minutes;
            return $"{hours}h {minutes}m";
        }
        catch { return "--"; }
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _cpuCounter?.Dispose();
    }
}
