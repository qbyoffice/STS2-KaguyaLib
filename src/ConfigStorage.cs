using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace KaguyaLib;

// Both game branches share the same preferences. Pack resources still use ModStorage.
internal sealed class ConfigStorage
{
    private readonly string _id;
    private readonly string _directory;

    internal ConfigStorage(string id)
    {
        _id = id;
        var account = UserDataPathProvider.GetAccountScopedBasePath("")["user://".Length..];
        var root = ProjectSettings.GlobalizePath("user://kaguya.config/Kaguya.lib");
        // A manifest ID must never be interpreted as a path or Windows device name.
        var name = id.Length is > 0 and <= 100 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? id : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id)));
        _directory = Path.Combine(root, account, "mod-" + name);
    }

    internal string? ReadText(string name)
    {
        var path = Path.Combine(_directory, name);
        try
        {
            if (File.Exists(path)) return File.ReadAllText(path);
            var legacy = ModStorage.For(_id).ReadText(name);
            if (legacy != null) WriteText(name, legacy);
            return legacy;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return null;
        }
    }

    internal bool WriteText(string name, string text)
    {
        var path = Path.Combine(_directory, name);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", text);
            File.Move(path + ".tmp", path, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return false;
        }
    }
}
