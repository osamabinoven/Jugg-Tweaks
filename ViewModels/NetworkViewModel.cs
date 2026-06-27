using System.ComponentModel;
using System.Diagnostics;
using System.Management;
using System.Security.Principal;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class NetworkViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private string _googlePing = "--";
    private string _cloudflarePing = "--";
    private bool _isTesting;
    private string _currentDns = "";
    private string _dnsNotification = "";
    private bool _showDnsNotification;

     public event PropertyChangedEventHandler? PropertyChanged;

    public NetworkViewModel(TweakBackupService backup)
    {
        _backup = backup;
    }

    public static bool IsAdmin =>
        new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);

    public string GooglePing { get => _googlePing; set { _googlePing = value; OnPropertyChanged(); } }
    public string CloudflarePing { get => _cloudflarePing; set { _cloudflarePing = value; OnPropertyChanged(); } }
    public bool IsTesting { get => _isTesting; set { _isTesting = value; OnPropertyChanged(); } }
    public string CurrentDns { get => _currentDns; set { _currentDns = value; OnPropertyChanged(); } }
    public string DnsNotification { get => _dnsNotification; set { _dnsNotification = value; OnPropertyChanged(); } }
    public bool ShowDnsNotification { get => _showDnsNotification; set { _showDnsNotification = value; OnPropertyChanged(); } }

    public string[] DnsOptions { get; } = { "Cloudflare (1.1.1.1)", "Google (8.8.8.8)", "Quad9 (9.9.9.9)", "Default (DHCP)" };
    public int SelectedDnsIndex { get; set; }

    public ICommand TestPingCommand => new RelayCommand(async _ =>
    {
        IsTesting = true;
        GooglePing = "Testing...";
        CloudflarePing = "Testing...";
        try
        {
            var google = await PingHost("8.8.8.8");
            var cf = await PingHost("1.1.1.1");
            GooglePing = google >= 0 ? $"{google}ms" : "Failed";
            CloudflarePing = cf >= 0 ? $"{cf}ms" : "Failed";
        }
        catch { GooglePing = "Failed"; CloudflarePing = "Failed"; }
        finally { IsTesting = false; }
    });

    private static Task<int> PingHost(string ip)
    {
        return Task.Run(() =>
        {
            try
            {
                using var p = new System.Net.NetworkInformation.Ping();
                var r = p.Send(ip, 3000);
                return r?.Status == System.Net.NetworkInformation.IPStatus.Success ? (int)r.RoundtripTime : -1;
            }
            catch { return -1; }
        });
    }

    private async Task ClearNotificationAsync()
     {
         await Task.Delay(2500);
         DnsNotification = "";
         ShowDnsNotification = false;
     }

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

     private static string GetActiveInterfaceName()
     {
         try
         {
             using var searcher = new ManagementObjectSearcher(
                 "SELECT NetConnectionID FROM Win32_NetworkAdapter WHERE NetEnabled = True AND NetConnectionStatus = 2");
             foreach (var obj in searcher.Get())
             {
                 var name = obj["NetConnectionID"]?.ToString();
                 if (!string.IsNullOrEmpty(name) && !name.Contains("Bluetooth") && !name.Contains("Virtual"))
                     return name;
             }
         }
         catch { }
         return "Ethernet";
     }

     public ICommand ApplyDnsCommand => new RelayCommand(_ =>
     {
         if (!IsAdmin) { DnsNotification = "Admin privileges required"; ShowDnsNotification = true; _ = ClearNotificationAsync(); return; }
         var iface = GetActiveInterfaceName();
         try
         {
             var (primary, secondary) = SelectedDnsIndex switch
             {
                 0 => ("1.1.1.1", "1.0.0.1"),
                 1 => ("8.8.8.8", "8.8.4.4"),
                 2 => ("9.9.9.9", "149.112.112.112"),
                 _ => ("", "")
             };
             if (primary == "")
             {
                 var ok = RunSilent("netsh", $"interface ip set dnsservers \"{iface}\" dhcp");
                 CurrentDns = ok ? "Default (DHCP)" : "Failed";
                 DnsNotification = ok ? "DNS reset to DHCP" : $"Failed on \"{iface}\"";
             }
             else
             {
                 var ok1 = RunSilent("netsh", $"interface ip set dnsservers \"{iface}\" static {primary} primary");
                 if (ok1) RunSilent("netsh", $"interface ip add dnsservers \"{iface}\" {secondary} index=2");
                 if (ok1)
                 {
                     CurrentDns = $"{primary} / {secondary}";
                     DnsNotification = $"DNS set to {CurrentDns}";
                 }
                 else
                 {
                     CurrentDns = "Failed";
                     DnsNotification = $"DNS apply failed on \"{iface}\"";
                 }
             }
             ShowDnsNotification = true;
             _ = ClearNotificationAsync();
             Logger.Info($"DNS applied: {CurrentDns}");
         }
         catch (Exception ex) { Logger.Error($"DNS apply failed: {ex.Message}"); }
     });

     public ICommand FlushDnsCommand => new RelayCommand(_ =>
       {
           if (!IsAdmin) { DnsNotification = "Admin privileges required"; ShowDnsNotification = true; _ = ClearNotificationAsync(); return; }
           try
           {
               var ok = RunSilent("ipconfig", "/flushdns");
               DnsNotification = ok ? "DNS cache flushed" : "Flush failed";
               ShowDnsNotification = true;
               _ = ClearNotificationAsync();
               Logger.Info("DNS cache flushed");
           }
           catch (Exception ex) { Logger.Error($"Flush DNS failed: {ex.Message}"); }
       });

    public ICommand ToggleNagleCommand => new RelayCommand(_ => ToggleTweak("DisableNagle"));
    public ICommand ToggleAutoTuneCommand => new RelayCommand(_ => ToggleTweak("DisableAutoTune"));
    public ICommand TogglePowerSaveCommand => new RelayCommand(_ => ToggleTweak("DisableAdapterPowerSave"));
    public ICommand ToggleQosCommand => new RelayCommand(_ => ToggleTweak("EnableQosDSCP"));

    private void ToggleTweak(string id)
    {
        if (_backup.IsApplied(id))
        { _backup.Remove(id); Logger.Info($"Reverted: {id}"); }
        else
        { _backup.Add(TweakEntry.Registry(id, id, "HKLM\\...", "...", "0", "Network")); Logger.Info($"Applied: {id}"); }
    }

    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        foreach (var e in _backup.GetByCategory("Network")) _backup.Remove(e.Id);
    });

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
