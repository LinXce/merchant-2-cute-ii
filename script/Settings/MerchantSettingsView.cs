using System;
using System.Collections.Generic;
using Godot;
using static Merchant2CuteII.script.Settings.SettingsText;
using static Merchant2CuteII.script.Settings.SettingsTheme;

namespace Merchant2CuteII.script.Settings;

/// <summary>子菜单和弹窗共用的双栏。仅左栏的设置列表滚动，标题、保存状态和预览固定。</summary>
internal sealed class MerchantSettingsView
{
    private static readonly Vector2 Design = new(1376, 844);
    private const int LeftWidth = 780;
    private const int Gap = 40;
    private readonly Control _root = new() { Name = "MerchantSettingsView", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _layout = new() { Name = "Columns", Size = Design };
    private readonly ScrollContainer _scroll = new()
    {
        Name = "SettingsScroll", SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
    };
    private readonly Button _shop = Button("ShopMerchant", Section("real"), 24, true);
    private readonly Button _reverse = Button("ReverseMerchant", Section("fake"), 24, true);
    private readonly VBoxContainer _real = new() { Name = "ShopOptions" };
    private readonly VBoxContainer _fake = new() { Name = "ReverseOptions", Visible = false };
    private readonly Label _status = Label("", 18, SettingsTheme.Hint);
    private readonly List<Action> _refreshers = new();
    private readonly MerchantSettingsPreview _preview;
    private readonly SettingsVoiceSample _sample;
    private MerchantKind _kind;

    internal static Control Create(Action? close = null) => new MerchantSettingsView(close)._root;

    // 以 16:9 为基准，1920×1080 时两侧各留约 270，分栏之间另留 40。
    // 窄屏用宽度限制，超宽屏用高度限制，不拉伸立绘。
    internal static Vector2I PanelSize(Vector2 viewport)
    {
        float scale = Mathf.Min(viewport.X * .74f / Design.X, viewport.Y * .79f / Design.Y);
        return (Vector2I)(Design * scale).Round();
    }

    private MerchantSettingsView(Action? close)
    {
        SettingsHost.EnsureLoaded();
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_layout);
        var left = Column("Settings", 0, LeftWidth);
        var right = Column("Preview", LeftWidth + Gap, Design.X - LeftWidth - Gap);
        Heading(left, Title);
        _status.Name = "SaveStatus";
        _status.MouseFilter = Control.MouseFilterEnum.Stop;
        var previewHeading = Heading(right, T("Preview", "外观预览"));
        if (close != null)
        {
            var dismiss = Button("CloseSettings", "×", 29);
            dismiss.CustomMinimumSize = new Vector2(46, 42);
            dismiss.TooltipText = T("Close", "关闭");
            dismiss.Pressed += close;
            previewHeading.AddChild(dismiss);
        }

        _preview = new MerchantSettingsPreview(right, RefreshVoice);
        var tabs = Tabs(left);
        tabs.AddChild(_shop);
        tabs.AddChild(_reverse);
        _shop.Pressed += () => Select(MerchantKind.Real);
        _reverse.Pressed += () => Select(MerchantKind.Fake);
        SelectTab(_shop, true);

        left.AddChild(_scroll);
        var fields = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        fields.AddThemeConstantOverride("separation", 9);
        _scroll.AddChild(fields);
        fields.AddChild(_real);
        fields.AddChild(_fake);
        _real.AddThemeConstantOverride("separation", 0);
        _fake.AddThemeConstantOverride("separation", 0);
        SettingsRows.AddMerchantRows(_real, MerchantKind.Real, _refreshers);
        SettingsRows.AddMerchantRows(_fake, MerchantKind.Fake, _refreshers);

        var voiceBar = new HBoxContainer { TooltipText = SettingsText.Hint("voice") };
        voiceBar.AddThemeConstantOverride("separation", 16);
        fields.AddChild(voiceBar);
        voiceBar.AddChild(Label(Section("voice"), 24, Gold));
        voiceBar.AddChild(Label(T("Shared by both merchants", "两位商人共用"), 17, SettingsTheme.Hint));
        voiceBar.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _sample = new SettingsVoiceSample(voiceBar);
        var voice = new VBoxContainer { Name = "VoiceOptions" };
        voice.AddThemeConstantOverride("separation", 0);
        fields.AddChild(voice);
        SettingsRows.AddVoiceRows(voice, _refreshers);

        left.AddChild(Divider());
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 12);
        left.AddChild(footer);
        var tip = Label("", 17, SettingsTheme.Hint);
        tip.Name = "ApplyHint";
        tip.CustomMinimumSize = new Vector2(0, 30);
        tip.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        tip.MouseFilter = Control.MouseFilterEnum.Stop;
        tip.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        footer.AddChild(tip);
        footer.AddChild(_status);
        _refreshers.Add(() =>
        {
            bool failed = SettingsStore.LastSaveSucceeded == false;
            tip.Text = failed
                ? T("Changes could not be saved. ", "本次修改未能保存。") + SettingsStore.LastError
                : T("Art sets change on your next visit. Other settings apply immediately.",
                    "美术来源在下次进店时生效，款式、脚链和语音即时生效。");
            tip.AddThemeColorOverride("font_color", failed ? Danger : SettingsTheme.Hint);
            tip.TooltipText = failed ? tip.Text : "";
        });

        void Layout()
        {
            Vector2 available = close == null ? PanelSize(_root.Size) : _root.Size;
            float scale = Mathf.Min(available.X / Design.X, available.Y / Design.Y);
            if (scale <= 0) return;
            _layout.Scale = Vector2.One * scale;
            _layout.Position = ((_root.Size - Design * scale) * .5f).Round();
        }
        _root.Resized += Layout;
        _root.Ready += () => { Layout(); Refresh(); };
        _root.VisibilityChanged += () =>
        {
            if (!_root.IsNodeReady()) return;
            if (_root.IsVisibleInTree()) Refresh();
            else { _sample.Stop(); _preview.Release(); }
        };
        _root.TreeEntered += () => SettingsHost.Changed += Refresh;
        _root.TreeExiting += () => SettingsHost.Changed -= Refresh;
    }

    private VBoxContainer Column(string name, int x, float width)
    {
        var column = new VBoxContainer
        {
            Name = name, Position = new Vector2(x, 0), Size = new Vector2(width, Design.Y)
        };
        column.AddThemeConstantOverride("separation", 12);
        _layout.AddChild(column);
        return column;
    }

    private static HBoxContainer Heading(VBoxContainer column, string title)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 48) };
        var label = Label(title, 30, Gold, true);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        row.AddChild(label);
        column.AddChild(row);
        return row;
    }

    private void Select(MerchantKind kind)
    {
        bool shop = kind == MerchantKind.Real;
        _kind = kind;
        SelectTab(_shop, shop);
        SelectTab(_reverse, !shop);
        _real.Visible = shop;
        _fake.Visible = !shop;
        _scroll.ScrollVertical = 0;
        Refresh();
    }

    private void RefreshVoice() => _sample.Refresh(_kind, _preview.Blitz);

    private void Refresh()
    {
        if (!_root.IsVisibleInTree()) return;
        foreach (var refresh in _refreshers) refresh();
        bool? saved = SettingsStore.LastSaveSucceeded;
        _status.Text = saved switch
        {
            true => T("Saved", "已自动保存"),
            false => T("Save failed", "保存失败"),
            null => T("Auto-save", "自动保存")
        };
        _status.AddThemeColorOverride("font_color", saved == false ? Danger : SettingsTheme.Hint);
        _status.TooltipText = (saved == false ? SettingsStore.LastError + "\n" : "")
            + ProjectSettings.GlobalizePath(SettingsStore.ActivePath);
        _preview.Refresh(_kind);
        RefreshVoice();
    }
}
