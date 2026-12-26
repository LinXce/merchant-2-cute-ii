using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static Merchant2CuteII.script.Settings.SettingsTheme;

namespace Merchant2CuteII.script.Settings;

/// <summary>两种设置入口共用的控件及绑定。刷新时只更新值，保留焦点和滚动位置。</summary>
public static class SettingsRows
{
    private const int EditorWidth = 320;

    private static HBoxContainer Row(VBoxContainer column, string text, Control control, string? hint, Label? reason = null)
    {
        if (column.GetChildCount() > 0) column.AddChild(Divider());
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 64), TooltipText = hint ?? "" };
        row.AddThemeConstantOverride("separation", 14);
        var caption = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center
        };
        caption.AddThemeConstantOverride("separation", 0);
        caption.AddChild(Label(text, 24, Text));
        if (reason != null) caption.AddChild(reason);
        row.AddChild(caption);
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        control.TooltipText = row.TooltipText;
        row.AddChild(control);
        var inset = new MarginContainer();
        inset.AddThemeConstantOverride("margin_left", 12);
        inset.AddThemeConstantOverride("margin_right", 12);
        inset.AddChild(row);
        column.AddChild(inset);
        return row;
    }

    private static void AddDropdownRow(
        VBoxContainer column, string label,
        Func<string[]> optionsProvider, Func<string, string> optionLabelProvider,
        Func<string> readCurrent, Action<string> onSelected, string? hint, List<Action>? refreshers)
    {
        var dropdown = new OptionButton
        {
            CustomMinimumSize = new Vector2(EditorWidth, 52), FitToLongestItem = false
        };
        Dropdown(dropdown);
        Row(column, label, dropdown, hint);
        string[] built = Array.Empty<string>();
        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(dropdown)) return;
            string[] options = optionsProvider();
            if (!built.SequenceEqual(options))
            {
                dropdown.Clear();
                built = options;
                for (int i = 0; i < options.Length; i++)
                    dropdown.AddItem(optionLabelProvider(options[i]), i);
            }
            else
            {
                // 中日文都使用 classic 键，切换语种时显示名仍需刷新。
                for (int i = 0; i < options.Length; i++)
                {
                    string text = optionLabelProvider(options[i]);
                    if (dropdown.GetItemText(i) != text) dropdown.SetItemText(i, text);
                }
            }
            dropdown.Selected = Math.Max(0, Array.IndexOf(built, readCurrent()));
        }
        Refresh();
        refreshers?.Add(Refresh);
        dropdown.ItemSelected += index =>
        {
            if (index >= 0 && index < built.Length) onSelected(built[(int)index]);
        };
    }

    private static void AddStaticRow(VBoxContainer column, string label, string value, string? hint)
    {
        var fixedArt = Label(value + SettingsText.T("  (fixed)", "  （固定）"), 20, Hint);
        fixedArt.CustomMinimumSize = new Vector2(EditorWidth, 46);
        fixedArt.HorizontalAlignment = HorizontalAlignment.Center;
        Row(column, label, fixedArt, hint);
    }

    private static void AddToggleRow(
        VBoxContainer column, string label, Func<bool> readValue, Func<bool> readEnabled,
        Action<bool> onToggled, Func<string> hintProvider, List<Action>? refreshers)
    {
        var check = new CheckBox { CustomMinimumSize = new Vector2(64, 64) };
        Tickbox(check);
        var editor = new Control { CustomMinimumSize = new Vector2(EditorWidth, 64) };
        editor.AddChild(check);
        check.Size = check.CustomMinimumSize;
        check.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        var hint = Label("", 17, Hint);
        var row = Row(column, label, editor, null, hint);
        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(check)) return;
            check.Disabled = !readEnabled();
            check.MouseDefaultCursorShape = check.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
            check.SetPressedNoSignal(readValue());
            row.TooltipText = editor.TooltipText = check.TooltipText = hintProvider();
            hint.Text = check.Disabled ? row.TooltipText : "";
            hint.Visible = check.Disabled;
            check.Modulate = check.Disabled ? Colors.DimGray : Colors.White;
        }
        Refresh();
        refreshers?.Add(Refresh);
        check.Toggled += pressed => onToggled(pressed);
    }

    private static void AddSliderRow(
        VBoxContainer column, string label, float min, float max, float step,
        Func<float> readValue, Func<float, string> formatter, Action<float> onChanged, List<Action>? refreshers)
    {
        var editor = new HBoxContainer { CustomMinimumSize = new Vector2(EditorWidth, 48) };
        editor.AddThemeConstantOverride("separation", 18);
        var slider = VolumeSlider();
        slider.Name = "VoiceSlider";
        // 原版 NSlider 按 0 到 MaxValue 计算位置，选项与存档仍使用 -12 到 +12 dB。
        float offset = slider is HSlider ? 0 : min;
        slider.MinValue = min - offset;
        slider.MaxValue = max - offset;
        slider.Step = step;
        slider.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        slider.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var value = Label("", 21, Text);
        value.CustomMinimumSize = new Vector2(84, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        editor.AddChild(slider);
        editor.AddChild(value);
        Row(column, label, editor, null);
        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(slider)) return;
            float v = readValue();
            slider.SetValueNoSignal(v - offset);
            value.Text = formatter(v);
            slider.TooltipText = $"{Math.Pow(10d, v / 20d):0.00}×";
        }
        Refresh();
        refreshers?.Add(Refresh);
        slider.ValueChanged += v =>
        {
            float db = (float)v + offset;
            value.Text = formatter(db);
            onChanged(db);
        };
    }

    /// <summary>把某个商人的所有设置行加进容器。</summary>
    public static void AddMerchantRows(VBoxContainer column, MerchantKind kind, List<Action>? refreshers = null)
    {
        if (SettingsText.BodySetOptions(kind).Length > 1)
        {
            AddDropdownRow(column, SettingsText.Field("bodySet"),
                () => SettingsText.BodySetOptions(kind),
                set => SettingsText.ArtOwner(SkeletonSetAssets.IsFakeBodyArt(kind, set)),
                () => SettingsHost.Current.For(kind).BodySet,
                value => Mutate(() => SettingsHost.Current.For(kind).BodySet = SkeletonSets.Normalize(value)),
                SettingsText.Hint("bodySet"), refreshers);
        }
        else
        {
            AddStaticRow(column, SettingsText.Field("bodySet"),
                SettingsText.ArtOwner(SkeletonSetAssets.IsFakeBodyArt(kind, SkeletonSets.Own)),
                SettingsText.Hint("bodyLocked"));
        }

        AddDropdownRow(column, SettingsText.Field("handSet"),
            () => SettingsText.HandSetOptions(kind),
            set => SettingsText.ArtOwner(SkeletonSetAssets.IsFakeHandArt(kind, set)),
            () => SettingsHost.Current.For(kind).HandSet,
            value => Mutate(() => SettingsHost.Current.For(kind).SwitchHandSet(kind, value)),
            SettingsText.Hint("handSet"), refreshers);

        AddDropdownRow(column, SettingsText.Field("handVariant"),
            () => SettingsText.HandVariantOptions(kind, SettingsHost.Current.For(kind).HandSet),
            v => SettingsText.Option(v),
            () => HandVariants.NormalizeFor(kind,
                SettingsHost.Current.For(kind).HandSet,
                SettingsHost.Current.For(kind).HandVariant),
            value => Mutate(() =>
            {
                MerchantSkinSettings skin = SettingsHost.Current.For(kind);
                skin.HandVariant = HandVariants.NormalizeFor(kind, skin.HandSet, value);
            }),
            SettingsText.Hint("handVariant"), refreshers);

        MerchantSkinSettings Current() => SettingsHost.Current.For(kind);
        AddToggleRow(column, SettingsText.Field("showAnklet"),
            () => Current().ShowAnklet,
            () => Current().CanToggleAnklet(kind),
            pressed =>
            {
                if (Current().CanToggleAnklet(kind)) Mutate(() => Current().ShowAnklet = pressed);
            },
            () => SettingsText.Hint(SkeletonSetAssets.IsFakeHandArt(kind, Current().HandSet)
                ? "ankletUnavailable" : Current().CanToggleAnklet(kind) ? "anklet" : "ankletNeedsFoot"),
            refreshers);

        if (kind == MerchantKind.Real)
        {
            AddToggleRow(column, SettingsText.Field("showLeg"),
                () => SettingsHost.Current.RealMerchant.ShowInventoryLeg,
                () => SettingsJson.CanToggleInventoryLeg(SettingsHost.Current.RealMerchant, MerchantKind.Real),
                pressed => Mutate(() =>
                {
                    // 只有"手 + 本套美术"时才允许写入；其它组合保持玩家偏好不变
                    MerchantSkinSettings realSkin = SettingsHost.Current.RealMerchant;
                    if (SettingsJson.CanToggleInventoryLeg(realSkin, MerchantKind.Real))
                    {
                        realSkin.ShowInventoryLeg = pressed;
                    }
                }),
                () => !SettingsJson.UsesOwnArt(SettingsHost.Current.RealMerchant, MerchantKind.Real)
                    ? SettingsText.Hint("legUnavailable")
                    : SettingsJson.IsFootLike(SettingsHost.Current.RealMerchant.HandVariant)
                        ? SettingsText.Hint("legNeedsHand")
                        : SettingsText.Hint("leg"),
                refreshers);
        }
    }

    public static void AddVoiceRows(VBoxContainer column, List<Action>? refreshers = null)
    {
        AddDropdownRow(column, SettingsText.Field("language"),
            () => SettingsText.VoiceLanguageOptions,
            v => SettingsText.Option(v),
            () => SettingsHost.Current.Voice.Language,
            value => Mutate(() => SettingsHost.Current.Voice.Language = VoiceLanguages.Normalize(value)),
            null, refreshers);

        if (SettingsText.ContextualVoice)
        {
            AddDropdownRow(column, SettingsText.Field("tone"),
                () => VoiceTones.ForLanguage(SettingsHost.Current.Voice.Language),
                v => SettingsText.ToneLabel(SettingsOptions.ToToneOption(v, SettingsHost.Current.Voice.Language)),
                () => SettingsHost.Current.Voice.Tone,
                value => Mutate(() => SettingsHost.Current.Voice.Tone = VoiceTones.Normalize(value)),
                null, refreshers);
        }

        AddSliderRow(column, SettingsText.Field("volume"), -12, 12, 1,
            () => SettingsHost.Current.Voice.VolumeDb,
            db => $"{db:+0;-0;0} dB",
            value => Mutate(() => SettingsHost.Current.Voice.VolumeDb = value),
            refreshers);
    }

    private static void Mutate(Action mutate)
    {
        try
        {
            SettingsHost.Mutate(_ => mutate());
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Merchant2CuteII] applying setting failed: {ex}");
        }
    }
}
