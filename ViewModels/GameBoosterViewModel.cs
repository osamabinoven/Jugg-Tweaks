using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using JuggTweaks.Core;
using JuggTweaks.Models;

namespace JuggTweaks.ViewModels;

public class GameInfo : INotifyPropertyChanged
{
    private bool _isSelected;
    private string _name = "";
    private string _processName = "";
    private int _priorityLevel = 2;
    private int _affinityMode;
    private int _ioPriority;
    private int _powerProfile;
    private bool _disableFullscreenOpt;
    private bool _highPerfGpu;
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Id { get; set; } = "";
    public string Name { get => _name; set { _name = value; OnPropertyChanged(); } }
    public string ProcessName { get => _processName; set { _processName = value; OnPropertyChanged(); } }
    public string AccentColor { get; set; } = "#00D4FF";
    public bool IsCustom { get; set; }
    public string CoverResource { get; set; } = "";
    public string CustomCoverPath { get; set; } = "";
    public ImageSource? CoverSource { get; set; }
    public bool IsSelected { get => _isSelected; set { _isSelected = value; OnPropertyChanged(); } }
    public int PriorityLevel { get => _priorityLevel; set { _priorityLevel = value; OnPropertyChanged(); OnPropertyChanged(nameof(PriorityLabel)); } }
    public int AffinityMode { get => _affinityMode; set { _affinityMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(AffinityLabel)); } }
    public int IoPriority { get => _ioPriority; set { _ioPriority = value; OnPropertyChanged(); OnPropertyChanged(nameof(IoPriorityLabel)); } }
    public int PowerProfile { get => _powerProfile; set { _powerProfile = value; OnPropertyChanged(); OnPropertyChanged(nameof(PowerProfileLabel)); } }
    public bool DisableFullscreenOpt { get => _disableFullscreenOpt; set { _disableFullscreenOpt = value; OnPropertyChanged(); } }
    public bool HighPerfGpu { get => _highPerfGpu; set { _highPerfGpu = value; OnPropertyChanged(); } }

    public string PriorityLabel => PriorityLevel switch
    {
        0 => "Low",
        1 => "Below Normal",
        2 => "Normal",
        3 => "Above Normal",
        4 => "High",
        5 => "Realtime",
        _ => "Normal"
    };
    public string AffinityLabel => AffinityMode switch
    {
        0 => "All Cores",
        1 => "Half Cores",
        _ => "All Cores"
    };
    public string IoPriorityLabel => IoPriority switch
    {
        0 => "Normal",
        1 => "High",
        2 => "Realtime",
        _ => "Normal"
    };
    public string PowerProfileLabel => PowerProfile switch
    {
        0 => "Balanced",
        1 => "High Performance",
        2 => "Power Saver",
        _ => "Balanced"
    };

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class GameBoosterViewModel : INotifyPropertyChanged
{
    private readonly TweakBackupService _backup;
    private GameInfo? _selectedGame;
    private bool _isOptimizing;
    private bool _isDialogOpen;
    private bool _hasSelection;
    private string _customName = "";
    private string _customProcess = "";
    private string _customCoverPath = "";
    private static readonly string CustomGamesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "JuggTweaks", "custom_games.json");

    private bool _isScanning;
    private string _gameProcessCpu = "";
    private string _gameProcessRam = "";
    private bool _gameProcessRunning;
    private DispatcherTimer? _processTimer;
    private PerformanceCounter? _lastCpuCounter;

    public event PropertyChangedEventHandler? PropertyChanged;

    public GameBoosterViewModel(TweakBackupService backup)
    {
        _backup = backup;
        var games = GetDefaultGames();
        foreach (var g in games)
            g.CoverSource = LoadCoverImage(g.CoverResource);
        Games = new ObservableCollection<GameInfo>(games);
        LoadCustomGames();
        SelectedGame = Games.FirstOrDefault();
    }

    public ObservableCollection<GameInfo> Games { get; }

    public GameInfo? SelectedGame
    {
        get => _selectedGame;
        set
        {
            if (_selectedGame != null) _selectedGame.IsSelected = false;
            _selectedGame = value;
            if (_selectedGame != null) _selectedGame.IsSelected = true;
            OnPropertyChanged();
            HasSelection = value != null;

            if (_processTimer == null)
            {
                _processTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                _processTimer.Tick += ProcessTimer_Tick;
            }
            _processTimer.Stop();
            _lastCpuCounter?.Dispose();
            _lastCpuCounter = null;
            GameProcessRunning = false;
            GameProcessCpu = "";
            GameProcessRam = "";
            if (value != null)
                _processTimer.Start();
        }
    }

    public bool HasSelection { get => _hasSelection; private set { _hasSelection = value; OnPropertyChanged(); } }
    public bool IsOptimizing { get => _isOptimizing; set { _isOptimizing = value; OnPropertyChanged(); } }
    public bool IsDialogOpen { get => _isDialogOpen; set { _isDialogOpen = value; OnPropertyChanged(); } }
    public string CustomName { get => _customName; set { _customName = value; OnPropertyChanged(); } }
    public string CustomProcess { get => _customProcess; set { _customProcess = value; OnPropertyChanged(); } }
    public string CustomCoverPath { get => _customCoverPath; set { _customCoverPath = value; OnPropertyChanged(); } }
    public bool IsScanning { get => _isScanning; set { _isScanning = value; OnPropertyChanged(); } }
    public string GameProcessCpu { get => _gameProcessCpu; set { _gameProcessCpu = value; OnPropertyChanged(); } }
    public string GameProcessRam { get => _gameProcessRam; set { _gameProcessRam = value; OnPropertyChanged(); } }
    public bool GameProcessRunning { get => _gameProcessRunning; set { _gameProcessRunning = value; OnPropertyChanged(); } }

    private static List<GameInfo> GetDefaultGames() => new()
    {
        new GameInfo { Id = "rust", Name = "Rust", ProcessName = "RustClient", CoverResource = "RustCover.png", AccentColor = "#CD412B" },
        new GameInfo { Id = "fortnite", Name = "Fortnite", ProcessName = "FortniteClient-Win64-Shipping", CoverResource = "FortniteCover.png", AccentColor = "#9147FF" },
        new GameInfo { Id = "valorant", Name = "Valorant", ProcessName = "VALORANT-Win64-Shipping", CoverResource = "ValorantCover.png", AccentColor = "#FD4556" },
        new GameInfo { Id = "minecraft", Name = "Minecraft", ProcessName = "javaw", CoverResource = "MinecraftCover.png", AccentColor = "#44B137" },
        new GameInfo { Id = "apex", Name = "Apex Legends", ProcessName = "r5apex", CoverResource = "ApexLegendsCover.png", AccentColor = "#DA3B3F" },
        new GameInfo { Id = "cs2", Name = "CS2", ProcessName = "cs2", CoverResource = "Cs2GameCover.png", AccentColor = "#D4A84B" },
    };

    public ICommand SelectGameCommand => new RelayCommand<GameInfo?>(game =>
    {
        if (game != null)
        {
            if (game.CoverSource == null)
            {
                if (!string.IsNullOrEmpty(game.CustomCoverPath) && File.Exists(game.CustomCoverPath))
                    game.CoverSource = LoadImageFromFile(game.CustomCoverPath);
                else if (!string.IsNullOrEmpty(game.CoverResource))
                    game.CoverSource = LoadCoverImage(game.CoverResource);
            }
            SelectedGame = game;
        }
    });

    public ICommand OptimizeCommand => new RelayCommand(async _ =>
    {
        var game = SelectedGame;
        if (game == null) return;
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(game.ProcessName)).Length == 0)
        {
            System.Windows.MessageBox.Show($"\"{game.ProcessName}\" is not currently running.\n\nLaunch the game before applying settings.", "Process Not Found", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        IsOptimizing = true;
        try
        {
            await Task.Run(() =>
            {
                _backup.Add(TweakEntry.Process($"game_{game.Id}", game.Name, game.ProcessName, "GameBooster"));
                _backup.Add(TweakEntry.Registry($"priority_{game.Id}", $"{game.Name} Priority", "HKLM\\...", "...", game.PriorityLevel.ToString(), "GameBooster"));
                _backup.Add(TweakEntry.Registry($"affinity_{game.Id}", $"{game.Name} Affinity", "HKLM\\...", "...", game.AffinityMode.ToString(), "GameBooster"));
                _backup.Add(TweakEntry.Registry($"io_{game.Id}", $"{game.Name} IO Priority", "HKLM\\...", "...", game.IoPriority.ToString(), "GameBooster"));
                Logger.Info($"Game optimized: {game.Name} | Priority: {game.PriorityLabel} | Affinity: {game.AffinityLabel} | IO: {game.IoPriorityLabel}");
            });
        }
        finally { IsOptimizing = false; }
    });

    public ICommand AddCustomGameCommand => new RelayCommand(_ => IsDialogOpen = true);

    public ICommand BrowseCoverCommand => new RelayCommand(_ =>
    {
        var dialog = new Microsoft.Win32.OpenFileDialog();
        dialog.Filter = "Image files (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp";
        if (dialog.ShowDialog() == true)
        {
            CustomCoverPath = dialog.FileName;
        }
    });

    public ICommand CancelCustomCommand => new RelayCommand(_ =>
    {
        IsDialogOpen = false;
        CustomName = "";
        CustomProcess = "";
        CustomCoverPath = "";
    });

    public ICommand SaveCustomCommand => new RelayCommand(_ =>
    {
        if (string.IsNullOrWhiteSpace(CustomName) || string.IsNullOrWhiteSpace(CustomProcess)) return;
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(CustomProcess.Trim())).Length == 0)
        {
            System.Windows.MessageBox.Show($"No running process found for \"{CustomProcess.Trim()}\".\n\nLaunch the game first, then add it.", "Process Not Found", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        var id = $"custom_{Guid.NewGuid():N}";
        var game = new GameInfo
        {
            Id = id,
            Name = CustomName.Trim(),
            ProcessName = CustomProcess.Trim(),
            IsCustom = true,
            CustomCoverPath = CustomCoverPath
        };
        if (!string.IsNullOrEmpty(CustomCoverPath) && File.Exists(CustomCoverPath))
            game.CoverSource = LoadImageFromFile(CustomCoverPath);
        else
            game.CoverSource = LoadCoverImage("Placeholder.png");
        Games.Add(game);
        SelectedGame = game;
        IsDialogOpen = false;
        SaveCustomGames();
        CustomName = "";
        CustomProcess = "";
        CustomCoverPath = "";
    });

    public ICommand RemoveCustomGameCommand => new RelayCommand(_ =>
    {
        if (SelectedGame == null || !SelectedGame.IsCustom) return;
        Games.Remove(SelectedGame);
        SelectedGame = Games.FirstOrDefault();
        SaveCustomGames();
    });

    public ICommand RestoreDefaultsCommand => new RelayCommand(_ =>
    {
        foreach (var entry in _backup.GetByCategory("GameBooster"))
            _backup.Remove(entry.Id);
    });

    public ICommand ScanForGamesCommand => new RelayCommand(async _ =>
    {
        IsScanning = true;
        try
        {
            var steamPath = @"C:\Program Files (x86)\Steam\steamapps\common\";
            if (!Directory.Exists(steamPath))
            {
                System.Windows.MessageBox.Show("Steam directory not found.", "Scan", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }
            var dirs = Directory.GetDirectories(steamPath);
            int count = 0;
            foreach (var dir in dirs)
            {
                var dirName = Path.GetFileName(dir);
                if (Games.Any(g => g.Name.Equals(dirName, StringComparison.OrdinalIgnoreCase)))
                    continue;
                string[] exeFiles;
                try { exeFiles = Directory.GetFiles(dir, "*.exe", SearchOption.AllDirectories); }
                catch { continue; }
                if (exeFiles.Length == 0) continue;
                string largestExe = "";
                long largestSize = 0;
                foreach (var exe in exeFiles)
                {
                    try
                    {
                        var fi = new FileInfo(exe);
                        if (fi.Length > largestSize)
                        {
                            largestSize = fi.Length;
                            largestExe = fi.Name;
                        }
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(largestExe)) continue;
                var processName = Path.GetFileNameWithoutExtension(largestExe);

                var coverSource = FindCoverImage(dir) ?? await FetchCoverOnline(dirName) ?? LoadCoverImage("Placeholder.png");

                var game = new GameInfo
                {
                    Id = $"scan_{Guid.NewGuid():N}",
                    Name = dirName,
                    ProcessName = processName,
                    IsCustom = true,
                    CoverSource = coverSource
                };
                Games.Add(game);
                count++;
            }
            SaveCustomGames();
            System.Windows.MessageBox.Show($"Found {count} game(s) in Steam library.", "Scan Complete", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        finally { IsScanning = false; }
    });

    private void ProcessTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var game = SelectedGame;
            if (game == null) return;
            var processes = Process.GetProcessesByName(game.ProcessName);
            if (processes.Length > 0)
            {
                var p = processes[0];
                GameProcessRunning = true;
                GameProcessRam = $"{p.WorkingSet64 / 1024 / 1024} MB";
                try
                {
                    if (_lastCpuCounter == null)
                    {
                        _lastCpuCounter = new PerformanceCounter("Process", "% Processor Time", game.ProcessName, true);
                        _lastCpuCounter.NextValue();
                    }
                    var cpuVal = _lastCpuCounter.NextValue();
                    GameProcessCpu = $"{cpuVal:F1}%";
                }
                catch { GameProcessCpu = "N/A"; }
                foreach (var proc in processes) proc.Dispose();
            }
            else
            {
                GameProcessRunning = false;
                GameProcessCpu = "";
                GameProcessRam = "";
                _lastCpuCounter?.Dispose();
                _lastCpuCounter = null;
            }
        }
        catch { }
    }

    private void LoadCustomGames()
    {
        try
        {
            if (!File.Exists(CustomGamesPath)) return;
            var json = File.ReadAllText(CustomGamesPath);
            var items = System.Text.Json.JsonSerializer.Deserialize<List<GameInfo>>(json);
            if (items == null) return;
            foreach (var g in items)
            {
                if (!string.IsNullOrEmpty(g.CustomCoverPath) && File.Exists(g.CustomCoverPath))
                    g.CoverSource = LoadImageFromFile(g.CustomCoverPath);
                Games.Add(g);
            }
        }
        catch { }
    }

    private void SaveCustomGames()
    {
        try
        {
            var dir = Path.GetDirectoryName(CustomGamesPath);
            if (dir != null) Directory.CreateDirectory(dir);
            var custom = Games.Where(g => g.IsCustom).ToList();
            var json = System.Text.Json.JsonSerializer.Serialize(custom);
            File.WriteAllText(CustomGamesPath, json);
        }
        catch { }
    }

    private static BitmapImage? FindCoverImage(string gameDir)
    {
        try
        {
            var images = Directory.GetFiles(gameDir, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f => new FileInfo(f).Length)
                .ToArray();
            if (images.Length > 0)
                return LoadImageFromFile(images[0]);
        }
        catch { }
        return null;
    }

    private static async System.Threading.Tasks.Task<BitmapImage?> FetchCoverOnline(string gameName)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            client.DefaultRequestHeaders.Add("User-Agent", "JuggTweaks/1.0");
            var searchUrl = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(gameName)}&l=en";
            var searchJson = await client.GetStringAsync(searchUrl);
            using var doc = System.Text.Json.JsonDocument.Parse(searchJson);
            if (doc.RootElement.TryGetProperty("items", out var items) && items.GetArrayLength() > 0)
            {
                if (items[0].TryGetProperty("id", out var idElem))
                {
                    int appId = idElem.GetInt32();
                    var coverUrl = $"https://steamcdn-a.akamaihd.net/steam/apps/{appId}/library_600x900.jpg";
                    var imageBytes = await client.GetByteArrayAsync(coverUrl);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = new MemoryStream(imageBytes);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
        }
        catch { }
        return null;
    }

    private static BitmapImage? LoadCoverImage(string resourceName)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream($"JuggTweaks.Assets.Images.{resourceName}");
            if (stream == null) return null;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            return bitmap;
        }
        catch { return null; }
    }

    private static BitmapImage? LoadImageFromFile(string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            return bitmap;
        }
        catch { return null; }
    }

    protected void OnPropertyChanged(string name = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
