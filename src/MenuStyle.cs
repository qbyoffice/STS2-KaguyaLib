using Godot;

namespace KaguyaLib;

internal static class MenuStyle
{
    internal const string Ink = "faf8fb", Muted = "cecbd4", ErrorText = "ffaba3";
    private const string Root = "res://" + ModEntry.Id + "/ui/";

    internal static T Scene<T>(string name) where T : Node =>
        ResourceLoader.Load<PackedScene>(Root + name + ".tscn").Instantiate<T>();

    internal static Label TextLine(int size, string color, string text = "")
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    internal static T Stack<T>(int gap = 0) where T : BoxContainer, new()
    {
        var stack = new T();
        stack.AddThemeConstantOverride("separation", gap);
        return stack;
    }

    internal static TextureRect Rule() => new()
    {
        Texture = ResourceLoader.Load<Texture2D>(Root + "art/divider.png"),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        CustomMinimumSize = new Vector2(0, 55), MouseFilter = Control.MouseFilterEnum.Ignore
    };

    internal static Control AddModeSelector(Container parent, string text, string[] modes)
    {
        var row = Scene<HBoxContainer>("mode_row");
        row.GetNode<Label>("Caption").Text = text;
        var field = row.GetNode<Control>("AppearanceMode");
        field.Set("items", modes);
        parent.AddChild(row);
        return field;
    }

    internal static TextureButton AddToggle(Container parent, string text)
    {
        var row = Scene<HBoxContainer>("switch_row");
        row.GetNode<Label>("Caption").Text = text;
        var button = row.GetNode<TextureButton>("Toggle");
        button.TooltipText = text;
        parent.AddChild(row);
        return button;
    }

    internal static void SetSwitch(TextureButton button, bool enabled)
    {
        button.SetPressedNoSignal(enabled);
        if (button.IsNodeReady()) button.Call("_sync", enabled);
    }

    internal static ScrollContainer Scroll() => new()
    {
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true
    };
}
