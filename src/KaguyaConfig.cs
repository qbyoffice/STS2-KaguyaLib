using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace KaguyaLib;

public enum IntegrationStatus { Undeclared, Missing, WorkshopFolder, LocalInstalled, WorkshopInstalled, LocalLoaded, WorkshopLoaded }

internal sealed record Integration(string ModId, ulong? WorkshopId)
{
    internal IntegrationStatus Status()
    {
        var found = IntegrationStatus.Missing;
        foreach (var mod in ModManager.Mods)
        {
            if (mod.manifest?.id != ModId) continue;
            if (mod.modSource == ModSource.ModsDirectory)
            {
                if (mod.state == ModLoadState.Loaded) return IntegrationStatus.LocalLoaded;
                found = IntegrationStatus.LocalInstalled;
            }
            else if (mod.modSource == ModSource.SteamWorkshop &&
                     (WorkshopId == null || mod.workshopId == WorkshopId))
            {
                if (mod.state == ModLoadState.Loaded) return IntegrationStatus.WorkshopLoaded;
                found = IntegrationStatus.WorkshopInstalled;
            }
        }
        if (found != IntegrationStatus.Missing || WorkshopId == null) return found;
        var game = Path.GetDirectoryName(OS.GetExecutablePath());
        var steamApps = game == null ? null : Directory.GetParent(game)?.Parent;
        return steamApps != null && Directory.Exists(Path.Combine(steamApps.FullName,
            "workshop", "content", "2868840", WorkshopId.Value.ToString()))
            ? IntegrationStatus.WorkshopFolder : IntegrationStatus.Missing;
    }
}

internal sealed record Toggle(string Label, string? LabelZh, bool Default = true);

internal sealed record ModConfig(string Schema, int SchemaVersion, string ModId, string? DisplayNameZh,
    Portraits? Portraits, string[]? SkeletonHashes, Dictionary<string, Integration>? Integrations,
    Dictionary<string, Toggle>? Switches, string? SummaryZh = null, string? Summary = null, ulong? WorkshopId = null)
{
    internal void Validate(string id)
    {
        if (Schema != "kaguya-mod" || SchemaVersion != 1 || ModId != id)
            throw new JsonException("Expected kaguya-mod v1 with matching modId");
        Portraits?.Validate();
        if (SkeletonHashes?.Any(h => string.IsNullOrEmpty(h) || h.Length > 16 || !h.All(Uri.IsHexDigit)) == true)
            throw new JsonException("Invalid skeletonHashes");
        if (Integrations?.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value?.ModId)
                || p.Value.ModId == id || p.Value.WorkshopId == 0) == true)
            throw new JsonException("Invalid integration");
        if (Switches?.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value?.Label)) == true)
            throw new JsonException("Invalid switch");
        if (Switches?.ContainsKey("holidayIcons") == true && Portraits == null ||
            Switches?.ContainsKey("santaHats") == true && Integrations?.ContainsKey("santaHats") != true)
            throw new JsonException("Missing portraits or santaHats integration for declared switch");
    }
}

internal sealed class RegisteredMod(Mod mod, ModConfig config, ModStorage storage)
{
    private const string SettingsFile = "kaguya-switches.json";
    internal readonly Mod Mod = mod;
    internal readonly ModConfig Config = config;
    private Dictionary<string, bool> _values = new();

    internal void Load()
    {
        try
        {
            if (storage.ReadText(SettingsFile) is { } text)
                _values = JsonSerializer.Deserialize<Dictionary<string, bool>>(text) ?? new();
        }
        catch (JsonException ex)
        {
            GD.PushWarning($"[KaguyaLib] {Config.ModId} / {SettingsFile}: {ex.Message}");
        }
    }

    internal bool Value(string key, bool fallback = false) =>
        Config.Switches?.GetValueOrDefault(key) is { } toggle
            ? _values.GetValueOrDefault(key, toggle.Default) : fallback;

    internal bool Save(string key, bool value)
    {
        if (Config.Switches?.ContainsKey(key) != true) return false;
        var next = new Dictionary<string, bool>(_values) { [key] = value };
        if (!storage.WriteText(SettingsFile, JsonSerializer.Serialize(next))) return false;
        _values = next;
        if (key == "holidayIcons") ApplyPortrait();
        return true;
    }

    internal void ApplyPortrait() =>
        Config.Portraits?.Apply(Value("holidayIcons", true) ? HolidaySettings.Active : Festival.None);
}

/// <summary>Read declared switches and optional mod availability after mod initialization.</summary>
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
    public static bool IsRegistered(string modId) => Registry.ContainsKey(modId);
    public static bool GetSwitch(string modId, string key, bool fallback = false) =>
        Registry.GetValueOrDefault(modId)?.Value(key, fallback) ?? fallback;
    public static IntegrationStatus GetIntegrationStatus(string modId, string key) =>
        Registry.GetValueOrDefault(modId)?.Config.Integrations?.GetValueOrDefault(key)?.Status()
        ?? IntegrationStatus.Undeclared;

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
                config = new("kaguya-mod", 1, old.ModId, old.DisplayNameZh,
                    old.Icon == null ? null : new(old.Icon, old.Christmas, old.LunarNewYear), null, null, null);
            }
            else return;

            if (config == null) throw new JsonException("Empty config");
            config.Validate(id);
            if (config.Portraits != null && config.Switches?.ContainsKey("holidayIcons") != true)
            {
                config = config with { Switches = config.Switches ?? new() };
                config.Switches.Add("holidayIcons", new Toggle("Seasonal portrait", "节日头像"));
            }
            if (config.Portraits != null && Mods.Any(m => m.Config.Portraits?.Icon == config.Portraits.Icon))
                throw new JsonException($"Duplicate portrait path: {config.Portraits.Icon}");
            var entry = new RegisteredMod(mod, config, storage);
            entry.Load();
            entry.ApplyPortrait();
            Registry.Add(id, entry);
            GD.Print($"[KaguyaLib] Registered {id} ({config.Switches?.Count ?? 0} switches)");
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[KaguyaLib] {id} / {ConfigFile}: {ex.Message}");
        }
    }

    private sealed record LegacySkin(string Schema, int SchemaVersion, string ModId, string? DisplayNameZh,
        string? Icon, string? Christmas, string? LunarNewYear);
}
