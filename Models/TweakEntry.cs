using System.Text.Json.Serialization;

namespace JuggTweaks.Models;

public class TweakEntry
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("originalValue")] public string OriginalValue { get; set; } = "";
    [JsonPropertyName("appliedAt")] public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    [JsonPropertyName("type")] public string Type { get; set; } = "Registry";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("registryKey")] public string RegistryKey { get; set; } = "";
    [JsonPropertyName("valueName")] public string ValueName { get; set; } = "";
    [JsonPropertyName("restoreType")] public string RestoreType { get; set; } = "DWord";

    public static TweakEntry Registry(string id, string name, string key, string valueName, string originalValue, string category, string restoreType = "DWord")
    {
        return new TweakEntry
        {
            Id = id,
            Name = name,
            RegistryKey = key,
            ValueName = valueName,
            OriginalValue = originalValue,
            Category = category,
            Type = "Registry",
            RestoreType = restoreType,
            AppliedAt = DateTime.UtcNow
        };
    }

    public static TweakEntry Service(string id, string name, string serviceName, string originalValue, string category)
    {
        return new TweakEntry
        {
            Id = id,
            Name = name,
            RegistryKey = serviceName,
            OriginalValue = originalValue,
            Category = category,
            Type = "Service",
            AppliedAt = DateTime.UtcNow
        };
    }

    public static TweakEntry PowerCfg(string id, string name, string originalValue, string category)
    {
        return new TweakEntry
        {
            Id = id,
            Name = name,
            RegistryKey = "PowerCfg",
            OriginalValue = originalValue,
            Category = category,
            Type = "PowerCfg",
            AppliedAt = DateTime.UtcNow
        };
    }

    public static TweakEntry Process(string id, string name, string processName, string category)
    {
        return new TweakEntry
        {
            Id = id,
            Name = name,
            RegistryKey = processName,
            OriginalValue = "killed",
            Category = category,
            Type = "Process",
            AppliedAt = DateTime.UtcNow
        };
    }
}
