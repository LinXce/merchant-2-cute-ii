using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace Merchant2CuteII.script.Settings;

/// <summary>设置栈里的整页使用原版返回按钮，和 Mod 详情弹窗共用同一个视图。</summary>
public partial class MerchantSettingsSubmenu : NSubmenu
{
    internal const string BackButtonScene = "res://scenes/ui/back_button.tscn";
    private Control _view = null!;
    private UiLanguage _language;
    private Control? _first;
    protected override Control? InitialFocusedControl => _first;

    public override void _Ready()
    {
        SettingsLocale.Sync();
        // 先隐藏，等栈 Push 再创建首帧，避免首开时把同一副骨架加载两次。
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        BuildView();

        // NSubmenu.ConnectSignals 依赖真正的 NBackButton。置于最上层，避免被列表吃掉输入。
        var back = ResourceLoader.Load<PackedScene>(BackButtonScene).Instantiate();
        back.Name = "BackButton";
        AddChild(back);
        ConnectSignals();
    }

    private void BuildView()
    {
        _language = SettingsText.Language;
        _view = MerchantSettingsView.Create();
        AddChild(_view);
        MoveChild(_view, 0);
        _first = _view.FindChild("ShopMerchant", true, false) as Control;
    }

    internal void RefreshLanguage()
    {
        SettingsLocale.Sync();
        if (_language == SettingsText.Language) return;
        _lastFocusedControl = null;
        RemoveChild(_view);
        _view.QueueFree();
        BuildView();
    }
}
