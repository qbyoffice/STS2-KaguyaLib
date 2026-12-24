using Godot;
using KaguyaLib.ThirdParty;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using static KaguyaLib.MenuStyle;

namespace KaguyaLib;

internal sealed partial class KaguyaMenu : NSubmenu
{
    private readonly TextureRect _cover = new()
    {
        Name = "Cover", ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore
    };

    private readonly ScrollContainer _details = Scroll();
    private readonly Label _diagnostics = TextLine(25, Ink);
    private readonly VBoxContainer _list = Stack<VBoxContainer>(6);
    private readonly Label _message = TextLine(19, "733c40");
    private readonly VBoxContainer _options = Stack<VBoxContainer>(14);
    private readonly List<(RegisteredMod Mod, Button Button, Control Page)> _pages = new();
    private readonly ScrollContainer _settings = Scroll();
    private readonly Label _summary = TextLine(24, Ink);
    private readonly Dictionary<string, Texture2D?> _textures = new();
    private readonly ThirdPartyPanel _thirdParty = new();
    private readonly Label _title = TextLine(36, Ink);
    private readonly Label _version = TextLine(22, Muted);
    private NBackButton _back = null!;
    private Control _body = null!, _tabs = null!;
    private Button _expand = null!, _folder = null!, _workshop = null!;
    private Texture2D? _logo;
    private Button _normalTab = null!, _thirdTab = null!;
    private RegisteredMod? _selected;
    private Control _watermark = null!, _drawer = null!, _sidebar = null!, _coverPanel = null!, _strip = null!;
    private static bool Zh => ModEntry.Chinese;
    internal bool ShowDiagnostics { get; set; }
    protected override Control InitialFocusedControl => _back;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (ResourceLoader.Exists(ModEntry.IconPath))
            _logo = ResourceLoader.Load<Texture2D>(ModEntry.IconPath);

        var frame = Stack<VBoxContainer>();
        frame.Name = "Library";
        frame.AnchorLeft = .09f;
        frame.AnchorRight = .91f;
        frame.AnchorTop = .065f;
        frame.AnchorBottom = .895f;
        AddChild(frame);
        frame.AddChild(BuildHeader());
        var body = Stack<HBoxContainer>();
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        _body = body;
        frame.AddChild(body);
        frame.AddChild(_thirdParty);
        body.AddChild(BuildList());

        var center = Panel(Paper, 38, 30);
        center.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.AddChild(center);
        var mark = new CenterContainer { Name = "Watermark", MouseFilter = MouseFilterEnum.Ignore };
        _watermark = mark;
        center.AddChild(mark);
        if (_logo != null)
        {
            var logo = KaguyaShortcut.CreateIcon(_logo);
            logo.CustomMinimumSize = new Vector2(350, 388);
            logo.Modulate = new Color(1, 1, 1, .12f);
            mark.AddChild(logo);
        }
        else
        {
            var label = TextLine(64, "303b5526", "KaguyaLib");
            mark.AddChild(label);
        }

        center.AddChild(_settings);
        _settings.Name = "Settings";
        _options.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _settings.AddChild(_options);
        var heading = TextLine(29, Ink, Zh ? "模组设置" : "Mod settings");
        _options.AddChild(heading);
        center.AddChild(_diagnostics);
        _diagnostics.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _diagnostics.AddThemeConstantOverride("line_spacing", 15);
        _diagnostics.VerticalAlignment = VerticalAlignment.Top;
        _sidebar = BuildDetails();
        body.AddChild(_sidebar);
        foreach (var mod in KaguyaConfig.Mods.OrderByDescending(m => m.Config.Portraits != null)
                     .ThenBy(m => m.Config.ModId))
        {
            var item = ActionButton($"Mod{_pages.Count}", DisplayName(mod), () =>
            {
                SelectMod(_selected == mod ? null : mod);
                Expand(false);
            });
            item.Alignment = HorizontalAlignment.Left;
            item.TooltipText = mod.Config.ModId;
            item.CustomMinimumSize = new Vector2(0, 64);
            item.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            item.ToggleMode = true;
            _list.AddChild(item);
            var page = CreateOptions(mod);
            _options.AddChild(page);
            _pages.Add((mod, item, page));
        }

        if (_pages.Count == 0)
            _list.AddChild(TextLine(20, Muted, Zh ? "暂无接入模组" : "No connected mods"));

        _back = ResourceLoader.Load<PackedScene>("res://scenes/ui/back_button.tscn").Instantiate<NBackButton>();
        _back.Name = "BackButton";
        AddChild(_back);
        ConnectSignals();
    }

    private Control BuildHeader()
    {
        var header = Panel("a6b6d8", 28, 12);
        var row = Stack<HBoxContainer>(16);
        header.AddChild(row);
        if (_logo != null)
        {
            var logo = KaguyaShortcut.CreateIcon(_logo);
            logo.CustomMinimumSize = new Vector2(62, 68);
            row.AddChild(logo);
        }

        row.AddChild(TextLine(34, Ink, "KaguyaLib"));
        row.AddChild(TextLine(23, Muted, $"v{ModEntry.Version}"));
        var tabs = Stack<HBoxContainer>(2);
        _tabs = tabs;
        row.AddChild(tabs);
        _normalTab = ActionButton("NormalTab", Zh ? "模组设置" : "Mod settings", () => ShowThirdParty(false));
        _thirdTab = ActionButton("ThirdPartyTab", Zh ? "第三方设置" : "Third-party settings", () => ShowThirdParty(true));
        foreach (var tab in new[] { _normalTab, _thirdTab })
        {
            tab.ToggleMode = true;
            StyleButton(tab, 23, "00000000", "bbc9e2", Paper, 22);
            tabs.AddChild(tab);
        }

        _message.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _message.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(_message);
        var log = ActionButton("OpenLog", Zh ? "打开本地日志" : "Open log", () => OpenLocal(LogPath()));
        row.AddChild(log);
        _folder = ActionButton("OpenFolder", Zh ? "打开模组目录" : "Mod folder", () => OpenLocal(ModPath()));
        row.AddChild(_folder);
        return header;
    }

    private void ShowThirdParty(bool show)
    {
        _normalTab.SetPressedNoSignal(!show);
        _thirdTab.SetPressedNoSignal(show);
        _body.Visible = !show;
        _thirdParty.Visible = show;
        _folder.Visible = !show;
        _message.Text = "";
        if (show) _thirdParty.Refresh();
    }

    private Control BuildList()
    {
        _strip = Panel("bcc9e5");
        var row = Stack<HBoxContainer>();
        _strip.AddChild(row);
        _expand = ActionButton("ExpandMods", "", () => Expand(!_drawer.Visible));
        _expand.CustomMinimumSize = new Vector2(80, 0);
        row.AddChild(_expand);
        _drawer = Panel("d3dcee", 10, 18);
        _drawer.CustomMinimumSize = new Vector2(320, 0);
        row.AddChild(_drawer);
        var scroll = Scroll();
        _drawer.AddChild(scroll);
        _list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_list);
        return _strip;
    }

    private void Expand(bool open)
    {
        _drawer.Visible = open;
        _expand.Text = Zh ? open ? "收\n起\n模\n组\n列\n表" : "展\n开\n模\n组\n列\n表"
            : open ? "Hide" : "Mods";
        _expand.TooltipText = _expand.Text.Replace("\n", "");
    }

    private Control BuildDetails()
    {
        var side = Stack<VBoxContainer>();
        side.CustomMinimumSize = new Vector2(462, 0);
        _coverPanel = Panel("c1cde4", 16, 16);
        _coverPanel.CustomMinimumSize = new Vector2(0, 326);
        _coverPanel.AddChild(_cover);
        side.AddChild(_coverPanel);
        var info = Panel("dce3f1", 32, 28);
        info.SizeFlagsVertical = SizeFlags.ExpandFill;
        side.AddChild(info);
        var column = Stack<VBoxContainer>(14);
        info.AddChild(column);
        _title.Name = "ModTitle";
        _title.CustomMinimumSize = new Vector2(0, 52);
        _title.MaxLinesVisible = 1;
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        column.AddChild(_title);
        column.AddChild(_version);
        column.AddChild(Rule());
        column.AddChild(_details);
        _summary.Name = "Summary";
        _summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _summary.VerticalAlignment = VerticalAlignment.Top;
        _summary.AddThemeConstantOverride("line_spacing", 8);
        _summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _details.AddChild(_summary);
        _workshop = ActionButton("Workshop", Zh ? "打开创意工坊页面" : "Steam Workshop", () =>
        {
            if (WorkshopUrl() is { } url) Open(url);
        });
        _workshop.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        StyleButton(_workshop, 22, "c4d0e7");
        column.AddChild(_workshop);
        return side;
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
        _settings.Visible = mod != null;
        _watermark.Visible = mod == null && !ShowDiagnostics;
        foreach (var entry in _pages)
        {
            entry.Button.SetPressedNoSignal(entry.Mod == mod);
            entry.Page.Visible = entry.Mod == mod;
        }

        _settings.ScrollVertical = 0;
        _details.ScrollVertical = 0;
        _folder.TooltipText = ModPath();
        _workshop.Visible = WorkshopUrl() != null;
        _cover.Texture = mod == null ? null : CoverFor(mod);
        _coverPanel.Visible = _cover.Texture != null;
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
        var list = Stack<VBoxContainer>(6);
        var error = TextLine(20, "733c40", Zh ? "无法保存设置，已恢复原值。" : "Could not save settings. Previous values restored.");
        error.Hide();
        list.AddChild(error);
        if (mod.Config.Modes is { } modes)
            AddModes(list, mod, modes, error);
        if (mod.Config.Switches != null)
            foreach (var (key, toggle) in mod.Config.Switches)
            {
                var label = Zh ? toggle.LabelZh ?? toggle.Label : toggle.Label;
                var button = AddToggle(list, label);
                button.SetMeta("key", key);
                button.SetPressedNoSignal(mod.Value(key));
                button.Toggled += enabled =>
                {
                    error.Visible = !mod.Save(key, enabled);
                    button.SetPressedNoSignal(mod.Value(key));
                };
            }

        if (list.GetChildCount() == 1)
            list.AddChild(TextLine(22, Muted, IntegrationRegistry.All.Any(a => mod.Supports(a.Key))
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
            list.AddChild(TextLine(22, Muted, Zh ? "请更新此模组以启用模式选择。" : "Update this mod to select a mode."));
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
                selector.Select(current >= 0 && current < modes.Length ? current : -1);
            }
            catch (Exception ex)
            {
                selector.Select(-1);
                GD.PushWarning($"[KaguyaLib] {mod.Config.ModId} mode: {ex.Message}");
            }
        }

        selector.ItemSelected += index =>
        {
            try
            {
                write((int)index);
                error.Hide();
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[KaguyaLib] {mod.Config.ModId} mode: {ex.Message}");
                error.Show();
            }
            Refresh();
        };
        list.VisibilityChanged += () =>
        {
            if (list.IsVisibleInTree()) Refresh();
        };
        Refresh();
    }

    public override void OnSubmenuOpened()
    {
        _tabs.Visible = !ShowDiagnostics;
        ShowThirdParty(false);
        _strip.Visible = _sidebar.Visible = !ShowDiagnostics;
        _diagnostics.Visible = ShowDiagnostics;
        Expand(false);
        SelectMod(null);
        if (!ShowDiagnostics) return;
#if STS2_PUBLIC
        var game = MegaCrit.Sts2.Core.Debug.ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "";
#else
        var game = ModHelper.GetGameVersion() ?? "";
#endif
        var status = ModEntry.Status(ResourceLoader.Exists(ModEntry.IconPath));
        _diagnostics.Text = Zh
            ? $"诊断面板\n状态    {status}\n游戏版本    {game}\n兼容基线    {ModEntry.Compatibility}\n图标资源    {ModEntry.IconPath}"
            : $"Diagnostics\nStatus    {status}\nGame version    {game}\nCompatibility    {ModEntry.Compatibility}\nIcon    {ModEntry.IconPath}";
    }
}
