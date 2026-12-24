using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace KaguyaLib;

internal sealed partial class KaguyaMenu : NSubmenu
{
    private NBackButton _back = null!;
    private readonly Label _heading = TextLine(26, "e6dafa");
    private Label? _empty;

    protected override Control InitialFocusedControl => _back;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
        AddChild(center);
        var panel = new PanelContainer { CustomMinimumSize = new(620, 320) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("191626f5"), BorderColor = new Color("9680c4"),
            ShadowColor = new Color("00000080"), ShadowSize = 20
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(18);
        style.SetContentMarginAll(36);
        panel.AddThemeStyleboxOverride("panel", style);
        center.AddChild(panel);
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 16);
        panel.AddChild(body);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 20);
        body.AddChild(header);
        if (ResourceLoader.Exists(ModEntry.IconPath) &&
            ResourceLoader.Load<Texture2D>(ModEntry.IconPath) is { } texture)
        {
            var logo = KaguyaShortcut.CreateIcon(texture);
            logo.CustomMinimumSize = new(80, 88);
            header.AddChild(logo);
        }
        var title = TextLine(42, "fff2d6", "KaguyaLib");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(TextLine(20, "b9a9db", $"v{ModEntry.Version}"));
        body.AddChild(new ColorRect { Color = new Color("756592"), CustomMinimumSize = new(0, 2) });
        body.AddChild(_heading);

        var mods = ModManager.GetLoadedMods().Select(mod => mod.manifest)
            .Where(m => m?.dependencies?.Any(d => d.id == ModEntry.Id) == true)
            .OrderBy(m => m!.name).ToList();
        if (mods.Count == 0)
        {
            _empty = TextLine(22, "c1bbd2");
            body.AddChild(_empty);
        }
        else
        {
            var scroll = new ScrollContainer
            {
                CustomMinimumSize = new(0, Math.Min(320, mods.Count * 46)),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            body.AddChild(scroll);
            var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            scroll.AddChild(list);
            foreach (var mod in mods)
            {
                var row = TextLine(22, "ecdfca", $"{mod!.name ?? mod.id}    {mod.version}");
                row.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                row.TooltipText = mod.id;
                list.AddChild(row);
            }
        }

        _back = ResourceLoader.Load<PackedScene>("res://scenes/ui/back_button.tscn").Instantiate<NBackButton>();
        _back.Name = "BackButton";
        AddChild(_back);
        ConnectSignals();
    }

    public override void OnSubmenuOpened()
    {
        bool zh = TranslationServer.GetLocale().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        _heading.Text = zh ? "已接入的模组" : "Connected mods";
        if (_empty != null)
            _empty.Text = zh ? "当前没有加载依赖 KaguyaLib 的模组。" : "No loaded mods depend on KaguyaLib.";
    }

    private static Label TextLine(int size, string color, string text = "")
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }
}
