using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class BloatItem : INotifyPropertyChanged
{
    private bool _isSelected;
    public event PropertyChangedEventHandler? PropertyChanged;
    public string PackageName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsSelected { get => _isSelected; set { _isSelected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); } }
}

public class DebloatViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private bool _selectAll;
    private int _selectedCount;

    public event PropertyChangedEventHandler? PropertyChanged;

    public DebloatViewModel(TweakBackupService backup)
    {
        _backup = backup;
        Items = new ObservableCollection<BloatItem>(GetDefaultItems());
    }

    public ObservableCollection<BloatItem> Items { get; }

    public bool SelectAll
    {
        get => _selectAll;
        set { _selectAll = value; OnPropertyChanged(); foreach (var item in Items) item.IsSelected = value; RecomputeSelectedCount(); }
    }

    public int SelectedCount { get => _selectedCount; private set { _selectedCount = value; OnPropertyChanged(); } }

    public ICommand ToggleSelectAllCommand => new RelayCommand(_ => SelectAll = !SelectAll);

    private void RecomputeSelectedCount() => SelectedCount = Items.Count(i => i.IsSelected);

    public ICommand RemoveSelectedCommand => new RelayCommand(async _ =>
    {
        var selected = Items.Where(i => i.IsSelected).ToList();
        if (!selected.Any()) return;
        foreach (var item in selected)
        {
            try
            {
                await Task.Run(() =>
                {
                    using var p = new System.Diagnostics.Process();
                    p.StartInfo = new System.Diagnostics.ProcessStartInfo("powershell", $"-Command \"Get-AppxPackage {item.PackageName} | Remove-AppxPackage\"")
                    { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
                    p.Start(); p.WaitForExit(10000);
                });
                _backup.Add(TweakEntry.Process($"debloat_{item.PackageName}", $"Remove {item.DisplayName}", item.PackageName, "Debloat"));
                Logger.Info($"Removed: {item.DisplayName}");
            }
            catch (Exception ex) { Logger.Error($"Failed to remove {item.DisplayName}: {ex.Message}"); }
        }
        foreach (var item in selected)
            Items.Remove(item);
        RecomputeSelectedCount();
    });

    private static List<BloatItem> GetDefaultItems() => new()
    {
        new BloatItem { PackageName = "Microsoft.XboxGamingOverlay", DisplayName = "Xbox Console Companion", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.XboxIdentityProvider", DisplayName = "Xbox Identity Provider", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.XboxGameOverlay", DisplayName = "Xbox Game Overlay", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.549981C3F5F10", DisplayName = "Cortana", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.Teams", DisplayName = "Microsoft Teams (Consumer)", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.Microsoft3DViewer", DisplayName = "Microsoft 3D Viewer", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.MSPaint", DisplayName = "Paint 3D", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.MixedReality.Portal", DisplayName = "Mixed Reality Portal", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.YourPhone", DisplayName = "Your Phone / Link to Windows", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.ZuneMusic", DisplayName = "Groove Music", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.ZuneVideo", DisplayName = "Movies & TV", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.MicrosoftSolitaireCollection", DisplayName = "Microsoft Solitaire Collection", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.Office.OneNote", DisplayName = "OneNote (Store version)", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.WindowsFeedbackHub", DisplayName = "Feedback Hub", Category = "Microsoft Built-in" },
        new BloatItem { PackageName = "Microsoft.GetHelp", DisplayName = "Get Help", Category = "Microsoft Built-in" },
    };

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
