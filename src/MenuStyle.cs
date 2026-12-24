using Godot;

namespace KaguyaLib;

internal static class MenuStyle
{
    internal const string Ink = "252e48", Muted = "515e78", Paper = "f2f3f7", Line = "c6ccd9";

    internal static StyleBoxFlat Box(string color, int x = 0, int y = 0)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(color), ContentMarginLeft = x, ContentMarginRight = x,
            ContentMarginTop = y, ContentMarginBottom = y
        };
    }

    internal static Label TextLine(int size, string color, string text = "")
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeConstantOverride("outline_size", 0);
        return label;
    }

    internal static PanelContainer Panel(string color, int x = 0, int y = 0)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(color, x, y));
        return panel;
    }

    internal static T Stack<T>(int gap = 0) where T : BoxContainer, new()
    {
        var stack = new T();
        stack.AddThemeConstantOverride("separation", gap);
        return stack;
    }

    internal static ColorRect Rule()
    {
        return new ColorRect { Color = new Color(Line), CustomMinimumSize = new Vector2(0, 2) };
    }

    internal static void StyleButton(Button b, int size, string normal = "00000000", string hover = "c3cde3",
        string pressed = "a9b8d7", int padding = 14)
    {
        b.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        b.AddThemeFontSizeOverride("font_size", size);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            var bg = state switch { "hover" => hover, "pressed" or "hover_pressed" => pressed, _ => normal };
            b.AddThemeStyleboxOverride(state, Box(bg, padding, 4));
            var key = state == "normal" ? "font_color" : $"font_{state}_color";
            b.AddThemeColorOverride(key, new Color(state == "disabled" ? "657189" : Ink));
        }

        b.AddThemeColorOverride("font_focus_color", new Color(Ink));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
    }

    internal static Button ActionButton(string name, string text, Action pressed)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 48) };
        StyleButton(button, 22, "00000000", "acbade", "9cacd3");
        button.Pressed += pressed;
        return button;
    }

    private static HBoxContainer AddOptionRow(Container parent, string text)
    {
        var row = Stack<HBoxContainer>(16);
        row.CustomMinimumSize = new Vector2(0, 57);
        row.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(row);
        var label = TextLine(25, Ink, text);
        label.Name = "Caption";
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        row.AddChild(label);
        return row;
    }

    internal static OptionButton AddModeSelector(Container parent, string text, string[] modes)
    {
        var row = AddOptionRow(parent, text);
        var selector = new OptionButton
        {
            Name = "AppearanceMode", CustomMinimumSize = new Vector2(260, 46),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            Alignment = HorizontalAlignment.Left
        };
        StyleButton(selector, 23, "dce3f1", "cbd6eb", "c1cee6");
        selector.AddThemeConstantOverride("modulate_arrow", 1);
        selector.AddThemeConstantOverride("arrow_margin", 14);
        foreach (var mode in modes) selector.AddItem(mode);
        row.AddChild(selector);

        var popup = selector.GetPopup();
        for (var i = 0; i < modes.Length; i++)
            popup.SetItemAsRadioCheckable(i, false);
        var panel = Box("e9edf6", 10, 6);
        panel.BorderColor = new Color(Line);
        panel.SetBorderWidthAll(1);
        popup.AddThemeStyleboxOverride("panel", panel);
        popup.AddThemeStyleboxOverride("hover", Box("c4d0e7"));
        popup.AddThemeFontSizeOverride("font_size", 23);
        popup.AddThemeConstantOverride("v_separation", 14);
        popup.AddThemeColorOverride("font_color", new Color(Ink));
        popup.AddThemeColorOverride("font_hover_color", new Color(Ink));
        popup.AddThemeConstantOverride("outline_size", 0);
        return selector;
    }

    internal static CheckButton AddToggle(Container parent, string text)
    {
        var row = AddOptionRow(parent, text);
        // Only the painted switch receives pointer events.
        var b = new CheckButton
        {
            CustomMinimumSize = new Vector2(62, 30),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            b.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        b.AddThemeConstantOverride("h_separation", 0);
        b.AddThemeFontSizeOverride("font_size", 1);
        foreach (var on in new[] { true, false })
        {
            using var image = Image.CreateEmpty(62, 30, false, Image.Format.Rgba8);
            image.Fill(new Color(on ? "60749f" : "b8c1d2"));
            image.FillRect(new Rect2I(on ? 34 : 4, 4, 24, 22), new Color("eef0f5"));
            var icon = ImageTexture.CreateFromImage(image);
            var key = on ? "checked" : "unchecked";
            b.AddThemeIconOverride(key, icon);
            b.AddThemeIconOverride(key + "_disabled", icon);
        }

        b.AddThemeColorOverride("button_checked_color", Colors.White);
        b.AddThemeColorOverride("button_unchecked_color", Colors.White);
        row.AddChild(b);
        return b;
    }

    internal static ScrollContainer Scroll()
    {
        return new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true
        };
    }
}
