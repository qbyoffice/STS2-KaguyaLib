using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace KaguyaLib;

internal sealed partial class KaguyaShortcut : NButton
{
    private const string EntryName = "KaguyaLibShortcut";
    private const int Side = 64;
    private const int Gap = 8;
    private bool _rightPressed;
    private Control? _tip;

    internal static void Attach(NMainMenu menu)
    {
        if (menu.HasNode(EntryName)) return;
        var notes = menu.GetNodeOrNull<Control>("%PatchNotesButton");
        if (notes == null)
        {
            GD.PushWarning("[KaguyaLib] Missing PatchNotesButton on main menu.");
            return;
        }

        var icon = ResourceLoader.Exists(ModEntry.IconPath)
            ? ResourceLoader.Load<Texture2D>(ModEntry.IconPath)
            : null;
        var shortcut = new KaguyaShortcut
        {
            Name = EntryName,
            AnchorLeft = notes.AnchorLeft, AnchorRight = notes.AnchorRight,
            AnchorTop = notes.AnchorTop, AnchorBottom = notes.AnchorBottom,
            PivotOffset = new Vector2(Side / 2f, Side / 2f),
            FocusMode = FocusModeEnum.All,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        if (icon != null)
            shortcut.AddChild(CreateIcon(icon));

        var label = new Label
        {
            Text = $"KaguyaLib\nv{ModEntry.Version}",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            OffsetLeft = icon == null ? 0 : -218, OffsetRight = icon == null ? 110 : -8, OffsetBottom = Side
        };
        if (menu.GetNodeOrNull<Label>("%ReleaseInfo") is { } release)
        {
            label.AddThemeFontOverride("font", release.GetThemeFont("font"));
            label.AddThemeFontSizeOverride("font_size", release.GetThemeFontSize("font_size"));
        }

        label.AddThemeColorOverride("font_color", new Color("ebdfc3"));
        label.AddThemeColorOverride("font_shadow_color", new Color("000000cc"));
        label.AddThemeConstantOverride("shadow_offset_y", 2);
        shortcut.AddChild(label);

        menu.AddChild(shortcut);

        void Sync()
        {
            if (!IsInstanceValid(shortcut) || !menu.IsInsideTree()) return;
            var show = notes.Visible && !menu.SubmenuStack.SubmenusOpen &&
                       !menu.PatchNotesScreen.Visible && !menu.PatchNotesScreen.IsOpen;
            shortcut.Visible = show;
            shortcut.SetEnabled(show);
            if (!show) return;

            var top = notes.OffsetBottom + Gap;
            if (menu.GetNodeOrNull<Control>("RitsuLibMainMenuModSettings") is { Visible: true } ritsu)
                top = Math.Max(top, ritsu.OffsetBottom + Gap);

            shortcut.OffsetRight = notes.OffsetRight;
            shortcut.OffsetLeft = notes.OffsetRight - (icon == null ? 110 : Side);
            shortcut.OffsetTop = top;
            shortcut.OffsetBottom = top + Side;
        }

        notes.VisibilityChanged += Sync;
        notes.ItemRectChanged += Sync;
        menu.PatchNotesScreen.VisibilityChanged += Sync;
        if (menu.GetNodeOrNull<Control>("RitsuLibMainMenuModSettings") is { } other)
        {
            other.VisibilityChanged += Sync;
            other.ItemRectChanged += Sync;
        }

        Sync();
    }

    internal static TextureRect CreateIcon(Texture2D texture)
    {
        return new TextureRect
        {
            Name = "Icon", Texture = texture,
            AnchorRight = 1, AnchorBottom = 1,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore
        };
    }

    public override void _Ready()
    {
        ConnectSignals();
        Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(_ => OpenMenu(false)));
        ItemRectChanged += PositionTip;
        TreeExiting += HideTip;
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Right } mouse)
        {
            base._GuiInput(inputEvent);
            return;
        }

        AcceptEvent();
        var open = _rightPressed && !mouse.Pressed && GetRect().HasPoint(Position + mouse.Position);
        _rightPressed = mouse.Pressed && IsEnabled;
        if (open) OpenMenu(true);
    }

    private void OpenMenu(bool diagnostics)
    {
        var stack = GetParent<NMainMenu>().SubmenuStack;
        if (!IsEnabled || !IsVisibleInTree() || stack.SubmenusOpen) return;
        HideTip();
        var page = stack.GetNodeOrNull<KaguyaMenu>(nameof(KaguyaMenu));
        if (page == null)
        {
            page = new KaguyaMenu { Name = nameof(KaguyaMenu), Visible = false };
            stack.AddChild(page);
        }

        page.ShowDiagnostics = diagnostics;
        stack.Push(page);
    }

    private void ShowTip()
    {
        if (NHoverTipSet.shouldBlockHoverTips || NGame.IsDebugHidingHoverTips ||
            NGame.Instance?.HoverTipsContainer is not { } layer || IsInstanceValid(_tip)) return;

        // The vanilla scene accepts dynamic strings without a localization table in the PCK.
        _tip = ResourceLoader.Load<PackedScene>("res://scenes/ui/hover_tip.tscn").Instantiate<Control>();
        _tip.Name = "KaguyaLibHoverTip";
        _tip.GetNode<Label>("%Title").Text = $"KaguyaLib v{ModEntry.Version}";
        var status = ModEntry.Status(HasNode("Icon"));
        _tip.GetNode<RichTextLabel>("%Description").Text = ModEntry.Chinese
            ? $"状态：{status}\n兼容基线：{ModEntry.Compatibility}\n左键：打开模组设置\n右键：打开诊断面板"
            : $"Status: {status}\nCompatibility: {ModEntry.Compatibility}\nLeft click: Mod settings\nRight click: Diagnostics";
        layer.AddChild(_tip);
        _tip.ResetSize();
        _tip.Resized += PositionTip;
        PositionTip();
    }

    private void PositionTip()
    {
        if (!IsInstanceValid(_tip) || !IsInsideTree()) return;
        var bounds = GetGlobalRect();
        var available = (GetViewportRect().Size - _tip!.Size).Max(Vector2.Zero);
        _tip.GlobalPosition = new Vector2(bounds.End.X - _tip.Size.X, bounds.End.Y + Gap)
            .Clamp(Vector2.Zero, available);
    }

    private void HideTip()
    {
        if (!IsInstanceValid(_tip)) return;
        _tip!.Hide();
        _tip.QueueFree();
        _tip = null;
    }

    protected override void OnFocus()
    {
        base.OnFocus();
        Scale = Vector2.One * 1.06f;
        Modulate = new Color(1.15f, 1.15f, 1.15f);
        ShowTip();
    }

    protected override void OnUnfocus()
    {
        base.OnUnfocus();
        _rightPressed = false;
        HideTip();
        Scale = Vector2.One;
        Modulate = Colors.White;
    }
}