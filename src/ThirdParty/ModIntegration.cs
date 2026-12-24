using System.Text.Json;
using Godot;
using HarmonyLib;

namespace KaguyaLib.ThirdParty;

internal abstract class ModIntegration
{
    private Settings? _settings;
    private ConfigStorage _storage = null!;
    internal abstract string Key { get; }
    internal abstract Integration Target { get; }
    internal abstract Toggle Master { get; }
    internal abstract Toggle PerMod { get; }
    private string FileName => $"third-party/{Key}.json";
    internal bool Enabled => _settings?.Enabled ?? Master.Default;

    internal IEnumerable<RegisteredMod> Participants => KaguyaConfig.Mods.Where(m => m.Supports(Key));

    internal virtual string Note(bool zh)
    {
        return string.Empty;
    }

    internal abstract void Install(Harmony harmony);

    internal virtual bool LegacyMaster()
    {
        return Master.Default;
    }

    internal void Load()
    {
        try
        {
            _storage = new ConfigStorage(ModEntry.Id);
            if (_storage.ReadText(FileName) is { } text &&
                JsonSerializer.Deserialize<Settings>(text) is { Mods: not null } saved)
            {
                _settings = saved;
                return;
            }
        }
        catch (JsonException ex)
        {
            GD.PushWarning($"[KaguyaLib] {FileName}: {ex.Message}");
        }

        _settings = new Settings(LegacyMaster(), new Dictionary<string, bool>());
    }

    internal void ImportPreference(RegisteredMod mod)
    {
        if (_settings!.Mods.ContainsKey(mod.Config.ModId) || !mod.TryLegacyValue(Key, out var value)) return;
        if (!SaveMod(mod, value))
        {
            _settings.Mods[mod.Config.ModId] = value;
            GD.PushWarning($"[KaguyaLib] Could not migrate {Key} for {mod.Config.ModId}");
        }
    }

    internal bool Value(RegisteredMod mod)
    {
        return _settings!.Mods.GetValueOrDefault(mod.Config.ModId, PerMod.Default);
    }

    internal bool SaveMaster(bool enabled)
    {
        return Save(_settings! with { Enabled = enabled });
    }

    internal bool SaveMod(RegisteredMod mod, bool enabled)
    {
        return Save(_settings! with
        {
            Mods = new Dictionary<string, bool>(_settings.Mods) { [mod.Config.ModId] = enabled }
        });
    }

    private bool Save(Settings next)
    {
        if (!_storage.WriteText(FileName, JsonSerializer.Serialize(next))) return false;
        _settings = next;
        return true;
    }

    private sealed record Settings(bool Enabled, Dictionary<string, bool> Mods);
}
