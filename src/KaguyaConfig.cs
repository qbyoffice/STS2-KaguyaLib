using System.Text.Json;
using Godot;
using KaguyaLib.ThirdParty;
using MegaCrit.Sts2.Core.Modding;

namespace KaguyaLib;

internal sealed record Toggle(string Label, string? LabelZh, bool Default = true);

internal sealed record ModConfig(
    string Schema,
    int SchemaVersion,
    string ModId,
    string? DisplayNameZh,
    Portraits? Portraits,
    string[]? SkeletonHashes,
    Dictionary<string, JsonElement>? Integrations,
    Dictionary<string, Toggle>? Switches,
    string? SummaryZh = null,
    string? Summary = null,
    ulong? WorkshopId = null,
    string[]? Supports = null,
    string[]? Modes = null)
{
    internal void Validate(string id)
    {
        if (Schema != "kaguya-mod" || SchemaVersion != 1 || ModId != id)
            throw new JsonException("Expected kaguya-mod v1 with matching modId");
        Portraits?.Validate();
        if (SkeletonHashes?.Any(h => string.IsNullOrEmpty(h) || h.Length > 16 || !h.All(Uri.IsHexDigit)) == true)
            throw new JsonException("Invalid skeletonHashes");
        if (Supports?.Any(string.IsNullOrWhiteSpace) == true)
            throw new JsonException("Invalid supports key");
        if (Modes != null && (Modes.Length < 2 || Modes.Any(string.IsNullOrWhiteSpace) ||
                              Modes.Distinct().Count() != Modes.Length))
            throw new JsonException("Invalid modes");
        if (Switches?.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value?.Label)) == true)
            throw new JsonException("Invalid switch");
        if (Switches?.ContainsKey("holidayIcons") == true && Portraits == null)
            throw new JsonException("Missing portraits for holidayIcons");
    }
}

internal sealed class RegisteredMod(Mod mod, ModConfig config, ConfigStorage storage)
{
    private const string SettingsFile = "kaguya-switches.json";
    internal readonly ModConfig Config = config;
    internal readonly Mod Mod = mod;
    private Dictionary<string, bool> _values = new();

    internal void Load()
    {
        try
        {
            if (storage.ReadText(SettingsFile) is { } text)
                _values = JsonSerializer.Deserialize<Dictionary<string, bool>>(text) ?? new Dictionary<string, bool>();
        }
        catch (JsonException ex)
        {
            GD.PushWarning($"[KaguyaLib] {Config.ModId} / {SettingsFile}: {ex.Message}");
        }
    }

    internal bool Supports(string key)
    {
        return Config.Supports?.Contains(key) ?? Config.Integrations?.ContainsKey(key) == true;
    }

    internal bool TryLegacyValue(string key, out bool value)
    {
        return _values.TryGetValue(key, out value);
    }

    internal bool Value(string key, bool fallback = false)
    {
        if (Supports(key) && IntegrationRegistry.Find(key) is { } adapter) return adapter.Value(this);
        return Config.Switches?.GetValueOrDefault(key) is { } toggle
            ? _values.GetValueOrDefault(key, toggle.Default)
            : fallback;
    }

    internal bool Save(string key, bool value)
    {
        if (Config.Switches?.ContainsKey(key) != true) return false;
        var next = new Dictionary<string, bool>(_values) { [key] = value };
        if (!storage.WriteText(SettingsFile, JsonSerializer.Serialize(next))) return false;
        _values = next;
        if (key == "holidayIcons") ApplyPortrait();
        return true;
    }

    internal void ApplyPortrait()
    {
        Config.Portraits?.Apply(Value("holidayIcons", true) ? HolidaySettings.Active : Festival.None);
    }
}

public static class KaguyaConfig
{
    private const string ConfigFile = "data/kaguya-config.json";
    private const string LegacyFile = "data/kaguya-skin.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true
    };

    private static readonly Dictionary<string, RegisteredMod> Registry = new();
    internal static IEnumerable<RegisteredMod> Mods => Registry.Values;

    public static bool IsRegistered(string modId)
    {
        return Registry.ContainsKey(modId);
    }

    public static bool GetSwitch(string modId, string key, bool fallback = false)
    {
        return Registry.GetValueOrDefault(modId)?.Value(key, fallback) ?? fallback;
    }

    public static IntegrationStatus GetIntegrationStatus(string modId, string key)
    {
        return Registry.TryGetValue(modId, out var mod) && mod.Supports(key) &&
               IntegrationRegistry.Find(key) is { } adapter
            ? adapter.Target.Status()
            : IntegrationStatus.Undeclared;
    }

    internal static void Initialize()
    {
        ModManager.OnModDetected += Discover;
        foreach (var mod in ModManager.GetLoadedMods()) Discover(mod);
    }

    private static void Discover(Mod mod)
    {
        if (mod.state != ModLoadState.Loaded || mod.manifest?.id is not { } id ||
            id == ModEntry.Id || IsRegistered(id)) return;
        try
        {
            var storage = ModStorage.For(id);
            ModConfig? config;
            if (storage.PackFileExists(ConfigFile))
            {
                config = JsonSerializer.Deserialize<ModConfig>(storage.ReadPackText(ConfigFile) ?? "", JsonOptions);
            }
            else if (storage.ReadPackText(LegacyFile) is { } legacy)
            {
                var old = JsonSerializer.Deserialize<LegacySkin>(legacy, JsonOptions);
                if (old is not { Schema: "kaguya-skin", SchemaVersion: 1 }) throw new JsonException(LegacyFile);
                config = new ModConfig("kaguya-mod", 1, old.ModId, old.DisplayNameZh,
                    old.Icon == null ? null : new Portraits(old.Icon, old.Christmas, old.LunarNewYear), null, null,
                    null);
            }
            else
            {
                return;
            }

            if (config == null) throw new JsonException("Empty config");
            // Ignore legacy integration labels and defaults, even if the adapter isn't installed.
            if (config.Switches != null)
                foreach (var key in config.Switches.Keys.ToArray())
                    if (config.Integrations?.ContainsKey(key) == true || config.Supports?.Contains(key) == true)
                        config.Switches.Remove(key);
            config.Validate(id);
            if (config.Portraits != null && config.Switches?.ContainsKey("holidayIcons") != true)
            {
                config = config with { Switches = config.Switches ?? new Dictionary<string, Toggle>() };
                config.Switches.Add("holidayIcons", new Toggle("Seasonal portrait", "节日头像"));
            }

            if (config.Portraits != null && Mods.Any(m => m.Config.Portraits?.Icon == config.Portraits.Icon))
                throw new JsonException($"Duplicate portrait path: {config.Portraits.Icon}");
            var entry = new RegisteredMod(mod, config, new ConfigStorage(id));
            entry.Load();
            foreach (var adapter in IntegrationRegistry.All)
                if (entry.Supports(adapter.Key))
                    adapter.ImportPreference(entry);
            entry.ApplyPortrait();
            Registry.Add(id, entry);
            GD.Print($"[KaguyaLib] Registered {id} ({config.Switches?.Count ?? 0} switches)");
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[KaguyaLib] {id} / {ConfigFile}: {ex.Message}");
        }
    }

    private sealed record LegacySkin(
        string Schema,
        int SchemaVersion,
        string ModId,
        string? DisplayNameZh,
        string? Icon,
        string? Christmas,
        string? LunarNewYear);
}
