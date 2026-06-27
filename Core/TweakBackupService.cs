using System.IO;
using System.Text.Json;
using JuggTweaks.Models;

namespace JuggTweaks.Core;

public class TweakBackupService
{
    private readonly string _backupFile;
    private List<TweakEntry> _entries = new();
    private readonly object _lock = new();

    public TweakBackupService()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JuggTweaks");
        Directory.CreateDirectory(dir);
        _backupFile = Path.Combine(dir, "backup.json");
        Load();
    }

    public IReadOnlyList<TweakEntry> Entries
    {
        get { lock (_lock) return _entries.ToList(); }
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_backupFile))
            {
                var json = File.ReadAllText(_backupFile);
                _entries = JsonSerializer.Deserialize<List<TweakEntry>>(json) ?? new List<TweakEntry>();
            }
        }
        catch { _entries = new List<TweakEntry>(); }
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_entries, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_backupFile, json);
        }
        catch { }
    }

    public void Add(TweakEntry entry)
    {
        lock (_lock)
        {
            _entries.RemoveAll(e => e.Id == entry.Id);
            _entries.Add(entry);
            Save();
        }
    }

    public bool Remove(string id)
    {
        lock (_lock)
        {
            var count = _entries.RemoveAll(e => e.Id == id);
            if (count > 0) Save();
            return count > 0;
        }
    }

    public TweakEntry? Find(string id)
    {
        lock (_lock) return _entries.FirstOrDefault(e => e.Id == id);
    }

    public List<TweakEntry> GetByCategory(string category)
    {
        lock (_lock) return _entries.Where(e => e.Category == category).ToList();
    }

    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
            Save();
        }
    }

    public bool IsApplied(string id)
    {
        lock (_lock) return _entries.Any(e => e.Id == id);
    }
}
