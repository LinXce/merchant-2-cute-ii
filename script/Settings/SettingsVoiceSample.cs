using System;
using Godot;
using Merchant2CuteII.script.Compat;
using static Merchant2CuteII.script.Settings.SettingsText;

namespace Merchant2CuteII.script.Settings;

/// <summary>手动试听使用本页的播放器，不消耗店内语音轮换，也不拦截游戏 SFX。</summary>
internal sealed class SettingsVoiceSample
{
    private readonly Button _button = SettingsTheme.Button("PlaySample", T("Listen", "试听"), 18);
    private readonly AudioStreamPlayer _audio = new() { Name = "VoiceSample", Bus = "SFX" };
    private string? _path;
    private MerchantKind _kind;

    internal SettingsVoiceSample(Control row)
    {
        _button.CustomMinimumSize = new Vector2(116, 40);
        row.AddChild(_button);
        row.AddChild(_audio);
        _button.Pressed += PlayOrStop;
        _audio.Finished += Stop;
    }

    internal void Refresh(MerchantKind kind, bool blitz)
    {
        var voice = SettingsHost.Current.Voice;
        string group = blitz ? "blitz_open" : kind == MerchantKind.Real ? "real_open" : "fake_welcome";
        string? path = voice.Language switch
        {
            VoiceLanguages.Default => null,
            _ when ContextualVoice => $"res://debug_audio/merchant2cute_ii/{voice.Language}/{voice.Tone}/{group}_01.wav",
            VoiceLanguages.Japanese => "res://debug_audio/jp/welcome.mp3",
            VoiceLanguages.Chinese => kind == MerchantKind.Real ? "res://debug_audio/zh/welcome1.wav" : "res://debug_audio/zh/welcome2.wav",
            _ => null
        };
        if (_path != path || _kind != kind) Stop();
        _kind = kind;
        _path = path;
        _audio.VolumeLinear = ContextualVoice ? MerchantVoiceMix.Gain(voice) : voice.LinearGain;
        _button.Disabled = path == null;
        _button.TooltipText = path == null ? T("Select a custom voice first.", "选择自定义语音后可试听。") : Hint("voice");
    }

    private void PlayOrStop()
    {
        if (_audio.Playing || _path == null) { Stop(); return; }
        try
        {
            var stream = ResourceLoader.Exists(_path) ? ResourceLoader.Load<AudioStream>(_path)
                : SkinChangerCompatibility.IsManaged ? SkinChangerCompatibility.LoadResource(_path, _button, _kind) as AudioStream : null;
            if (stream != null && stream.GetLength() > 0)
            {
                _audio.Bus = ContextualVoice ? MerchantVoiceMix.PlaybackBus() : "SFX";
                _audio.Stream = stream;
                _audio.Play();
                if (_audio.Playing) { _button.Text = T("Stop", "停止"); return; }
            }
        }
        catch (Exception ex)
        {
            GD.Print($"[Merchant2CuteII] sample unavailable: {ex.Message}");
        }
        Stop();
        _button.Text = T("Unavailable", "暂无试听");
    }

    internal void Stop()
    {
        _audio.Stop();
        _audio.Stream = null;
        _button.Text = T("Listen", "试听");
    }
}
