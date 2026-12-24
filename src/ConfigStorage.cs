using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace KaguyaLib;

// A single directory per mod, shared by all accounts and game branches.
internal sealed class ConfigStorage
{
    private readonly string _id;
    private readonly string _directory;
    private static string Root => ProjectSettings.GlobalizePath("user://kaguya.config/kaguya.lib");
    private static string PreviousRoot => ProjectSettings.GlobalizePath("user://kaguya.config/Kaguya.lib");

    internal ConfigStorage(string id)
    {
        _id = id;
        var name = FolderName(id);
        // The old "mod-" prefix used to protect Windows device names.
        if (name.ToUpperInvariant() is "CON" or "PRN" or "AUX" or "NUL" ||
            name.Length == 4 && name[3] is >= '0' and <= '9' &&
            name[..3].ToUpperInvariant() is "COM" or "LPT")
            name = "~" + name;
        _directory = Path.Combine(Root, name);
    }

    private static string FolderName(string id) =>
        id.Length is > 0 and <= 100 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? id : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id)));

    internal static string? ReadLegacy(string id, string name)
    {
        try
        {
            var account = UserDataPathProvider.GetAccountScopedBasePath("")["user://".Length..];
            var path = Path.Combine(PreviousRoot, account, "mod-" + FolderName(id), name);
            return File.Exists(path) ? File.ReadAllText(path) : ModStorage.For(id).ReadText(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return null;
        }
    }

    internal string? ReadText(string name, string? legacyLibFile = null)
    {
        var path = Path.Combine(_directory, name);
        try
        {
            if (File.Exists(path)) return File.ReadAllText(path);
            // On case-sensitive filesystems the previous shared directory is distinct.
            var previous = Path.Combine(PreviousRoot, Path.GetFileName(_directory), name);
            var legacy = File.Exists(previous) ? File.ReadAllText(previous)
                : legacyLibFile == null ? ReadLegacy(_id, name) : ReadLegacy(ModEntry.Id, legacyLibFile);
            if (legacy == null) return null;
            WriteText(name, legacy, overwrite: false);
            return File.Exists(path) ? File.ReadAllText(path) : legacy;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return null;
        }
    }

    internal bool WriteText(string name, string text, bool overwrite = true)
    {
        var path = Path.Combine(_directory, name);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(_directory);
            try
            {
                File.WriteAllText(temp, text);
                File.Move(temp, path, overwrite);
            }
            finally
            {
                File.Delete(temp);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"[KaguyaLib] {name}: {ex.Message}");
            return false;
        }
    }
}
