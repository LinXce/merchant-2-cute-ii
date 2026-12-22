using System;
using System.Collections.Generic;
using Godot;
using Merchant2CuteII.script.Compat;
using static Merchant2CuteII.script.Settings.SettingsText;
using static Merchant2CuteII.script.Settings.SettingsTheme;

namespace Merchant2CuteII.script.Settings;

/// <summary>独立预览。只读取外观和本 Mod 的资源，不进入商店、不挂载 PCK、不切换提供者。</summary>
internal sealed class MerchantSettingsPreview
{
    private enum Page { Body, Foul, Hand, Blitz }
    private readonly Dictionary<Page, Button> _tabs = new();
    private readonly Control _stage = new()
    {
        Name = "Stage", ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore,
        SizeFlagsVertical = Control.SizeFlags.ExpandFill, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
    };
    private readonly Label _title = Label("", 26, Text);
    private readonly Label _detail = Label("", 18, SettingsTheme.Hint);
    private MerchantKind _kind;
    private Page _page;
    private (bool FakeBody, string Hand, bool Leg)? _previous;
    private (string Key, bool Leg)? _shown;
    private Node2D? _visual;
    private Sprite2D? _leg;
    private Rect2 _bounds;

    internal bool Blitz => _page == Page.Blitz;

    internal MerchantSettingsPreview(VBoxContainer column, Action changed)
    {
        var strip = Tabs(column);
        void Tab(Page page, string text)
        {
            var button = Button("Preview" + page, text, 20, true);
            button.Pressed += () =>
            {
                _page = page;
                Refresh(_kind);
                changed();
            };
            strip.AddChild(button);
            _tabs.Add(page, button);
        }
        Tab(Page.Body, T("Portrait", "立绘"));
        Tab(Page.Foul, T("Foul", "腐蚀"));
        Tab(Page.Hand, T("Hands", "手脚"));
        if (VersionProfile.HasBlitzMerchant) Tab(Page.Blitz, T("Blitz", "极速"));

        column.AddChild(_stage);
        _stage.Resized += Fit;
        _title.HorizontalAlignment = _detail.HorizontalAlignment = HorizontalAlignment.Center;
        _title.Name = "PreviewName";
        _detail.Name = "PreviewDetail";
        column.AddChild(_title);
        column.AddChild(_detail);
    }

    internal void Release()
    {
        // 子菜单可能一直留在栈里。关闭时释放预览，隐藏期间不驱动 Spine。
        _shown = null;
        if (GodotObject.IsInstanceValid(_visual)) { _visual!.Hide(); _visual.QueueFree(); }
        _visual = null;
        ReleaseLeg();
    }

    private void ReleaseLeg()
    {
        if (GodotObject.IsInstanceValid(_leg)) { _leg!.Hide(); _leg.QueueFree(); }
        _leg = null;
    }

    internal void Refresh(MerchantKind kind)
    {
        var skin = SettingsHost.Current.For(kind);
        bool fakeBody = SkeletonSetAssets.IsFakeBodyArt(kind, skin.BodySet);
        bool fakeHand = SkeletonSetAssets.IsFakeHandArt(kind, skin.HandSet);
        string hand = (fakeHand ? "fake_" : "real_") + skin.HandAnimations(kind)[0];
        bool leg = SettingsJson.ShouldShowInventoryLeg(skin, kind);

        if (_kind != kind) _page = _page == Page.Hand ? Page.Hand : Page.Body;
        else if (_previous is { } last)
        {
            if (last.FakeBody != fakeBody) _page = Page.Body;
            else if (last.Hand != hand || last.Leg != leg) _page = Page.Hand;
        }
        _kind = kind;
        _previous = (fakeBody, hand, leg);
        _tabs[Page.Foul].Visible = !fakeBody;
        if (_tabs.TryGetValue(Page.Blitz, out var blitz)) blitz.Visible = kind == MerchantKind.Real;
        if (!_tabs[_page].Visible) _page = Page.Body;
        foreach (var pair in _tabs) SelectTab(pair.Value, pair.Key == _page);

        string key;
        switch (_page)
        {
            case Page.Hand:
                key = hand;
                _title.Text = Option(skin.HandVariant);
                bool anklet = fakeHand ? skin.HandVariant == HandVariants.Foot : skin.CanToggleAnklet(kind) && skin.ShowAnklet;
                _detail.Text = ArtOwner(fakeHand) + (anklet ? T("  ·  Anklet", "  ·  脚链")
                    : leg ? T("  ·  Leg overlay", "  ·  腿部贴图") : "");
                break;
            case Page.Blitz:
                key = "blitz";
                _title.Text = T("Blitz merchant", "极速商人");
                _detail.Text = T("Blitz uses a separate portrait.", "极速模式使用独立立绘");
                break;
            default:
                key = fakeBody ? "fake" : _page == Page.Foul ? "foul" : "real";
                _title.Text = Section(fakeBody ? "fake" : "real");
                _detail.Text = kind == MerchantKind.Fake ? T("Event shop", "事件商店")
                    : _page == Page.Foul ? T("Regular shop  ·  Foul", "普通商店  ·  腐蚀")
                    : T("Regular shop  ·  Idle", "普通商店  ·  待机");
                break;
        }

        bool overlay = _page == Page.Hand && leg;
        if (_shown == (key, overlay)) return;
        // 只开关腿部时复用前景，避免重新解码手部贴图并替换正在显示的节点。
        if (_shown?.Key != key) Release();
        try
        {
            if (overlay && _leg == null)
            {
                _leg = Frame("leg");
                _stage.AddChild(_leg);
                _stage.MoveChild(_leg, 0);
            }
            else if (!overlay) ReleaseLeg();
            if (_visual == null && (_page == Page.Hand || !TryPortrait(skin)))
            {
                _visual = Frame(key);
                _bounds = ((Sprite2D)_visual).GetRect();
                _stage.AddChild(_visual);
            }
            _shown = (key, overlay);
            Fit();
        }
        catch (Exception ex)
        {
            Release();
            _detail.Text = T("Preview unavailable", "暂时无法预览");
            GD.PrintErr($"[Merchant2CuteII] preview {key}: {ex.Message}");
        }
    }

    private bool TryPortrait(MerchantSkinSettings skin)
    {
        // 只加载包内专用路径。旧版、管理器隔离、缺扩展时用 DLL 内的同一姿势。
        if (VersionProfile.LegacyAnimationSignature || !ClassDB.ClassExists("SpineSprite")
            || !ClassDB.CanInstantiate("SpineSprite")) return false;
        string path = Blitz ? BlitzMerchantCompatibility.CustomBodySkeletonPath :
            SkeletonSetAssets.IosExport(SkeletonSetAssets.BodyTresPath(_kind, skin.BodySet));
        Node2D? sprite = null;
        try
        {
            if (!ResourceLoader.Exists(path) || ResourceLoader.Load(path) is not { } data) return false;
            string clip = Blitz ? "animation" : _page == Page.Foul ? AnimationLogic.FoulPotionAnimation : "idle_loop";
            using var native = ClassDB.Instantiate("SpineSprite");
            sprite = native.As<Node2D>();
            sprite.Name = "Portrait";
            sprite.Set("skeleton_data_res", data);
            _stage.AddChild(sprite);
            using var state = sprite.Call("get_animation_state");
            if (state.AsGodotObject() is not { } animation) return false;
            using var entry = animation.Call("set_animation", clip, true, 0);
            if (entry.AsGodotObject() == null) return false;
            using var update = sprite.Call("update_skeleton", 0.05f);
            using var skeleton = sprite.Call("get_skeleton");
            if (skeleton.AsGodotObject() is not { } instance) return false;
            using var bounds = instance.Call("get_bounds");
            _bounds = bounds.AsRect2();
            if (!_bounds.HasArea() || !_bounds.IsFinite()) return false;
            // 复用商店的本地日期和皮肤归属判断，不新增设置项。
            MerchantChristmasHat.Watch(sprite, _kind);
            _visual = sprite;
            return true;
        }
        catch (Exception ex)
        {
            GD.Print($"[Merchant2CuteII] using still preview: {ex.Message}");
            return false;
        }
        finally
        {
            if (sprite != null && _visual != sprite) { sprite.Hide(); sprite.QueueFree(); }
        }
    }

    private static Sprite2D Frame(string key)
    {
        using var stream = typeof(MerchantSettingsPreview).Assembly.GetManifestResourceStream($"Merchant2CuteII.Preview.{key}.webp")
            ?? throw new InvalidOperationException($"Missing preview {key}");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using var image = new Image();
        if (image.LoadWebpFromBuffer(bytes) != Error.Ok) throw new InvalidOperationException($"Invalid preview {key}");
        image.GenerateMipmaps();
        return new Sprite2D { Name = "Frame_" + key, Texture = ImageTexture.CreateFromImage(image) };
    }

    private void FitHand(Vector2 size)
    {
        // 预览帧分别裁切过，像素尺寸不再等价。先还原购买界面的尺寸，再统一缩放。
        // MerchantHandContainer 缩放 0.4。真、假商人的手部骨架分别高 2324、2416。
        float zoom = Mathf.Min(size.X / 1120f, size.Y / 1160f);
        float height = _shown?.Key switch
        {
            "real_default" => 2324f * .4f,
            "fake_default" => 2416f * .4f,
            // 脚部单独展示，限制长款的高度，给脚趾和脚链留出空间。
            _ => 1136f
        };
        var hand = _visual!;
        hand.RotationDegrees = 13;
        hand.Scale = Vector2.One * (height * zoom / _bounds.Size.Y);
        hand.Position = new Vector2(size.X * .52f, height * zoom * .415f);

        if (_leg == null) return;
        // leg.png 原始尺寸 2048 × 1536，使用与实际商品界面相同的倾角和缩放。
        float legWidth = 2048f * ModConfig.Merchant.LegScale.X * zoom;
        _leg.RotationDegrees = ModConfig.Merchant.LegRotationDegrees;
        _leg.Scale = Vector2.One * (legWidth / _leg.GetRect().Size.X);
        var bottom = new Vector2(0, _leg.GetRect().Size.Y * _leg.Scale.Y * .5f);
        _leg.Position = new Vector2(size.X * .535f, 375f * zoom) - bottom.Rotated(_leg.Rotation);
    }

    private void Fit()
    {
        if (_visual == null || !_bounds.HasArea() || !_stage.Size.IsFinite()) return;
        Vector2 size = _stage.Size;
        if (size.X <= 0 || size.Y <= 0) return;
        if (_page == Page.Hand)
        {
            FitHand(size);
            return;
        }
        float zoom = Mathf.Min(size.X * .99f / _bounds.Size.X, size.Y * .9f / _bounds.Size.Y);
        _visual.Scale = Vector2.One * zoom;
        _visual.Position = size * new Vector2(.5f, .526f) - _bounds.GetCenter() * zoom;
    }
}
