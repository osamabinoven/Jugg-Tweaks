using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Management;
using System.Security.Principal;
using System.Windows.Input;
using System.Windows;
using JuggTweaks.Core;

namespace JuggTweaks.ViewModels;

public class RestorePointInfo
{
    public uint SequenceNumber { get; set; }
    public string Description { get; set; } = "";
    public DateTime CreationTime { get; set; }
    public string RestorePointTypeName { get; set; } = "";
    public string EventTypeName { get; set; } = "";

    public string FormattedDate => CreationTime.ToString("MMM dd, yyyy 'at' h:mm tt");

    public bool IsManual => RestorePointTypeName == "Manual";
}

public class RestoreViewModel : INotifyPropertyChanged
{
    private RestorePointInfo? _selectedRestorePoint;
    private bool _isLoading;
    private bool _isBusy;
    private string _statusMessage = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<RestorePointInfo> RestorePoints { get; } = new();

    public RestorePointInfo? SelectedRestorePoint
    {
        get => _selectedRestorePoint;
        set { _selectedRestorePoint = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasSelected)); }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy)); }
    }

    public bool IsNotBusy => !_isBusy;

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public bool HasPoints => RestorePoints.Count > 0;
    public bool HasSelected => SelectedRestorePoint != null;

    private static bool IsAdmin =>
        new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);

    public ICommand RefreshCommand => new RelayCommand(async _ =>
    {
        if (!IsAdmin)
        {
            StatusMessage = "Run the program as administrator to use System Restore.";
            return;
        }
        IsBusy = true;
        IsLoading = true;
        StatusMessage = "Loading restore points...";

        await Task.Run(() =>
        {
            try
            {
                var points = new List<RestorePointInfo>();
                var scope = new ManagementScope(@"root\default");
                scope.Connect();
                var query = new ObjectQuery("SELECT * FROM SystemRestore");
                using var searcher = new ManagementObjectSearcher(scope, query);
                foreach (var obj in searcher.Get())
                {
                    points.Add(new RestorePointInfo
                    {
                        SequenceNumber = Convert.ToUInt32(obj["SequenceNumber"]),
                        Description = obj["Description"]?.ToString() ?? "",
                        CreationTime = ManagementDateTimeConverter.ToDateTime(obj["CreationTime"]?.ToString() ?? "00010101000000.000000+000"),
                        RestorePointTypeName = GetTypeName(Convert.ToInt32(obj["RestorePointType"])),
                        EventTypeName = GetEventName(Convert.ToInt32(obj["EventType"]))
                    });
                }

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    RestorePoints.Clear();
                    foreach (var p in points.OrderByDescending(p => p.CreationTime))
                        RestorePoints.Add(p);
                    OnPropertyChanged(nameof(HasPoints));
                    StatusMessage = points.Count > 0
                        ? $"{points.Count} restore point(s) found."
                        : "No restore points found. System Restore may be disabled.";
                });
            }
            catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.InvalidClass)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    StatusMessage = "System Restore is not available on this system or is disabled.");
            }
            catch (Exception ex)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    StatusMessage = $"Error: {ex.Message}");
            }
        });

        IsLoading = false;
        IsBusy = false;
    });

    public ICommand CreateRestorePointCommand => new RelayCommand(async _ =>
    {
        if (!IsAdmin)
        {
            StatusMessage = "Run the program as administrator to create a restore point.";
            return;
        }
        IsBusy = true;
        StatusMessage = "Creating restore point...";

        await Task.Run(() =>
        {
            try
            {
                using var mc = new ManagementClass(new ManagementPath(@"root\default:SystemRestore"));
                var p = mc.GetMethodParameters("CreateRestorePoint");
                p["Description"] = "Jugg Tweaks - Before optimization";
                p["RestorePointType"] = 12;
                p["EventType"] = 100;
                var result = mc.InvokeMethod("CreateRestorePoint", p, null);
                var code = Convert.ToUInt32(result?.Properties["ReturnValue"]?.Value ?? 1);

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    if (code == 0)
                    {
                        StatusMessage = "Restore point created successfully.";
                        RefreshCommand.Execute(null);
                    }
                    else
                        StatusMessage = $"Failed to create restore point. Code: {code}";
                });
            }
            catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.InvalidClass)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    StatusMessage = "System Restore is not available. It may be disabled in System Protection settings.");
            }
            catch (Exception ex)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    StatusMessage = $"Error: {ex.Message}");
            }
        });

        IsBusy = false;
    });

    public ICommand RestoreSelectedCommand => new RelayCommand(async _ =>
    {
        if (SelectedRestorePoint == null) return;
        if (!IsAdmin)
        {
            StatusMessage = "Run the program as administrator to restore.";
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            $"Restore to:\n\n{SelectedRestorePoint.Description}\n{SelectedRestorePoint.FormattedDate}\n\nSystem will restart.",
            "Confirm System Restore",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        IsBusy = true;
        var seq = SelectedRestorePoint.SequenceNumber;

        await Task.Run(() =>
        {
            try
            {
                using var mo = new ManagementObject(new ManagementPath($@"root\default:SystemRestore.SequenceNumber={seq}"));
                mo.InvokeMethod("Restore", null);
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    System.Windows.MessageBox.Show(
                        "System Restore initiated. The system will restart.",
                        "System Restore",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information));
            }
            catch (Exception ex)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    StatusMessage = $"Error: {ex.Message}");
            }
        });

        IsBusy = false;
    });

    private static string GetTypeName(int type) => type switch
    {
        0 => "App Install", 1 => "App Uninstall", 6 => "Restore",
        7 => "Checkpoint", 10 => "Driver Install", 12 => "Manual",
        13 => "Cancelled", _ => $"Type {type}"
    };

    private static string GetEventName(int type) => type switch
    {
        100 => "System Change", 101 => "App Change", _ => $"Event {type}"
    };

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
