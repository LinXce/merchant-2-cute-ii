using System.Runtime.CompilerServices;
using Godot;

namespace Merchant2CuteII.script.Settings;

/// <summary>没有投药骨骼动画时，仅让当前立绘短暂后仰并泛绿，点击区域保持原位。</summary>
internal sealed class PotionReaction
{
    private static readonly ConditionalWeakTable<Node2D, PotionReaction> Active = new();
    private readonly Node2D _visual;
    private readonly Tween _tween;
    private readonly Color _color;
    private readonly float _angle;

    internal static void Play(Node2D visual)
    {
        if (Active.TryGetValue(visual, out var previous)) previous.Cancel();
        Active.Add(visual, new PotionReaction(visual));
    }

    private PotionReaction(Node2D visual)
    {
        _visual = visual;
        _color = visual.Modulate;
        _angle = visual.Rotation;
        _tween = visual.CreateTween();
        visual.TreeExiting += Cancel;
        _tween.TweenMethod(Callable.From<float>(Pose), 0f, 1f, 0.10)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _tween.TweenMethod(Callable.From<float>(Pose), 1f, 0f, 0.42)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _tween.Finished += Restore;
    }

    private void Pose(float weight)
    {
        _visual.Rotation = _angle + 0.045f * weight;
        _visual.Modulate = _color.Lerp(_color * new Color(0.68f, 1f, 0.62f), weight);
    }

    private void Cancel()
    {
        if (_tween.IsValid()) _tween.Kill();
        Restore();
    }

    private void Restore()
    {
        _visual.TreeExiting -= Cancel;
        _visual.Rotation = _angle;
        _visual.Modulate = _color;
        Active.Remove(_visual);
    }
}
