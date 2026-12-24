using Godot;
using static KaguyaLib.MenuStyle;

namespace KaguyaLib;

internal sealed partial class ThirdPartyPanel : HBoxContainer
{
    private static bool Zh => ModEntry.Chinese;
    private readonly List<(Button Tab, VBoxContainer Page, Action Refresh)> _groups = new();
    private readonly ScrollContainer _scroll = Scroll();
    private readonly VBoxContainer _pages = Stack<VBoxContainer>();

    public override void _Ready()
    {
        Name = "ThirdParty";
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 0);
        var nav = Panel("d3dcee", 16, 28);
        nav.CustomMinimumSize = new(366, 0);
        AddChild(nav);
        var choices = Stack<VBoxContainer>(10);
        choices.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var left = Scroll();
        nav.AddChild(left);
        left.AddChild(choices);
        var content = Panel(Paper, 46, 36);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(content);
        content.AddChild(_scroll);
        _pages.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _scroll.AddChild(_pages);

        var groups = KaguyaConfig.Mods
            .SelectMany(m => (m.Config.Integrations ?? new()).Select(p => (Mod: m, p.Key, Target: p.Value)))
            .GroupBy(p => p.Target.ModId).OrderBy(g => g.Key);
        foreach (var group in groups)
        {
            var tab = ActionButton($"Integration{_groups.Count}", group.Key, () => SelectGroup(group.Key));
            tab.ToggleMode = true;
            tab.CustomMinimumSize = new(0, 64);
            tab.Alignment = HorizontalAlignment.Left;
            tab.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            tab.TooltipText = group.Key;
            choices.AddChild(tab);
            var page = Stack<VBoxContainer>(16);
            _pages.AddChild(page);
            var title = TextLine(34, Ink, group.Key);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            page.AddChild(title);
            var status = TextLine(22, Muted);
            status.Name = "IntegrationStatus";
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            page.AddChild(status);
            page.AddChild(Rule());
            var error = TextLine(20, "733c40", Zh ? "无法保存设置，已恢复原值。" : "Could not save settings. Previous values restored.");
            error.Hide();
            page.AddChild(error);
            var hats = group.Any(p => p.Key == "santaHats");
            CheckButton? master = null;
            if (hats)
            {
                master = AddToggle(page, Zh ? "允许 Kaguya 皮肤佩戴圣诞帽" : "Allow Santa hats on Kaguya skins");
                master.Name = "SantaHats";
                master.Toggled += enabled =>
                {
                    error.Visible = !HolidaySettings.Save(HolidaySettings.Current with { SantaHats = enabled });
                    master.SetPressedNoSignal(HolidaySettings.Current.SantaHats);
                };
                var note = TextLine(20, Muted, Zh ? "总开关关闭时，各皮肤的选择仍会保留。更改在下次进入战斗或商店时生效。"
                    : "Your skin preferences are kept when this is off. Changes apply in new battles and shops.");
                note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                page.AddChild(note);
                page.AddChild(Rule());
            }
            page.AddChild(TextLine(27, Ink, Zh ? "已接入的模组" : "Connected mods"));
            var refresh = new List<Action>();
            foreach (var (mod, key, target) in group.OrderBy(p => p.Mod.Config.ModId))
            {
                var name = KaguyaMenu.DisplayName(mod);
                if (mod.Config.Switches?.GetValueOrDefault(key) is not { } toggle)
                {
                    page.AddChild(TextLine(23, Muted, name));
                    continue;
                }
                var label = Zh ? toggle.LabelZh ?? toggle.Label : toggle.Label;
                var button = AddToggle(page, key == "santaHats" ? name : $"{name}    {label}");
                button.TooltipText = label;
                button.SetMeta("key", key);
                button.SetMeta("modId", mod.Config.ModId);
                button.Toggled += enabled =>
                {
                    error.Visible = !mod.Save(key, enabled);
                    button.SetPressedNoSignal(mod.Value(key));
                };
                refresh.Add(() =>
                {
                    button.Disabled = target.Status() == IntegrationStatus.Missing;
                    button.SetPressedNoSignal(!button.Disabled && mod.Value(key));
                });
            }
            _groups.Add((tab, page, () =>
            {
                var state = group.Max(p => p.Target.Status());
                status.Text = IntegrationText(state, Zh);
                if (master != null)
                {
                    master.Disabled = state == IntegrationStatus.Missing;
                    master.SetPressedNoSignal(!master.Disabled && HolidaySettings.Current.SantaHats);
                }
                foreach (var action in refresh) action();
            }));
        }
        if (_groups.Count == 0)
        {
            nav.Hide();
            _pages.AddChild(TextLine(25, Muted, Zh ? "已加载的模组没有声明第三方联动。" : "No third-party integrations declared."));
        }
        else SelectGroup(_groups[0].Tab.Text);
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
            if (entry.Page.Visible) entry.Refresh();
    }

    private static string IntegrationText(IntegrationStatus status, bool zh) => status switch
    {
        IntegrationStatus.LocalLoaded => zh ? "本地模组已加载" : "Local mod loaded",
        IntegrationStatus.WorkshopLoaded => zh ? "创意工坊模组已加载" : "Workshop mod loaded",
        IntegrationStatus.LocalInstalled => zh ? "本地已安装，尚未加载" : "Local mod installed, not loaded",
        IntegrationStatus.WorkshopInstalled => zh ? "创意工坊已安装，尚未加载" : "Workshop mod installed, not loaded",
        IntegrationStatus.WorkshopFolder => zh ? "检测到创意工坊目录，尚未加载" : "Workshop folder found, not loaded",
        _ => zh ? "本地和创意工坊均未检测到该模组" : "Not found locally or in the Workshop"
    };
}
