using System.Text.Json;
using Godot;
using KaguyaLib.ThirdParty;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using static KaguyaLib.MenuStyle;

namespace KaguyaLib;

internal sealed partial class KaguyaMenu : NSubmenu
{
    private readonly List<(RegisteredMod Mod, Button Icon, Button Card, Control Page)> _pages = new();
    private readonly Dictionary<string, Texture2D?> _textures = new();
    private readonly KaguyaThirdPartyPanel _thirdParty = new();
    private NBackButton _back = null!;
    private Control _view = null!;
    private RegisteredMod? _selected;
    private static bool Zh => ModEntry.Chinese;
    protected override Control InitialFocusedControl => _back;
    private T Ui<T>(string name) where T : Node => _view.GetNode<T>("%" + name);
    private Label _message => Ui<Label>("Message");
    private Label _title => Ui<Label>("ModTitle");
    private Label _version => Ui<Label>("ModVersion");
    private Label _summary => Ui<Label>("Summary");

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _view = Scene<Control>("kaguyalibray");
        _view.SetMeta("live", true);
        foreach (var name in new[] { "PreviewIcon", "Examples", "PreviewHeading", "PreviewSwitch" })
            Ui<Node>(name).Free();
        var storage = new ConfigStorage(ModEntry.Id);
        const string preferences = "overview.json";
        if (storage.ReadText(preferences) is { } json)
        {
            try
            {
                var values = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (values != null)
                    _view.SetMeta("overview_preferences", new Godot.Collections.Dictionary<string, string>(values));
            }
            catch (JsonException ex)
            {
                GD.PushWarning($"[KaguyaLib] {preferences}: {ex.Message}");
            }
        }
        _view.Connect("save_overview", Callable.From<string>(data =>
        {
            var ok = storage.WriteText(preferences, data);
            _message.Text = ok ? Zh ? "总览偏好已保存" : "View saved" : Zh ? "无法保存" : "Could not save";
        }));
        AddChild(_view);
        Ui<Label>("Version").Text = $"v{ModEntry.Version}";
        Bind("ModTab", Zh ? "模组设置" : "Mod settings", () => ShowThirdParty(false));
        Bind("ThirdTab", Zh ? "第三方设置" : "Integrations", () => ShowThirdParty(true));
        Bind("OpenLog", Zh ? "打开本地日志" : "Open log", () => OpenLocal(LogPath()));
        Bind("OpenFolder", Zh ? "打开模组目录" : "Mod folder", () => OpenLocal(ModPath()));
        Bind("Workshop", Zh ? "创意工坊页面" : "Workshop", () =>
        {
            if (WorkshopUrl() is { } url) Open(url);
        });
        var expand = Ui<Button>("ExpandMods");
        void Hint(bool open) => expand.TooltipText = Zh ? open ? "收起模组总览" : "展开模组总览"
            : open ? "Close overview" : "Show all mods";
        expand.Toggled += Hint;
        Hint(false);
        Ui<Control>("ThirdContent").AddChild(_thirdParty);
        _thirdParty.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        foreach (var mod in KaguyaConfig.Mods.OrderBy(m => m.Config.ModId))
        {
            var icon = AddItem(mod, false);
            var card = AddItem(mod, true);
            var page = CreateOptions(mod);
            page.Hide();
            Ui<VBoxContainer>("Options").AddChild(page);
            _pages.Add((mod, icon, card, page));
        }
        _view.Call("setup_overview");
        expand.Disabled = _pages.Count == 0;
        _back = ResourceLoader.Load<PackedScene>("res://scenes/ui/back_button.tscn").Instantiate<NBackButton>();
        _back.Name = "BackButton";
        AddChild(_back);
        ConnectSignals();
    }

    private void Bind(string name, string label, Action action)
    {
        var button = Ui<Button>(name);
        button.Text = label;
        button.Pressed += action;
    }

    private Button AddItem(RegisteredMod mod, bool card)
    {
        var item = Scene<Button>(card ? "mod_card" : "mod_icon");
        item.Name = $"Mod{_pages.Count}";
        item.TooltipText = DisplayName(mod);
        item.GetNode<TextureRect>("Icon").Texture = CoverFor(mod) ?? Ui<TextureRect>("Watermark").Texture;
        if (card)
        {
            item.GetNode<Label>("Title").Text = DisplayName(mod);
            item.SetMeta("author", string.IsNullOrWhiteSpace(mod.Mod.manifest?.author) ? "—" : mod.Mod.manifest.author);
            if (Directory.Exists(mod.Mod.path))
            {
                item.SetMeta("added", Directory.GetCreationTimeUtc(mod.Mod.path).Ticks);
                var pack = Path.Combine(mod.Mod.path, mod.Config.ModId + ".pck");
                item.SetMeta("updated", File.Exists(pack) ? File.GetLastWriteTimeUtc(pack).Ticks
                    : Directory.GetLastWriteTimeUtc(mod.Mod.path).Ticks);
            }
        }
        item.Pressed += () =>
        {
            Ui<Button>("ExpandMods").ButtonPressed = false;
            SelectMod(!card && _selected == mod ? null : mod);
            if (card)
                Ui<ScrollContainer>("RailScroll").EnsureControlVisible(_pages.First(p => p.Mod == mod).Icon);
        };
        Ui<Container>(card ? "Grid" : "Icons").AddChild(item);
        return item;
    }

    private void ShowThirdParty(bool show)
    {
        Ui<Button>("ModTab").SetPressedNoSignal(!show);
        Ui<Button>("ThirdTab").SetPressedNoSignal(show);
        Ui<Control>("Body").Visible = !show;
        Ui<Control>("ThirdParty").Visible = show;
        _message.Text = "";
        if (show) _thirdParty.Refresh();
    }

    internal static string DisplayName(RegisteredMod mod)
    {
        return Zh && !string.IsNullOrWhiteSpace(mod.Config.DisplayNameZh)
            ? mod.Config.DisplayNameZh
            : mod.Mod.manifest?.name ?? mod.Config.ModId;
    }

    private void SelectMod(RegisteredMod? mod)
    {
        _selected = mod;
        _message.Text = "";
        Ui<ScrollContainer>("Settings").Visible = mod != null;
        Ui<Control>("Watermark").Visible = mod == null;
        foreach (var entry in _pages)
        {
            entry.Icon.ButtonPressed = entry.Mod == mod;
            entry.Card.ButtonPressed = entry.Mod == mod;
            entry.Page.Visible = entry.Mod == mod;
        }

        Ui<ScrollContainer>("Settings").ScrollVertical = 0;
        Ui<ScrollContainer>("Details").ScrollVertical = 0;
        Ui<Button>("OpenFolder").TooltipText = ModPath();
        Ui<Button>("Workshop").Visible = WorkshopUrl() != null;
        var cover = Ui<TextureRect>("Cover");
        cover.Texture = mod == null ? null : CoverFor(mod);
        cover.Visible = cover.Texture != null;
        _view.Call("layout_details", cover.Visible);
        _version.Visible = mod != null;
        if (mod == null)
        {
            _title.Text = Zh ? "模组设置" : "Mod settings";
            _title.AddThemeFontSizeOverride("font_size", 36);
            _title.TooltipText = "";
            _summary.Text = _pages.Count == 0
                ? Zh ? "当前没有加载已接入的模组。" : "No connected mods are loaded."
                : Zh
                    ? "从左侧列表选择模组。"
                    : "Open the list on the left and select a mod.";
            return;
        }

        var manifest = mod.Mod.manifest!;
        _title.Text = DisplayName(mod);
        _title.TooltipText = _title.Text;
        var font = _title.GetThemeFont("font");
        var size = 36;
        while (size > 22 && font.GetStringSize(_title.Text, fontSize: size).X > 392) size--;
        _title.AddThemeFontSizeOverride("font_size", size);
        _version.Text = string.Join("    ", new[] { manifest.version, manifest.author }
            .Where(t => !string.IsNullOrWhiteSpace(t) && t != "null"));
        _version.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var summary = (Zh ? mod.Config.SummaryZh : null) ?? mod.Config.Summary ?? manifest.description;
        _summary.Text = string.IsNullOrWhiteSpace(summary) ? Zh ? "暂无本地简介" : "No local description." : summary.Trim();
    }

    private Texture2D? CoverFor(RegisteredMod mod)
    {
        var id = mod.Config.ModId;
        if (_textures.TryGetValue(id, out var texture)) return texture;
        var official = $"res://{id}/mod_image.png";
        if (ResourceLoader.Exists(official) && ResourceLoader.Load<Texture2D>(official) is { } imageTexture)
            return _textures[id] = imageTexture;
        // Older packs shipped a private cover under data/.
        const string path = "data/cover.png";
        var storage = ModStorage.For(id);
        // Exported textures use an import remap. A pack may also contain a raw PNG.
        if (storage.PackFileExists(path + ".import") || storage.PackFileExists(path + ".remap"))
            return _textures[id] = storage.Load<Texture2D>(path);
        var bytes = storage.ReadPackBytes(path);
        if (bytes != null)
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(bytes) == Error.Ok)
            {
                image.GenerateMipmaps();
                texture = ImageTexture.CreateFromImage(image);
            }
        }

        return _textures[id] = texture;
    }

    private static string LogPath()
    {
        var args = OS.GetCmdlineArgs();
        var index = Array.IndexOf(args, "--log-file");
        if (index >= 0 && index + 1 < args.Length &&
            args[index + 1].EndsWith(".log", StringComparison.OrdinalIgnoreCase)
            && File.Exists(args[index + 1])) return args[index + 1];
        var logs = ProjectSettings.GlobalizePath("user://logs");
        var file = Path.Combine(logs, "godot.log");
        return File.Exists(file) ? file : logs;
    }

    private string ModPath()
    {
        return _selected?.Mod.path ??
               Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "mods");
    }

    private string? WorkshopUrl()
    {
        return (_selected?.Mod.workshopId ?? _selected?.Config.WorkshopId) is > 0 and ulong id
            ? $"https://steamcommunity.com/sharedfiles/filedetails/?id={id}"
            : null;
    }

    private void OpenLocal(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
            Open(new Uri(Path.GetFullPath(path)).AbsoluteUri);
        else
            _message.Text = Zh ? "找不到本地路径" : "Local path unavailable";
    }

    private void Open(string uri)
    {
        _message.Text = OS.ShellOpen(uri) == Error.Ok ? "" : Zh ? "打开失败" : "Could not open";
    }

    private static Control CreateOptions(RegisteredMod mod)
    {
        var list = Stack<VBoxContainer>(42);
        var error = TextLine(27, ErrorText, Zh ? "无法保存设置，已恢复原值。" : "Could not save settings. Previous values restored.");
        error.Hide();
        list.AddChild(error);
        if (mod.Config.Modes is { } modes)
            AddModes(list, mod, modes, error);
        if (mod.Config.Modes != null && mod.Config.Switches?.Count > 0) list.AddChild(Rule());
        if (mod.Config.Switches != null)
            foreach (var (key, toggle) in mod.Config.Switches)
            {
                var label = Zh ? toggle.LabelZh ?? toggle.Label : toggle.Label;
                var button = AddToggle(list, label);
                button.SetMeta("key", key);
                SetSwitch(button, mod.Value(key));
                button.Toggled += enabled =>
                {
                    error.Visible = !mod.Save(key, enabled);
                    SetSwitch(button, mod.Value(key));
                };
            }

        if (list.GetChildCount() == 1)
            list.AddChild(TextLine(30, Muted, IntegrationRegistry.All.Any(a => mod.Supports(a.Key))
                ? Zh ? "此模组的联动选项位于第三方设置。" : "See Third-party settings for integrations."
                : Zh
                    ? "此模组没有独立设置。"
                    : "No individual settings."));
        return list;
    }

    private static void AddModes(VBoxContainer list, RegisteredMod mod, string[] modes, Label error)
    {
        // The declaring mod owns its save format. Bind only to its own assembly.
        var provider = mod.Mod.assemblies.Select(a => a.GetType("KaguyaOptions")).FirstOrDefault(t => t != null);
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Public |
                                                     System.Reflection.BindingFlags.Static;
        var getter = provider?.GetMethod("ReadMode", flags, Type.EmptyTypes);
        var setter = provider?.GetMethod("WriteMode", flags, [typeof(int)]);
        if (getter?.ReturnType != typeof(int) || setter?.ReturnType != typeof(void))
        {
            list.AddChild(TextLine(30, Muted, Zh ? "请更新此模组以启用模式选择。" : "Update this mod to select a mode."));
            return;
        }

        var read = getter.CreateDelegate<Func<int>>();
        var write = setter.CreateDelegate<Action<int>>();
        var selector = AddModeSelector(list, Zh ? "外观设置" : "Appearance", modes);
        void Refresh()
        {
            try
            {
                var current = read();
                selector.Call("select_index", current >= 0 && current < modes.Length ? current : -1);
            }
            catch (Exception ex)
            {
                selector.Call("select_index", -1);
                GD.PushWarning($"[KaguyaLib] {mod.Config.ModId} mode: {ex.Message}");
            }
        }

        selector.Connect("picked", Callable.From<int>(index =>
        {
            try
            {
                write(index);
                error.Hide();
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[KaguyaLib] {mod.Config.ModId} mode: {ex.Message}");
                error.Show();
            }
            Refresh();
        }));
        list.VisibilityChanged += () =>
        {
            if (selector.IsNodeReady() && list.IsVisibleInTree()) Refresh();
        };
    }

    public override void OnSubmenuOpened()
    {
        ShowThirdParty(false);
        _view.Call("reset_drawer");
        Ui<Button>("ExpandMods").TooltipText = Zh ? "展开模组总览" : "Show all mods";
        Ui<ScrollContainer>("RailScroll").ScrollVertical = 0;
        Ui<ScrollContainer>("Overview").ScrollVertical = 0;
        SelectMod(null);
    }
}
