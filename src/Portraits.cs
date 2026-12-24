using System.Text.Json;
using Godot;

namespace KaguyaLib;

internal sealed record Portraits(string Icon, string? Christmas, string? LunarNewYear)
{
    private Texture2D? _original;

    // The game caches this path, and some scenes bind it directly. Keep the wrapper stable.
    private AtlasTexture? _wrapper;

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Icon) || new[] { Icon, Christmas, LunarNewYear }.Any(p => p != null &&
                (!p.StartsWith("res://images/ui/top_panel/character_icon_", StringComparison.Ordinal) ||
                 !p.EndsWith(".png", StringComparison.Ordinal) || p.Contains(".."))))
            throw new JsonException("Invalid portrait path");
    }

    internal string? PathFor(Festival festival)
    {
        return festival switch
        {
            Festival.Christmas => Christmas,
            Festival.LunarNewYear => LunarNewYear,
            _ => Icon
        };
    }

    private Texture2D? TextureFor(Festival festival)
    {
        if (festival != Festival.None && PathFor(festival) is { } path &&
            ResourceLoader.Exists(path) && ResourceLoader.Load<Texture2D>(path) is { } texture)
            return texture;
        return _original;
    }

    internal void Apply(Festival festival)
    {
        if (_wrapper == null)
        {
            if (!ResourceLoader.Exists(Icon)) return;
            _original = ResourceLoader.Load<Texture2D>(Icon, cacheMode: ResourceLoader.CacheMode.Ignore);
            if (_original == null) return;
            _wrapper = new AtlasTexture { Atlas = _original };
            _wrapper.TakeOverPath(Icon);
        }

        _wrapper.Atlas = TextureFor(festival);
    }
}