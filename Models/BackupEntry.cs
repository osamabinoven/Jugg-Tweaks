namespace JuggTweaks.Models;

public class BackupEntry
{
    public string Id { get; set; } = string.Empty;
    public string TweakName { get; set; } = string.Empty;
    public string RegistryKey { get; set; } = string.Empty;
    public string ValueName { get; set; } = string.Empty;
    public string OriginalValue { get; set; } = string.Empty;
    public string ValueType { get; set; } = "String";
    public DateTime AppliedAt { get; set; }
    public bool Reverted { get; set; }
}

public class BackupStore
{
    public List<BackupEntry> Entries { get; set; } = new();
    public string AppVersion { get; set; } = "1.0.0";
    public DateTime LastModified { get; set; }
}
