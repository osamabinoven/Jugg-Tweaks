using System.IO;

namespace JuggTweaks.Core;

public enum LogLevel { INFO, WARN, ERROR }

public class Logger : IDisposable
{
    private static Logger? _instance;
    private readonly string _logDir;
    private readonly string _logFile;
    private readonly object _lock = new();
    private long _bytesWritten;
    private const long MaxSize = 5L * 1024 * 1024;
    private int _rotation;

    public Logger()
    {
        _instance = this;
        _logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JuggTweaks", "logs");
        Directory.CreateDirectory(_logDir);
        _logFile = Path.Combine(_logDir, $"jugg_{DateTime.Now:yyyy-MM-dd}.log");
        Write(LogLevel.INFO, "Logger initialized");
    }

    public static void Log(LogLevel level, string message)
    {
        _instance?.Write(level, message);
    }

    public static void Info(string message) => Log(LogLevel.INFO, message);
    public static void Warn(string message) => Log(LogLevel.WARN, message);
    public static void Error(string message) => Log(LogLevel.ERROR, message);

    private void Write(LogLevel level, string message)
    {
        lock (_lock)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}";
            try
            {
                if (_bytesWritten >= MaxSize)
                {
                    _rotation++;
                    var archived = Path.Combine(_logDir, $"jugg_{DateTime.Now:yyyy-MM-dd}_{_rotation}.log");
                    if (File.Exists(_logFile))
                        File.Move(_logFile, archived, true);
                    _bytesWritten = 0;
                }
                File.AppendAllText(_logFile, line);
                _bytesWritten += line.Length;
            }
            catch { }
        }
    }

    public void Dispose() { _instance = null; }
}
