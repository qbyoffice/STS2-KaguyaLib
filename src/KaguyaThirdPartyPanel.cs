using Godot;
using KaguyaLib.ThirdParty;
using static KaguyaLib.MenuStyle;

namespace KaguyaLib;

internal sealed partial class KaguyaThirdPartyPanel : HBoxContainer
{
    private readonly List<(Button Tab, VBoxContainer Page, Action Refresh)> _groups = new();
    private readonly VBoxContainer _pages = Stack<VBoxContainer>();
    private readonly ScrollContainer _scroll = Scroll();
    private static bool Zh => ModEntry.Chinese;

    public override void _Ready()
    {
        Name = "ThirdParty";
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 50);
        var nav = Scroll();
        nav.CustomMinimumSize = new Vector2(430, 0);
        AddChild(nav);
        var choices = Stack<VBoxContainer>(10);
        choices.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        nav.AddChild(choices);
        _scroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(_scroll);
        _pages.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _scroll.AddChild(_pages);

        foreach (var adapter in IntegrationRegistry.All)
        {
            var participants = adapter.Participants.OrderBy(m => m.Config.ModId).ToArray();
            if (participants.Length == 0) continue;
            var id = adapter.Target.ModId;
            var tab = new Button { Name = $"Integration{_groups.Count}", Text = id,
                MouseDefaultCursorShape = CursorShape.PointingHand };
            tab.Pressed += () => SelectGroup(id);
            tab.ToggleMode = true;
            tab.CustomMinimumSize = new Vector2(0, 64);
            tab.Alignment = HorizontalAlignment.Left;
            tab.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            tab.TooltipText = id;
            choices.AddChild(tab);
            var page = Stack<VBoxContainer>(16);
            _pages.AddChild(page);
            var title = TextLine(34, Ink, id);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            page.AddChild(title);
            var status = TextLine(28, Muted);
            status.Name = "IntegrationStatus";
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            page.AddChild(status);
            page.AddChild(Rule());
            var error = TextLine(26, ErrorText,
                Zh ? "无法保存设置，已恢复原值。" : "Could not save settings. Previous values restored.");
            error.Hide();
            page.AddChild(error);
            var master = AddToggle(page, Caption(adapter.Master));
            master.Name = char.ToUpperInvariant(adapter.Key[0]) + adapter.Key[1..];
            master.Toggled += enabled =>
            {
                error.Visible = !adapter.SaveMaster(enabled);
                SetSwitch(master, adapter.Enabled);
            };
            var description = adapter.Note(Zh);
            if (!string.IsNullOrWhiteSpace(description))
            {
                var note = TextLine(26, Muted, description);
                note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                page.AddChild(note);
            }

            page.AddChild(Rule());
            page.AddChild(TextLine(27, Ink, Zh ? "已接入的模组" : "Connected mods"));
            var switches = new List<(TextureButton Button, RegisteredMod Mod)>();
            foreach (var mod in participants)
            {
                var button = AddToggle(page, KaguyaMenu.DisplayName(mod));
                button.SetMeta("key", adapter.Key);
                button.SetMeta("modId", mod.Config.ModId);
                button.Toggled += enabled =>
                {
                    error.Visible = !adapter.SaveMod(mod, enabled);
                    SetSwitch(button, adapter.Value(mod));
                };
                switches.Add((button, mod));
            }

            _groups.Add((tab, page, () =>
            {
                var state = adapter.Target.Status();
                status.Text = IntegrationText(state, Zh);
                master.Disabled = state == IntegrationStatus.Missing;
                master.Modulate = master.Disabled ? new Color(1, 1, 1, .4f) : Colors.White;
                SetSwitch(master, !master.Disabled && adapter.Enabled);
                foreach (var (button, mod) in switches)
                {
                    button.Disabled = master.Disabled;
                    button.Modulate = master.Modulate;
                    SetSwitch(button, !button.Disabled && adapter.Value(mod));
                }
            }));
        }

        if (_groups.Count == 0)
        {
            nav.Hide();
            _pages.AddChild(TextLine(25, Muted, Zh ? "已加载的模组没有声明第三方联动。" : "No third-party integrations declared."));
        }
        else
        {
            SelectGroup(_groups[0].Tab.Text);
        }
    }

    private static string Caption(Toggle option)
    {
        return Zh ? option.LabelZh ?? option.Label : option.Label;
    }

    private void SelectGroup(string id)
    {
        foreach (var (tab, page, _) in _groups)
        {
            page.Visible = tab.Text == id;
            tab.SetPressedNoSignal(page.Visible);
        }

        _scroll.ScrollVertical = 0;
        Refresh();
    }

    internal void Refresh()
    {
        foreach (var entry in _groups)
            if (entry.Page.Visible)
                entry.Refresh();
    }

    private static string IntegrationText(IntegrationStatus status, bool zh)
    {
        return status switch
        {
            IntegrationStatus.LocalLoaded => zh ? "本地模组已加载" : "Local mod loaded",
            IntegrationStatus.WorkshopLoaded => zh ? "创意工坊模组已加载" : "Workshop mod loaded",
            IntegrationStatus.LocalInstalled => zh ? "本地已安装，尚未加载" : "Local mod installed, not loaded",
            IntegrationStatus.WorkshopInstalled => zh ? "创意工坊已安装，尚未加载" : "Workshop mod installed, not loaded",
            IntegrationStatus.WorkshopFolder => zh ? "检测到创意工坊目录，尚未加载" : "Workshop folder found, not loaded",
            _ => zh ? "本地和创意工坊均未检测到该模组" : "Not found locally or in the Workshop"
        };
    }
}
