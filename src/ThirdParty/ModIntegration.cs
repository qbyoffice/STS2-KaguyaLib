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
    private string FileName => $"{Key}.json";
    internal bool Enabled => _settings?.Enabled ?? Master.Default;

    internal IEnumerable<RegisteredMod> Participants => KaguyaConfig.Mods.Where(m => m.Supports(Key));

    internal virtual string Note(bool zh)
    {
        return string.Empty;
    }

    internal abstract void Install(Harmony harmony);

    internal virtual bool? LegacyMaster()
    {
        return null;
    }

    internal void Load()
    {
        try
        {
            _storage = new ConfigStorage(Target.ModId);
            if (_storage.ReadText(FileName, $"third-party/{FileName}") is { } text &&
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

        var previous = LegacyMaster();
        _settings = new Settings(previous ?? Master.Default, new Dictionary<string, bool>());
        if (previous.HasValue)
            _storage.WriteText(FileName, JsonSerializer.Serialize(_settings), overwrite: false);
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
