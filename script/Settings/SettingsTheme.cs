using Godot;

namespace Merchant2CuteII.script.Settings;

/// <summary>沿用原版设置页资源。移植版缺少资源时使用 Godot 自带控件。</summary>
public static class SettingsTheme
{
    private const string Ui = "res://images/atlases/ui_atlas.sprites/";
    private const string Header = "res://themes/settings_screen_line_header.tres";
    private const string TabTheme = "res://themes/settings_screen_tab.tres";
    private const string Regular = "res://themes/kreon_regular_shared.tres";
    private const string Bold = "res://themes/kreon_bold_shared.tres";
    internal static readonly Color Gold = new(.937255f, .784314f, .317647f);
    internal static readonly Color Hint = new(.84f, .84f, .82f, .92f);
    internal static readonly Color Danger = Colors.Salmon;
    internal static Color Text => Game<Theme>(Header)?.GetColor("default_color", "RichTextLabel") ?? Colors.White;

    private static T? Game<T>(string path) where T : Resource =>
        ResourceLoader.Exists(path) ? ResourceLoader.Load<T>(path) : null;

    internal static Label Label(string text, int size, Color color, bool expand = false)
    {
        var label = new Label
        {
            Text = text, VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        if (Game<Font>(color == Gold ? Bold : Regular) is { } font)
            label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    internal static Control Divider() => Game<Theme>(Header) == null ? new HSeparator() :
        new ColorRect
        {
            Color = new Color(.909804f, .862745f, .745098f, .25098f),
            CustomMinimumSize = new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore
        };

    internal static HBoxContainer Tabs(Control parent)
    {
        var row = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            CustomMinimumSize = new Vector2(0, 78)
        };
        parent.AddChild(row);
        return row;
    }

    internal static Button Button(string name, string title, int size, bool tab = false)
    {
        var button = new Button
        {
            Name = name, Text = title, ToggleMode = tab,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        if (Game<Font>(Bold) is { } font) button.AddThemeFontOverride("font", font);
        button.AddThemeFontSizeOverride("font_size", size);
        if (!tab)
        {
            if (name == "PlaySample" && Game<Texture2D>("res://images/ui/reward_screen/reward_skip_button.png") is { } art)
            {
                // 原版设置里的“Mod 设置”按钮底图。
                ClearBackground(button);
                ButtonImage(button, "Image", art);
                button.AddThemeColorOverride("font_color", Text);
                button.AddThemeColorOverride("font_hover_color", Gold);
                button.AddThemeColorOverride("font_outline_color", new Color(.1274f, .26f, .14066f));
                button.AddThemeConstantOverride("outline_size", 6);
                button.AddThemeColorOverride("font_disabled_color", new Color(Text, .5f));
            }
            return button;
        }

        // settings_tab.tscn 的贴图、字色和选中轮廓。保持 Button 输入，避免接管原版分页管理器。
        float width = name.StartsWith("Preview") ? 134 : 222;
        button.CustomMinimumSize = new Vector2(width, width * 90 / 256);
        if (Game<Texture2D>(Ui + "settings_tab_selected.tres") is not { } image) return button;
        button.Theme = Game<Theme>(TabTheme);
        ClearBackground(button);
        button.AddThemeColorOverride("font_color", new Color(Text, .55f));
        button.AddThemeColorOverride("font_pressed_color", Text);
        button.AddThemeColorOverride("font_hover_color", Gold);
        button.AddThemeColorOverride("font_hover_pressed_color", Gold);
        if (Game<Texture2D>(Ui + "settings_tab_stroke.tres") is { } stroke)
        {
            var outline = ButtonImage(button, "Outline", stroke);
            outline.Visible = false;
            outline.Modulate = new Color(.3648f, .9104f, .96f, .752941f);
            outline.Material = Game<Material>("res://themes/canvas_item_material_additive_shared.tres");
        }
        ButtonImage(button, "TabImage", image);
        return button;
    }

    private static void ClearBackground(Button button)
    {
        var empty = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            button.AddThemeStyleboxOverride(state, empty);
    }

    // 与原版相同的绘制顺序和等比缩放，保留图集自带的透明边距。
    private static TextureRect ButtonImage(Button button, string name, Texture2D texture)
    {
        var layer = new TextureRect
        {
            Name = name, Texture = texture, ShowBehindParent = true,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        button.AddChild(layer);
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return layer;
    }

    internal static void SelectTab(Button button, bool selected)
    {
        button.SetPressedNoSignal(selected);
        if (button.GetNodeOrNull<TextureRect>("Outline") is { } outline) outline.Visible = selected;
    }

    internal static void Dropdown(OptionButton dropdown)
    {
        if (Game<Font>("res://themes/kreon_bold_glyph_space_one.tres") is not { } font) return;
        dropdown.Flat = true;
        dropdown.Alignment = HorizontalAlignment.Center;
        dropdown.AddThemeFontOverride("font", font);
        dropdown.AddThemeFontSizeOverride("font_size", 24);
        dropdown.AddThemeColorOverride("font_color", Gold);
        dropdown.AddThemeColorOverride("font_hover_color", Gold);
        dropdown.AddThemeColorOverride("font_focus_color", Gold);
        var list = dropdown.GetPopup();
        list.AddThemeFontOverride("font", font);
        list.AddThemeFontSizeOverride("font_size", 21);
        list.AddThemeConstantOverride("v_separation", 10);
    }

    internal static void Tickbox(CheckBox check)
    {
        if (Game<Texture2D>(Ui + "checkbox_ticked.tres") is not { } ticked ||
            Game<Texture2D>(Ui + "checkbox_unticked.tres") is not { } blank) return;
        check.AddThemeIconOverride("checked", ticked);
        check.AddThemeIconOverride("unchecked", blank);
        check.AddThemeIconOverride("checked_disabled", ticked);
        check.AddThemeIconOverride("unchecked_disabled", blank);
        ClearBackground(check);
        // 同 tickbox.tscn，在 64 像素的方框内居中显示 80% 大小的图标。
        check.PivotOffset = check.CustomMinimumSize * .5f;
        check.Scale = Vector2.One * .8f;
    }

    internal static Godot.Range VolumeSlider()
    {
        // 不实例化设置屏幕上的 SFX 脚本，只使用它的通用音量滑杆场景。
        var node = Game<PackedScene>("res://scenes/ui/volume_slider.tscn")?.Instantiate();
        if (node is not Godot.Range slider || !slider.HasMethod("SetValueWithoutAnimation"))
        {
            // 移植版可能只有场景，没有负责拖动和定位滑块的 NSlider 脚本。
            node?.Free();
            return new HSlider { Scrollable = false };
        }
        slider.CustomMinimumSize = new Vector2(0, 64);
        slider.FocusMode = Control.FocusModeEnum.All;
        slider.Ready += () => slider.Call("SetValueWithoutAnimation", slider.Value);
        slider.VisibilityChanged += () => slider.SetProcess(slider.IsVisibleInTree());
        slider.GuiInput += input =>
        {
            if (input.IsActionPressed("ui_left", true)) slider.Value -= slider.Step;
            else if (input.IsActionPressed("ui_right", true)) slider.Value += slider.Step;
            else return;
            slider.AcceptEvent();
        };
        return slider;
    }
}
