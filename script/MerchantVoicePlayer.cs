using System;
using System.Collections.Generic;
using Godot;
using Merchant2CuteII.script.Compat;
using Merchant2CuteII.script.Settings;

namespace Merchant2CuteII.script;

/// <summary>0.115 起的三语录音共用一条通向 SFX 的语音总线。保留用户调节值和原版音效的电平。</summary>
internal static class MerchantVoiceMix
{
    private const string BusName = "Merchant2CuteII.Voice";
    private const string Output = "SFX";

    // 旧中文原声约 -18 LUFS，其他音色约 -22 LUFS。仅在播放时校准，不改原文件或音量设置。
    internal static float Gain(VoiceSettings voice) =>
        voice.Language == VoiceLanguages.Chinese && voice.Tone == VoiceTones.Classic
            ? Mathf.DbToLinear(voice.VolumeDb - 4f) : voice.LinearGain;

    internal static string PlaybackBus()
    {
        // 只在播放时建立。Skin Changer 重新加载提供者时复用，游戏重置音频布局后再重建。
        int index = AudioServer.GetBusIndex(BusName);
        if (index >= 0) return AudioServer.GetBusSend(index) == Output ? BusName : Output;
        if (AudioServer.GetBusIndex(Output) < 0) return Output;

        // 新录音有效语段比旧开场白低约 6 dB。仅压低过强的瞬时峰值，不给整个 SFX 加效果。
        var limiter = new AudioEffectHardLimiter { PreGainDb = 6f, CeilingDb = -1f, Release = .35f };
        index = AudioServer.BusCount;
        AudioServer.AddBus();
        AudioServer.SetBusName(index, BusName);
        AudioServer.SetBusSend(index, Output);
        AudioServer.AddBusEffect(index, limiter);
        return BusName;
    }
}

/// <summary>一间商店最多一个自己的 SFX 播放器。场景离树或换音色时只停止本模组的声音。</summary>
internal sealed class MerchantVoicePlayer
{
    private static readonly Dictionary<string, int> LastTake = new();
    private static WeakReference<MerchantVoicePlayer>? _active;
    private AudioStreamPlayer? _player;
    private string? _lastGroup;
    private ulong _started;
    private (string Language, string Tone) _voice;
    private float _sourceVolume;

    internal static void SyncActiveSettings()
    {
        if (_active == null || !_active.TryGetTarget(out var current)
            || !GodotObject.IsInstanceValid(current._player) || !current._player!.Playing) return;

        var voice = SettingsHost.Current.Voice;
        if (current._voice != (voice.Language, voice.Tone)) current.Stop();
        else current._player.VolumeLinear = Mathf.Max(0f, current._sourceVolume * MerchantVoiceMix.Gain(voice));
    }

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
        // 两种经典配音分别从旧录音所在的 01 开始，切换语言互不消耗次数。
        bool classic = voice.Tone == VoiceTones.Classic;
        string rotation = classic ? voice.Language + ":classic:" + group : group;
        int take = LastTake.TryGetValue(rotation, out int last) ? last % count + 1
            : classic ? 1 : Random.Shared.Next(1, count + 1);
        string path = voice.ShopClipPath(group, take);
        // 管理器既可以直接挂载整包，也可以将提供者的资源隔离。调用方已经对当前商人检查归属。
        var stream = ResourceLoader.Exists(path)
            ? ResourceLoader.Load<AudioStream>(path)
            : SkinChangerCompatibility.IsManaged
                ? SkinChangerCompatibility.LoadResource(path, parent, kind) as AudioStream
                : null;
        if (stream == null || stream.GetLength() <= 0)
        {
            MerchantShopVoice.Report($"missing voice {path}");
            return false;
        }

        if (!GodotObject.IsInstanceValid(_player))
        {
            _player = new AudioStreamPlayer { Name = "Merchant2CuteIIVoice" };
            parent.AddChild(_player);
            _player.TreeExiting += Stop;
        }
        if (!_player!.IsInsideTree() || _player.IsQueuedForDeletion()) return false;
        StopActive();
        _player.Bus = MerchantVoiceMix.PlaybackBus();
        _player.Stream = stream;
        _player.VolumeLinear = Mathf.Max(0f, volume * MerchantVoiceMix.Gain(voice));
        _player.Play();
        if (!_player.Playing) return false;

        LastTake[rotation] = take;
        _voice = (voice.Language, voice.Tone);
        _sourceVolume = volume;
        _lastGroup = group;
        _started = Time.GetTicksMsec();
        _active = new(this);
        return true;
    }
}
