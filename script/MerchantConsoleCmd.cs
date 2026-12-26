using System;
using Godot;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using Merchant2CuteII.script;
using Merchant2CuteII.script.Settings;

namespace MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;

/// <summary>
/// 控制台命令 <c>merchant</c>。
///
/// schema 2 的语法（新增按商人分别设置）：
/// <code>
/// merchant status
/// merchant real|fake hand &lt;hand|foot|white|black|foot_new|white_new|black_new|white_stirrup|black_stirrup|toggle&gt;
/// merchant real body &lt;own|other|toggle&gt;
/// merchant real|fake hand-set &lt;own|other|toggle&gt;
/// merchant real leg &lt;on|off|toggle&gt;
/// merchant real|fake anklet &lt;on|off|toggle&gt;
/// merchant voice &lt;default|jp|zh|en|toggle|db &lt;value&gt;|tone high|girl|classic&gt;
/// </code>
/// 旧语法仍然可用（会同时改两个商人，与旧版行为一致）：
/// <code>
/// merchant point hand|foot|white|black|foot_new|white_new|black_new|white_stirrup|black_stirrup|toggle|status
/// </code>
/// </summary>
public partial class MerchantConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "merchant";

    public override string Args => "status | real|fake <hand|hand-set|anklet> ... | real <body|leg> ... | point ... | voice ... | tune ... | config";

    public override string Description => "Configure the cute merchant skin: per-merchant hand variant, anklet, skeleton set, voice language, style and volume";

    public override bool IsNetworked => false;

    static MerchantConsoleCmd()
    {
        try
        {
            SettingsHost.EnsureLoaded();
            // 保留 Skin Changer 已公开的旧设置契约；只读配置，不刷新世界。
            _ = ModConfig.Options.UseFootLike;
            MerchantSettingsAvailability.EnsureAvailable();
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Merchant2CuteII] Console init failed: {ex.Message}");
        }
    }

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        string verb = args.Length > 0 ? args[0].ToLowerInvariant() : "status";

        try
        {
            return verb switch
            {
                "status" => new CmdResult(true, MerchantRuntime.DescribeCurrent()),
                "real" => ProcessMerchant(MerchantKind.Real, args),
                "fake" => ProcessMerchant(MerchantKind.Fake, args),
                "point" => ProcessPointCommand(args),
                "voice" => ProcessVoiceCommand(args),
                "tune" => ProcessTuneCommand(args),
                "config" => new CmdResult(true, SettingsStore.ActivePath + "\n" + ConfigPaths.DescribeEnvironment()),
                _ => Usage(),
            };
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Merchant2CuteII] Console command failed: {ex}");
            return new CmdResult(false, "Command failed: " + ex.Message);
        }
    }

    private static CmdResult Usage()
    {
        return new CmdResult(false,
            "Usage: merchant status | merchant real|fake hand <hand|foot|white|black|foot_new|white_new|black_new|white_stirrup|black_stirrup|toggle> | "
            + "merchant real body <own|other|toggle> | merchant real|fake hand-set <own|other|toggle> | merchant real leg <on|off|toggle> | merchant real|fake anklet <on|off|toggle> | "
            + "merchant voice ... | merchant point ... | merchant tune [offset|set|scale|reset] | merchant config");
    }

    // ------------------------------------------------------- per merchant

    private static bool TrySwitch(string value, bool current, out bool result)
    {
        result = value == "toggle" ? !current : value is "on" or "true" or "1";
        return value is "on" or "off" or "toggle" or "true" or "false" or "1" or "0";
    }

    private static string? SelectArt(MerchantKind kind, string current, string value) => value switch
    {
        "toggle" => SkeletonSets.Next(current),
        "own" => SkeletonSets.Own,
        "other" or "cross" => SkeletonSets.Other,
        "real" => kind == MerchantKind.Real ? SkeletonSets.Own : SkeletonSets.Other,
        "fake" => kind == MerchantKind.Fake ? SkeletonSets.Own : SkeletonSets.Other,
        _ => null,
    };

    private static CmdResult ProcessMerchant(MerchantKind kind, string[] args)
    {
        string field = args.Length > 1 ? args[1].ToLowerInvariant() : "status";
        MerchantSkinSettings skin = SettingsHost.Current.For(kind);
        string label = kind == MerchantKind.Real ? "real" : "fake";

        if (args.Length > 3) return Usage();
        switch (field)
        {
            case "status":
                return new CmdResult(true,
                    $"{label}: body={skin.BodySet}, handSet={skin.HandSet}, hand={skin.HandVariant}, anklet={(skin.ShowAnklet ? "on" : "off")}, leg={(skin.ShowInventoryLeg ? "on" : "off")}");

            case "hand":
            {
                string value = args.Length > 2 ? args[2].ToLowerInvariant() : "toggle";
                string next = value == "toggle" ? HandVariants.NextFor(kind, skin.HandSet, skin.HandVariant) : value;
                if (!HandVariants.IsAllowed(kind, skin.HandSet, next))
                {
                    string allowed = string.Join("|", HandVariants.Allowed(kind, skin.HandSet));
                    return new CmdResult(false,
                        $"Usage: merchant {label} hand {allowed}|toggle  (allowed set depends on hand-set={skin.HandSet})");
                }

                skin.HandVariant = HandVariants.NormalizeFor(kind, skin.HandSet, next);
                return Commit($"{label} hand -> {skin.HandVariant}");
            }

            case "body":
            case "set":
            {
                // set 是旧语义（以前只有一个套），现在等同 body
                if (kind == MerchantKind.Fake)
                {
                    return new CmdResult(false, "假商人的身体美术固定为本套，不能借用商店商人的身体");
                }

                string value = args.Length > 2 ? args[2].ToLowerInvariant() : "toggle";
                string? next = SelectArt(kind, skin.BodySet, value);
                if (next == null) return Usage();
                skin.BodySet = next;
                return Commit($"{label} body art -> {skin.BodySet} ({SkeletonSetAssets.DescribePart(kind, "body", skin.BodySet)})");
            }

            case "hand-set":
            case "handset":
            {
                string value = args.Length > 2 ? args[2].ToLowerInvariant() : "toggle";
                string? next = SelectArt(kind, skin.HandSet, value);
                if (next == null) return Usage();
                skin.SwitchHandSet(kind, next);
                return Commit($"{label} hand art -> {skin.HandSet} ({SkeletonSetAssets.DescribePart(kind, "hand", skin.HandSet)}), hand={skin.HandVariant}");
            }

            case "anklet":
            {
                if (!skin.CanToggleAnklet(kind))
                    return new CmdResult(false, "请先选择商店商人手部美术和任一脚部变体。");
                string value = args.Length > 2 ? args[2].ToLowerInvariant() : "toggle";
                if (!TrySwitch(value, skin.ShowAnklet, out bool enabled))
                    return new CmdResult(false, $"Usage: merchant {label} anklet on|off|toggle");
                skin.ShowAnklet = enabled;
                return Commit($"{label} anklet -> {(skin.ShowAnklet ? "on" : "off")}");
            }

            case "leg":
            {
                if (kind != MerchantKind.Real)
                    return new CmdResult(false, "只有普通商店支持额外腿部贴图。");
                if (!SettingsJson.CanToggleInventoryLeg(skin, kind))
                {
                    return new CmdResult(false,
                        "腿部贴图只能在「本套美术 + 手部变体=手」时开关（当前：body=" + skin.BodySet
                        + ", handSet=" + skin.HandSet + ", hand=" + skin.HandVariant + "）");
                }

                string value = args.Length > 2 ? args[2].ToLowerInvariant() : "toggle";
                if (!TrySwitch(value, skin.ShowInventoryLeg, out bool enabled))
                    return new CmdResult(false, "Usage: merchant real leg on|off|toggle");
                skin.ShowInventoryLeg = enabled;
                return Commit($"{label} inventory leg -> {(skin.ShowInventoryLeg ? "on" : "off")}");
            }

            default:
                return Usage();
        }
    }

    // -------------------------------------------------------------- legacy

    /// <summary>旧命令：同时改两个商人（旧版只有一个全局 HandVariant）。</summary>
    private static CmdResult ProcessPointCommand(string[] args)
    {
        if (args.Length > 2) return Usage();
        string Summary() => $"point: real={SettingsHost.Current.RealMerchant.HandVariant}, fake={SettingsHost.Current.FakeMerchant.HandVariant}";
        string verb = args.Length > 1 ? args[1].ToLowerInvariant() : "status";

        if (verb == "status")
        {
            return new CmdResult(true, Summary());
        }

        string current = SettingsHost.Current.RealMerchant.HandVariant;
        // 旧版 toggle 只有 hand/foot 两态，这里保持原语义（多款轮换是给新语法用的）
        string next = verb == "toggle"
            ? (current == HandVariants.Hand ? HandVariants.Foot : HandVariants.Hand)
            : verb;
        if (!HandVariants.IsKnown(next))
        {
            return new CmdResult(false, "Usage: merchant point hand|foot|white|black|foot_new|white_new|black_new|white_stirrup|black_stirrup|toggle|status");
        }

        ModSettings settings = SettingsHost.Current;
        settings.RealMerchant.HandVariant =
            HandVariants.NormalizeFor(MerchantKind.Real, settings.RealMerchant.HandSet, next);
        settings.FakeMerchant.HandVariant =
            HandVariants.NormalizeFor(MerchantKind.Fake, settings.FakeMerchant.HandSet, next);


        // 此直接调用也是 Skin Changer 审核旧接口时查找的原配置保存入口。
        ConfigStore.Save();
        TaskHelper.RunSafely(MerchantRuntime.RefreshAllNextFrame());
        string message = Summary();
        return new CmdResult(SettingsStore.LastSaveSucceeded == true,
            SettingsStore.LastSaveSucceeded == true ? message : message + " (save failed: " + SettingsStore.LastError + ")");
    }

    private static CmdResult ProcessVoiceCommand(string[] args)
    {
        string verb = args.Length > 1 ? args[1].ToLowerInvariant() : "status";

        VoiceSettings voice = SettingsHost.Current.Voice;
        bool expanded = SettingsText.ContextualVoice;
        if (verb == "status")
        {
            return new CmdResult(true,
                $"voice: {voice.Language}, tone: {(expanded ? voice.Tone : "legacy")}, db: {voice.VolumeDb:+0.##;-0.##;0}");
        }

        if (verb == "db")
        {
            if (args.Length != 3)
            {
                return new CmdResult(false, "Usage: merchant voice db <value>");
            }

            if (!float.TryParse(args[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float parsed) || !float.IsFinite(parsed))
            {
                return new CmdResult(false, "Invalid db value");
            }

            SettingsHost.Current.Voice.VolumeDb = Mathf.Clamp(parsed, -12f, 12f);
            return CommitSettings($"voice volume -> {SettingsHost.Current.Voice.VolumeDb} dB");
        }

        string[] languages = SettingsText.VoiceLanguageOptions;
        string language = VoiceLanguages.Normalize(verb);
        bool changeToneOnly = verb == "tone";
        bool changeBoth = !changeToneOnly && args.Length == 3;
        if (verb == "toggle" && args.Length == 2)
        {
            int index = Array.IndexOf(languages, voice.Language);
            voice.Language = languages[(index + 1) % languages.Length];
            return CommitSettings($"voice language -> {voice.Language}");
        }
        if (args.Length > 3 || (!changeToneOnly &&
            ((language == VoiceLanguages.Default && verb != VoiceLanguages.Default)
             || !Array.Exists(languages, option => option == language))))
        {
            return new CmdResult(false, expanded
                ? "Usage: merchant voice default|jp|zh|en [high|girl] | zh|jp classic | tone high|girl|classic | toggle | status | db <value>"
                : "Usage: merchant voice default|jp|zh|toggle|status|db <value>");
        }

        string targetLanguage = changeToneOnly ? voice.Language : language;
        string? tone = args.Length == 3 ? args[2].ToLowerInvariant() : null;
        if (changeToneOnly || changeBoth)
        {
            if (!expanded || tone == null || !Array.Exists(VoiceTones.ForLanguage(targetLanguage), t => t == tone))
                return new CmdResult(false, expanded ? "Usage: merchant voice tone high|girl | merchant voice zh|jp classic" : "Voice styles require game v0.115.0+");
        }
        voice.Language = targetLanguage;
        if (tone != null) voice.Tone = tone;
        return CommitSettings(expanded ? $"voice -> {voice.Language} / {voice.Tone}" : $"voice language -> {voice.Language}");
    }

    // -------------------------------------------------------------- shared

    // -------------------------------------------------------------- tuning

    /// <summary>
    /// 视觉微调（会话内生效，调好后请把数值反馈给作者固化进常量）：
    /// <code>
    /// merchant tune                                  列出四种组合当前数值
    /// merchant tune offset real|fake own|other dx dy 在当前位置上叠加偏移
    /// merchant tune set    real|fake own|other x y   直接设定偏移
    /// merchant tune scale  real|fake own|other value 设定缩放
    /// merchant tune reset [real|fake own|other]      恢复默认
    /// </code>
    /// </summary>
    private static CmdResult ProcessTuneCommand(string[] args)
    {
        if (args.Length <= 1)
        {
            return new CmdResult(true, MerchantVisualMotion.Describe());
        }

        if (string.Equals(args[1], "probe", StringComparison.OrdinalIgnoreCase))
        {
            return new CmdResult(true, MerchantVisualMotion.ProbeScene());
        }

        string action = args[1].ToLowerInvariant();

        if (action == "reset")
        {
            string? target = args.Length == 4 ? ParseKey(args[2], args[3]) : null;
            if (args.Length != 2 && string.IsNullOrEmpty(target))
                return new CmdResult(false, "Usage: merchant tune reset [real|fake own|other]");
            MerchantVisualMotion.Reset(target);

            return CommitTuning("reset -> " + MerchantVisualMotion.Describe());
        }

        if (args.Length < 4)
        {
            return new CmdResult(false, "Usage: merchant tune offset|set|scale real|fake own|other <values>");
        }

        string key = ParseKey(args[2], args[3]);
        if (key.Length == 0)
        {
            return new CmdResult(false, "Usage: merchant tune <offset|set|scale> real|fake own|other ...");
        }

        if (action is "offset" or "set")
        {
            if (args.Length != 6
                || !float.TryParse(args[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dx)
                || !float.TryParse(args[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dy)
                || !float.IsFinite(dx) || !float.IsFinite(dy))
            {
                return new CmdResult(false, "Usage: merchant tune " + action + " " + key + " <dx> <dy>");
            }

            if (action == "offset")
            {
                Vector2 next = MerchantVisualMotion.GetOffset(key) + new Vector2(dx, dy);
                if (!next.IsFinite()) return new CmdResult(false, "Offset must be finite");
                MerchantVisualMotion.SetOffset(key, next);
            }
            else
            {
                MerchantVisualMotion.SetOffset(key, new Vector2(dx, dy));
            }

            return CommitTuning(key + " -> " + MerchantVisualMotion.Describe());
        }

        if (action == "scale")
        {
            if (args.Length != 5
                || !float.TryParse(args[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float scale)
                || !float.IsFinite(scale) || scale <= 0)
            {
                return new CmdResult(false, "Usage: merchant tune scale " + key + " <value>");
            }

            MerchantVisualMotion.SetScale(key, scale);
            return CommitTuning(key + " -> " + MerchantVisualMotion.Describe());
        }

        return new CmdResult(false, "Usage: merchant tune [offset|set|scale|reset] ...");
    }

    private static CmdResult CommitTuning(string message)
    {
        bool saved = MerchantVisualMotion.TrySave();
        MerchantVisualMotion.ReapplyAll();
        return new CmdResult(saved, saved ? message : "Applied for this session only. Failed to save visual tuning.");
    }

    private static string ParseKey(string merchant, string art)
    {
        string m = merchant.ToLowerInvariant();
        string a = art.ToLowerInvariant();
        if (m != "real" && m != "fake")
        {
            return string.Empty;
        }

        if (a != "own" && a != "other")
        {
            return string.Empty;
        }

        return m + "/" + a;
    }

    private static CmdResult Commit(string message)
    {
        var result = CommitSettings(message);
        TaskHelper.RunSafely(MerchantRuntime.RefreshAllNextFrame());
        return result;
    }

    private static CmdResult CommitSettings(string message)
    {
        SettingsHost.SaveAndNotify();
        return new CmdResult(SettingsStore.LastSaveSucceeded == true,
            msg: SettingsStore.LastSaveSucceeded == true ? message : message + " (save failed: " + SettingsStore.LastError + ")");
    }

    /// <summary>设置界面按钮用：改完立刻刷新场景里的商人。</summary>
    public static int ApplyNow()
    {
        SettingsHost.SaveAndNotify();
        TaskHelper.RunSafely(MerchantRuntime.RefreshAllNextFrame());
        return 0; // 具体更新数量由 RefreshAll 的日志给出
    }

    /// <summary>旧 UI 补丁仍在用的兼容入口。</summary>
    internal static int ApplyPointVariantNow()
    {
        return ApplyNow();
    }
}
