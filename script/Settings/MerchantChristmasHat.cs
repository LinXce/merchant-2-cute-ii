using System;
using Godot;
using Merchant2CuteII.script.Compat;
using Timer = Godot.Timer;

namespace Merchant2CuteII.script.Settings;

/// <summary>每年 12 月 23 日至 31 日，仅在本机给已选用本 Mod 的商店立绘戴帽子。</summary>
internal static class MerchantChristmasHat
{
    private const string TimerName = "MerchantChristmasClock";
    private const string AnchorName = "MerchantChristmasAnchor";
    private const string ImageName = "Merchant2CuteII.SantaHat.png";
    private static ImageTexture? _texture;

    // 测试可传入独立的时钟，不影响游戏、存档或系统日期。
    internal static TimeProvider Clock { get; set; } = TimeProvider.System;
    internal static bool IsSeason(DateTime local) => local.Month == 12 && local.Day >= 23;

    // 计时器随当前立绘一起销毁。入树完成后再挂 Spine 节点，避免在 _Ready 期间重建子节点。
    internal static void Watch(Node2D visual, MerchantKind kind)
    {
        if (visual.HasNode(TimerName)) return;
        var timer = new Timer
        {
            Name = TimerName, OneShot = true, IgnoreTimeScale = true, ProcessMode = Node.ProcessModeEnum.Always
        };
        var refresh = Callable.From(() => Refresh(timer, kind));
        timer.Connect(Node.SignalName.TreeEntered, refresh, (uint)GodotObject.ConnectFlags.Deferred);
        timer.Connect(Timer.SignalName.Timeout, refresh);
        visual.AddChild(timer, false, Node.InternalMode.Back);
    }

    private static void Refresh(Timer timer, MerchantKind kind)
    {
        if (!GodotObject.IsInstanceValid(timer) || !timer.IsInsideTree() || timer.IsQueuedForDeletion()
            || timer.GetParent() is not Node2D visual || visual.IsQueuedForDeletion()) return;
        try
        {
            DateTime now = Clock.GetLocalNow().DateTime;
            // 跨夜留在店中也要生效。靠近午夜时缩短等待，平时每分钟看一次本地时钟。
            timer.Start(Math.Clamp((TimeSpan.FromDays(1) - now.TimeOfDay).TotalSeconds, 0.05, 60));
            var anchor = visual.GetNodeOrNull<Node2D>(AnchorName);
            if (!IsSeason(now) || !SkinChangerCompatibility.MayApply(visual, kind))
            {
                if (anchor != null)
                {
                    anchor.Hide();
                    anchor.QueueFree();
                }
                return;
            }

            if (anchor != null || !ClassDB.CanInstantiate("SpineBoneNode")) return;
            using Variant resource = visual.Get("skeleton_data_res");
            if (resource.AsGodotObject() is not Resource data || MountedFit(data) is not { } fit) return;

            var texture = Texture();
            using Variant native = ClassDB.Instantiate("SpineBoneNode");
            anchor = native.As<Node2D>();
            anchor.Name = AnchorName;
            visual.AddChild(anchor, false, Node.InternalMode.Back);
            // SpineBoneNode 默认 Follow，直接继承骨骼的平移、缩放和转动，不改动原有动画。
            anchor.Set("bone_name", fit.Bone);
            using Variant transform = visual.Call("get_global_bone_transform", fit.Bone);
            anchor.GlobalTransform = transform.AsTransform2D();
            var hat = new Sprite2D
            {
                Name = "MerchantChristmasHat", Texture = texture,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                Centered = false, Offset = new Vector2(-310, -390.5f),
                Position = fit.Position, RotationDegrees = fit.Angle, Scale = Vector2.One * (fit.Scale * 2)
            };
            MerchantHatOutline.Bind(visual, hat, fit.Bone == "m2c_head");
            anchor.AddChild(hat);
        }
        catch (Exception ex)
        {
            // 单个装饰不可用时停止重试，不打断商店流程。
            timer.Stop();
            GD.PushWarning($"[Merchant2CuteII] Christmas hat skipped: {ex.Message}");
        }
    }

    private readonly record struct Fit(string Bone, Vector2 Position, float Scale, float Angle);

    // 身体美术可以互换，因此根据实际挂载的骨架定位，不依赖当前房间或尚未生效的设置。
    private static Fit? MountedFit(Resource data)
    {
        bool Has(string method, string name)
        {
            using Variant result = data.Call(method, name);
            using GodotObject? entry = result.AsGodotObject();
            return entry != null;
        }

        if (Has("find_bone", "m2c_head")) return new("m2c_head", new(26, -187), 0.073f, 8.2f);
        if (Has("find_slot", "fake_ol") && Has("find_bone", "idle"))
            return new("idle", new(54, -426), 0.1265f, 7.8f);
        if (Has("find_slot", "smile") && Has("find_bone", "bone2"))
            return new("bone2", new(78, -455), 0.201f, 8.5f);
        return null;
    }

    private static ImageTexture Texture()
    {
        if (_texture != null && GodotObject.IsInstanceValid(_texture)) return _texture;
        using var stream = typeof(MerchantChristmasHat).Assembly.GetManifestResourceStream(ImageName)
            ?? throw new InvalidOperationException("Missing " + ImageName);
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        using var image = new Image();
        if (image.LoadPngFromBuffer(bytes) != Error.Ok) throw new InvalidOperationException("Invalid " + ImageName);
        // 原画 1560 × 1008。按半尺寸上传并生成缩小层级，低分辨率下帽檐不会闪烁。
        image.Resize(image.GetWidth() / 2, image.GetHeight() / 2);
        image.GenerateMipmaps();
        return _texture = ImageTexture.CreateFromImage(image);
    }
}
