using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace JuggTweaks.Views;

public partial class SetupWindow : Window
{
    private readonly string _installDir;
    private readonly string _sourceExe;
    private readonly string _targetExe;
    private bool _installStarted;
    public bool InstallSucceeded { get; private set; }

    public SetupWindow(string installDir, string sourceExe, string targetExe)
    {
        InitializeComponent();
        _installDir = installDir;
        _sourceExe = sourceExe;
        _targetExe = targetExe;
        LoadLogo();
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
            }
        }
        catch { }
    }

    private async void OnActionButtonClick(object sender, RoutedEventArgs e)
    {
        if (_installStarted) { DialogResult = true; return; }
        _installStarted = true;
        ActionButton.IsEnabled = false;
        ChkDesktop.IsEnabled = false;
        ChkStartMenu.IsEnabled = false;
        ChkLaunch.IsEnabled = false;
        ProgressSection.Visibility = Visibility.Visible;
        StatusText.Text = "Installing...";
        ActionButton.Content = "Installing...";

        await RunInstall();
    }

    private async Task RunInstall()
    {
        try
        {
            StatusText.Text = "Creating installation directory...";
            Directory.CreateDirectory(_installDir);

            var steps = new (string desc, Action action)[]
            {
                ("Copying application files...", () => File.Copy(_sourceExe, _targetExe, true)),
            };

            if (ChkStartMenu.IsChecked == true)
                steps = [..steps, ("Creating Start Menu shortcut...", () => {
                    var path = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                        "Programs", "Jugg Tweaks.lnk");
                    App.CreateShortcutInternal(path, _targetExe);
                })];

            if (ChkDesktop.IsChecked == true)
                steps = [..steps, ("Creating desktop shortcut...", () => {
                    var path = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        "Jugg Tweaks.lnk");
                    App.CreateShortcutInternal(path, _targetExe);
                })];

            steps = [..steps, ("Finalizing...", () => { })];

            for (int i = 0; i < steps.Length; i++)
            {
                var pct = (double)(i + 1) / steps.Length * 100;
                await Dispatcher.InvokeAsync(() =>
                {
                    StatusText.Text = steps[i].desc;
                    InstallProgress.Value = pct;
                    ProgressText.Text = $"{pct:F0}%";
                    EstimateText.Text = $"Step {i + 1} of {steps.Length}";
                }, DispatcherPriority.Background);

                await Task.Delay(200);
                steps[i].action();
            }

            InstallSucceeded = true;
            StatusText.Text = "Installation complete!";
            ProgressText.Text = "100%";
            EstimateText.Text = "";
            ActionButton.Content = "Finish";
            ActionButton.IsEnabled = true;

            // Launch if checked
            if (ChkLaunch.IsChecked == true)
            {
                try { Process.Start(new ProcessStartInfo(_targetExe) { UseShellExecute = true }); }
                catch { }
            }

            await Task.Delay(300);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Installation failed: {ex.Message}";
            ActionButton.Content = "Close";
            ActionButton.IsEnabled = true;
            InstallSucceeded = false;
        }
    }
}
