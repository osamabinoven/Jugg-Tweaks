using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private readonly HardwareMonitor _hardware;
    private string _currentPage = "Dashboard";
    private bool _isAdmin;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CurrentPage
    {
        get => _currentPage;
        set { _currentPage = value; OnPropertyChanged(nameof(CurrentPage)); }
    }

    public bool IsAdmin
    {
        get => _isAdmin;
        set { _isAdmin = value; OnPropertyChanged(nameof(IsAdmin)); }
    }

    public HardwareMonitor Hardware => _hardware;
    public TweakBackupService Backup => _backup;

    public ObservableCollection<NavItem> NavItems { get; } = new()
    {
        new NavItem("Dashboard", "", "Dashboard"),
        new NavItem("System", "", "System"),
        new NavItem("Games", "", "Games"),
        new NavItem("Network", "", "Network"),
        new NavItem("Debloat", "", "Debloat"),
        new NavItem("Graphics", "", "Graphics"),
        new NavItem("Advanced", "", "Advanced"),
        new NavItem("Restore", "", "Restore"),
    };

    public NavItem SettingsNav { get; } = new("Settings", "", "Settings");

    public ICommand NavigateCommand { get; }
    public ICommand NavigateSettingsCommand { get; }

    public MainViewModel(TweakBackupService backup, HardwareMonitor hardware)
    {
        _backup = backup;
        _hardware = hardware;
        NavigateCommand = new RelayCommand<string>(OnNavigate);
        NavigateSettingsCommand = new RelayCommand(_ => OnNavigate("Settings"));
    }

    private void OnNavigate(string? page)
    {
        if (!string.IsNullOrEmpty(page))
            CurrentPage = page;
    }

    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class NavItem
{
    public string Label { get; }
    public string Icon { get; }
    public string PageKey { get; }

    public NavItem(string label, string icon, string pageKey)
    {
        Label = label;
        Icon = icon;
        PageKey = pageKey;
    }
}
