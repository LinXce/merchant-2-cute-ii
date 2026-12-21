using System;
using System.Collections.Generic;
using Godot;
using Merchant2CuteII.script.Compat;
using Merchant2CuteII.script.Settings;

namespace Merchant2CuteII.script;

/// <summary>一间商店最多一个自己的 SFX 播放器。场景离树或换音色时只停止本模组的声音。</summary>
internal sealed class MerchantVoicePlayer
{
    private static readonly Dictionary<string, int> LastTake = new();
    private static WeakReference<MerchantVoicePlayer>? _active;
    private AudioStreamPlayer? _player;
    private string? _lastGroup;
    private ulong _started;

    internal static void StopActive()
    {
        if (_active != null && _active.TryGetTarget(out var current)) current.Stop();
    }

    internal void Stop()
    {
        if (!GodotObject.IsInstanceValid(_player)) return;
        _player!.Stop();
        _player.Stream = null;
        _lastGroup = null;
    }

    private bool Merge(string group)
    {
        if (!GodotObject.IsInstanceValid(_player) || !_player!.Playing) return false;
        ulong elapsed = Time.GetTicksMsec() - _started;
        // 领主阳伞会连续购买。保留第一句，最后一次极速选择仍可立即报结算。
        if (IsSale(group) && IsSale(_lastGroup)) return true;
        return group == _lastGroup && elapsed < 1200;
    }

    private static bool IsSale(string? group) =>
        group is "real_card" or "real_remove" or "real_potion" or "real_relic" or "real_buy" or "fake_buy" or "blitz_pick";

    internal bool Play(Node parent, MerchantKind kind, string group, int count, float volume)
    {
        if (Merge(group)) return true;
        var voice = SettingsHost.Current.Voice;
        // 只用本机随机源起步，之后轮换。同组的备选都能听到，不消费游戏随机数。
        int take = LastTake.TryGetValue(group, out int last) ? last % count + 1 : Random.Shared.Next(1, count + 1);
        string path = $"res://debug_audio/merchant2cute_ii/{voice.Language}/{voice.Tone}/{group}_{take:00}.wav";
        // 管理器既可以直接挂载整包，也可以将提供者的资源隔离。调用方已经对当前商人检查归属。
        var stream = ResourceLoader.Exists(path)
            ? ResourceLoader.Load<AudioStreamWav>(path)
            : SkinChangerCompatibility.IsManaged
                ? SkinChangerCompatibility.LoadResource(path, parent, kind) as AudioStreamWav
                : null;
        if (stream == null || stream.GetLength() <= 0)
        {
            MerchantShopVoice.Report($"missing voice {path}");
            return false;
        }

        if (!GodotObject.IsInstanceValid(_player))
        {
            _player = new AudioStreamPlayer { Name = "Merchant2CuteIIVoice", Bus = "SFX" };
            parent.AddChild(_player);
            _player.TreeExiting += Stop;
        }
        if (!_player!.IsInsideTree() || _player.IsQueuedForDeletion()) return false;
        StopActive();
        _player.Stream = stream;
        _player.VolumeLinear = Mathf.Max(0f, volume * voice.LinearGain);
        _player.Play();
        if (!_player.Playing) return false;

        LastTake[group] = take;
        _lastGroup = group;
        _started = Time.GetTicksMsec();
        _active = new(this);
        return true;
    }
}
