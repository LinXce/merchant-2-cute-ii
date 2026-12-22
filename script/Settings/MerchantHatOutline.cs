using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Merchant2CuteII.script.Settings;

/// <summary>跟随原商人按钮的描边。投药瞄准等状态以实际 Spine 皮肤为准。</summary>
internal static class MerchantHatOutline
{
    private static readonly string[] Events = { "Focused", "Unfocused", "Released" };
    private static Shader? _shader;
    private static ShaderMaterial? _white, _gold;

    internal static void Bind(Node2D visual, Sprite2D hat, bool blitz)
    {
        NMerchantButton? button = null;
        // 游戏发出信号后才切皮肤。延迟到当前帧末，鼠标和手柄走同一路径。
        var changed = Callable.From<Node>(_ => Sync(visual, hat, blitz));
        hat.TreeEntered += () =>
        {
            for (Node? n = visual.GetParent(); n != null; n = n.GetParent())
            {
                if (n is not NMerchantButton owner) continue;
                button = owner;
                foreach (string signal in Events)
                    if (button.HasSignal(signal)) button.Connect(signal, changed, (uint)GodotObject.ConnectFlags.Deferred);
                break;
            }
            Sync(visual, hat, blitz);
        };
        hat.TreeExiting += () =>
        {
            if (button != null && GodotObject.IsInstanceValid(button))
                foreach (string signal in Events)
                    if (button.IsConnected(signal, changed)) button.Disconnect(signal, changed);
            button = null;
        };
    }

    private static void Sync(Node2D visual, Sprite2D hat, bool blitz)
    {
        if (!GodotObject.IsInstanceValid(hat) || !hat.IsInsideTree() || !GodotObject.IsInstanceValid(visual)) return;
        using Variant skeleton = visual.Call("get_skeleton");
        if (skeleton.AsGodotObject() is not { } shared || !shared.HasMethod("get_skin")) return;
        using Variant value = shared.Call("get_skin");
        using GodotObject? skin = value.AsGodotObject();
        using Variant name = skin?.Call("get_name") ?? default;
        hat.Material = skin != null && name.AsString() == "outline"
            ? (blitz ? _gold ??= Stroke(true) : _white ??= Stroke(false)) : null;
    }

    private static ShaderMaterial Stroke(bool blitz)
    {
        _shader ??= new Shader { Code = """
            shader_type canvas_item;
            uniform vec4 edge : source_color;
            uniform float radius;
            varying vec4 tint;
            void vertex() { tint = COLOR; }
            void fragment() {
                vec4 hat = texture(TEXTURE, UV);
                float alpha = hat.a;
                for (int i = 0; i < 12; ++i) {
                    float angle = TAU * float(i) / 12.0;
                    vec2 sample_uv = UV + vec2(cos(angle), sin(angle)) * radius * TEXTURE_PIXEL_SIZE;
                    alpha = max(alpha, texture(TEXTURE, sample_uv).a);
                }
                // The brim meets the hood here. Leave that seam free of a second outline.
                float seam = 0.69 + 0.23 * smoothstep(0.77, 0.89, UV.x);
                float outside = 1.0 - smoothstep(seam - 0.03, seam + 0.03, UV.y);
                COLOR = mix(hat, vec4(mix(edge.rgb, hat.rgb, hat.a), alpha), outside) * tint;
            }
            """ };
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("edge", blitz ? new Color("efc94c") : Colors.White);
        material.SetShaderParameter("radius", blitz ? 30f : 16.5f);
        return material;
    }
}
