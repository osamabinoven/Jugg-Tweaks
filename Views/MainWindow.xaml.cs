using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using JuggTweaks.ViewModels;
using JuggTweaks.Views.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace JuggTweaks.Views;

public partial class MainWindow : Window
{
    private readonly IServiceProvider _services;
    private Border? _lastSelectedNav;
    private readonly Dictionary<string, System.Windows.Controls.UserControl> _pages = new();
    private readonly Dictionary<string, Border> _navItems = new();
    private bool _desiredTopmost;

    public MainWindow(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
        Loaded += (_, _) =>
        {
            LoadLogo();
            RegisterNavItems();
            NavigateTo("Dashboard");
            _desiredTopmost = App.IsAlwaysOnTop;
            App.AlwaysOnTopChanged += v => { _desiredTopmost = v; UpdateTopmost(); };
            App.StarfieldChanged += () =>
            {
                try
                {
                    if (App.StarfieldEnabled) StarField.Activate();
                    else StarField.Deactivate();
                }
                catch { }
            };
            try { if (App.StarfieldEnabled) StarField.Activate(); } catch { }
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) => UpdateTopmost();
            timer.Start();
        };
    }

    private void UpdateTopmost()
    {
        Topmost = _desiredTopmost && !IsForegroundFullscreen();
    }

    private static bool IsForegroundFullscreen()
    {
        var hWnd = GetForegroundWindow();
        if (hWnd == IntPtr.Zero) return false;
        var self = new WindowInteropHelper(System.Windows.Application.Current.MainWindow!).Handle;
        if (hWnd == self) return false;

        if (!GetWindowRect(hWnd, out RECT rect)) return false;
        int w = rect.Right - rect.Left;
        int h = rect.Bottom - rect.Top;

        var monitor = MonitorFromWindow(hWnd, 2);
        var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref mi)) return false;
        int sw = mi.rcMonitor.Right - mi.rcMonitor.Left;
        int sh = mi.rcMonitor.Bottom - mi.rcMonitor.Top;

        return w == sw && h == sh;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    private void RegisterNavItems()
    {
        foreach (var child in SidebarStack.Children)
        {
            if (child is Border border && border.Tag is string tag)
                _navItems[tag] = border;
        }
    }

    private void OnNavClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is string tag)
            NavigateTo(tag);
    }

    private void NavigateTo(string pageName)
    {
        if (!_pages.TryGetValue(pageName, out var page))
        {
            page = pageName switch
            {
                "Dashboard" => new DashboardPage(_services.GetService<DashboardViewModel>()!),
                "System" => new SystemTweaksPage(_services.GetService<SystemTweaksViewModel>()!),
                "Games" => new GameBoosterPage(_services.GetService<GameBoosterViewModel>()!),
                "Network" => new NetworkPage(_services.GetService<NetworkViewModel>()!),
                "Debloat" => new DebloatPage(_services.GetService<DebloatViewModel>()!),
                "Graphics" => new GraphicsPage(_services.GetService<GraphicsViewModel>()!),
                "Advanced" => new AdvancedPage(_services.GetService<AdvancedViewModel>()!),
                "Restore" => new RestorePage(_services.GetService<RestoreViewModel>()!),
                "Settings" => new SettingsPage(_services.GetService<SettingsViewModel>()!),
                _ => new DashboardPage(_services.GetService<DashboardViewModel>()!)
            };
            _pages[pageName] = page;
        }

        MainContent.Content = page;
        UpdateNavSelection(pageName);
    }

    private void UpdateNavSelection(string pageName)
    {
        if (_lastSelectedNav != null)
        {
            _lastSelectedNav.Background = System.Windows.Media.Brushes.Transparent;
            var sp = _lastSelectedNav.Child as StackPanel;
            if (sp != null)
            {
                foreach (var child in sp.Children)
                {
                    if (child is TextBlock tb)
                        tb.Foreground = (System.Windows.Media.Brush)FindResource("BrushTextSecondary");
                }
            }
        }

        if (_navItems.TryGetValue(pageName, out var nav))
        {
            _lastSelectedNav = nav;
            nav.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(18, 0, 212, 255));
            if (nav.Child is StackPanel sp)
            {
                foreach (var child in sp.Children)
                {
                    if (child is TextBlock tb)
                        tb.Foreground = (System.Windows.Media.Brush)FindResource("BrushAccentPrimary");
                }
            }
        }
    }

    private void LoadLogo()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("JuggTweaks.Assets.Images.Logo.png");
            if (stream != null)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                LogoImage.Source = bitmap;
                Icon = bitmap;
            }
        }
        catch { }
    }

    private void OnTitleBarDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnMaximize(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        MaximizeIcon.Text = WindowState == WindowState.Maximized ? "❐" : "□";
    }
    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
