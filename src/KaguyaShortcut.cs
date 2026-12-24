using Godot;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace KaguyaLib;

internal sealed partial class KaguyaShortcut : NButton
{
    private const string EntryName = "KaguyaLibShortcut";
    private const int Side = 64;
    private const int Gap = 8;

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
            ? ResourceLoader.Load<Texture2D>(ModEntry.IconPath) : null;
        var shortcut = new KaguyaShortcut
        {
            Name = EntryName,
            AnchorLeft = notes.AnchorLeft, AnchorRight = notes.AnchorRight,
            AnchorTop = notes.AnchorTop, AnchorBottom = notes.AnchorBottom,
            PivotOffset = new(Side / 2f, Side / 2f),
            FocusMode = FocusModeEnum.All,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            TooltipText = "KaguyaLib"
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

            float top = notes.OffsetBottom + Gap;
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
        shortcut.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(_ =>
        {
            if (!shortcut.IsVisibleInTree() || menu.SubmenuStack.SubmenusOpen) return;
            var stack = menu.SubmenuStack;
            var page = stack.GetNodeOrNull<KaguyaMenu>(nameof(KaguyaMenu));
            if (page == null)
            {
                page = new KaguyaMenu { Name = nameof(KaguyaMenu), Visible = false };
                stack.AddChild(page);
            }
            stack.Push(page);
        }));
        Sync();
    }

    internal static TextureRect CreateIcon(Texture2D texture) => new()
    {
        Name = "Icon", Texture = texture,
        AnchorRight = 1, AnchorBottom = 1,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = MouseFilterEnum.Ignore
    };

    public override void _Ready() => ConnectSignals();

    protected override void OnFocus()
    {
        base.OnFocus();
        Scale = Vector2.One * 1.06f;
        Modulate = new Color(1.15f, 1.15f, 1.15f);
    }

    protected override void OnUnfocus()
    {
        base.OnUnfocus();
        Scale = Vector2.One;
        Modulate = Colors.White;
    }
}
