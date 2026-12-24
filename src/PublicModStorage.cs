#if STS2_PUBLIC
using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace KaguyaLib;

// Public 0.111.1 predates the game's ModStorage API.
internal sealed class ModStorage
{
    private readonly string _pack;
    private readonly string _directory;

    private ModStorage(string id)
    {
        _pack = $"res://{id}/";
        // Use the same account and folder layout as 0.115 so branch changes keep preferences.
        var account = ProjectSettings.GlobalizePath(UserDataPathProvider.GetAccountScopedBasePath("mod_data"));
        var prefix = new string(id.ToLowerInvariant().Take(32)
            .Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_').ToArray());
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id));
        _directory = Path.Combine(account, $"{prefix}-{Convert.ToHexStringLower(hash, 0, 8)}", "data");
    }

    internal static ModStorage For(string id) => new(id);
    internal bool PackFileExists(string path) => Godot.FileAccess.FileExists(_pack + path);
    internal string? ReadPackText(string path) => PackFileExists(path)
        ? Godot.FileAccess.GetFileAsString(_pack + path) : null;
    internal byte[]? ReadPackBytes(string path) => PackFileExists(path)
        ? Godot.FileAccess.GetFileAsBytes(_pack + path) : null;
    internal T Load<T>(string path) where T : Resource => ResourceLoader.Load<T>(_pack + path);

    internal string? ReadText(string name)
    {
        var path = Path.Combine(_directory, name);
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return null;
        }
    }
}
#endif
