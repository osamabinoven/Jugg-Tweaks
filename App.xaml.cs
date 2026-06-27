using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using JuggTweaks.Core;
using JuggTweaks.ViewModels;
using JuggTweaks.Views;
using Microsoft.Extensions.DependencyInjection;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace JuggTweaks;

public partial class App : System.Windows.Application
 {
      public static bool AnimationsEnabled { get; set; } = true;
      public static bool IsAlwaysOnTop { get; set; }
      public static bool ConfirmBeforeApply { get; set; } = true;
      public static bool StarfieldEnabled { get; set; } = false;
      public static int StarCount { get; set; } = 25;
      public static double StarSizeMult { get; set; } = 1.0;
      public static double StarSpeedMult { get; set; } = 1.0;
      public static event Action<bool>? AlwaysOnTopChanged;
      public static event Action? StarfieldChanged;
      public static void SetAlwaysOnTop(bool value) { IsAlwaysOnTop = value; AlwaysOnTopChanged?.Invoke(value); }
      public static void SetStarfield(bool value) { StarfieldEnabled = value; StarfieldChanged?.Invoke(); }
    private IServiceProvider _services = null!;
    private NotifyIconService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        new Logger();

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                Logger.Error($"Unhandled: {ex.Message}");
                System.Windows.MessageBox.Show($"Fatal error: {ex.Message}", "Jugg Tweaks", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        };

        DispatcherUnhandledException += (_, args) =>
        {
            Logger.Error($"Dispatcher: {args.Exception.Message}");
            System.Windows.MessageBox.Show($"An error occurred: {args.Exception.Message}", "Jugg Tweaks", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            args.Handled = true;
        };

        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            var installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JuggTweaks");
            var installedExe = Path.Combine(installDir, "JuggTweaks.exe");
            var isTempRun = exePath.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);
            var needsInstall = isTempRun || !File.Exists(installedExe);

            if (needsInstall && !isTempRun && exePath.Equals(installedExe, StringComparison.OrdinalIgnoreCase))
                needsInstall = false;

            if (needsInstall)
            {
                var setup = new SetupWindow(installDir, exePath, installedExe);
                setup.ShowDialog();
                Shutdown();
                return;
            }

            var sc = new ServiceCollection();
            sc.AddSingleton<TweakBackupService>();
            sc.AddSingleton<HardwareMonitor>();
            sc.AddSingleton<MainViewModel>();
            sc.AddSingleton<DashboardViewModel>();
            sc.AddSingleton<SystemTweaksViewModel>();
            sc.AddSingleton<GameBoosterViewModel>();
            sc.AddSingleton<NetworkViewModel>();
            sc.AddSingleton<DebloatViewModel>();
            sc.AddSingleton<GraphicsViewModel>();
            sc.AddSingleton<AdvancedViewModel>();
            sc.AddSingleton<RestoreViewModel>();
            sc.AddSingleton<SettingsViewModel>();
            sc.AddSingleton<MainWindow>();
            _services = sc.BuildServiceProvider();

            var mainWindow = _services.GetRequiredService<MainWindow>();
            mainWindow.Show();

            _ = Task.Run(async () =>
            {
                await Task.Delay(500);
                mainWindow.Dispatcher.Invoke(() =>
                {
                    _tray = new NotifyIconService(mainWindow);
                    _tray.Show();
                });
                _services.GetRequiredService<HardwareMonitor>().Start();
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"Startup failed: {ex}");
            System.Windows.MessageBox.Show($"Failed to start Jugg Tweaks:\n\n{ex.Message}", "Startup Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            Shutdown();
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    public class ShellLink { }

    public static void CreateShortcutInternal(string shortcutPath, string targetPath)
    {
        try
        {
            var shell = new ShellLink();
            var link = (IShellLinkW)shell;
            link.SetPath(targetPath);
            link.SetWorkingDirectory(Path.GetDirectoryName(targetPath) ?? "");
            var save = (IPersistFile)link;
            save.Save(shortcutPath, false);
            Marshal.FinalReleaseComObject(shell);
        }
        catch { }
    }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMax, out IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMax);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMax);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMax);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out ushort pwHotkey);
        void SetHotkey(ushort wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchMax, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPersistFile
    {
        void GetCurFile([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile);
        void IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, bool fRemember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        if (_services?.GetService<HardwareMonitor>() is IDisposable hw)
            hw.Dispose();
        base.OnExit(e);
    }
}