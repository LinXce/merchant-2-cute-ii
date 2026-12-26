using System;
using System.Collections.Generic;

namespace Merchant2CuteII.script.Settings;

/// <summary>
/// 玩家可以在设置里挑选的「手部变体」。
/// 注意：这些值最终会映射成 Spine 动画名，而不是贴图路径 ——
/// 贴图是靠 PCK 同名路径覆盖的，变体之间共用同一张 atlas。
/// </summary>
public static class HandVariants
{
    /// <summary>跟随骨架默认（= Spine 动画 <c>default</c>）。</summary>
    public const string Hand = "hand";

    public const string Foot = "foot";

    /// <summary>只有 merchant_room 的手部骨架有。</summary>
    public const string White = "white";

    /// <summary>只有 merchant_room 的手部骨架有。</summary>
    public const string Black = "black";

    public const string FootNew = "foot_new";
    public const string WhiteNew = "white_new";
    public const string BlackNew = "black_new";
    public const string WhiteStirrup = "white_stirrup";
    public const string BlackStirrup = "black_stirrup";

    // 新版只追加在末尾，保留原有下拉框及第三方设置的序号。
    public static readonly string[] FullSet = { Hand, Foot, White, Black, FootNew, WhiteNew, BlackNew, WhiteStirrup, BlackStirrup };

    /// <summary>fake_merchant_room 手部骨架只有这两个。</summary>
    public static readonly string[] HandAndFoot = { Hand, Foot };

    public static string Normalize(string? value)
    {
        string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
        return Array.IndexOf(FullSet, normalized) >= 0 ? normalized : Hand;
    }

    public static bool IsKnown(string? value)
    {
        if (value == null)
        {
            return false;
        }

        string normalized = value.Trim().ToLowerInvariant();
        return Array.IndexOf(FullSet, normalized) >= 0;
    }

    /// <summary>变体 → Spine 动画名。历史原因 <c>hand</c> 实际对应动画 <c>default</c>。</summary>
    public static string ToAnimationName(string variant)
    {
        return variant == Hand ? "default" : variant;
    }

    /// <summary>旧资源和旧配置可用的同款。脚链是单独的 Spine 插槽，不写入变体名。</summary>
    public static string Classic(string variant) => variant switch
    {
        FootNew => Foot,
        WhiteNew or WhiteStirrup => White,
        BlackNew or BlackStirrup => Black,
        _ => variant,
    };

    public static string[] AnimationFallbackChain(string variant) => AnimationFallbackChain(variant, false);

    public static string[] AnimationFallbackChain(string variant, bool showAnklet)
    {
        string current = Normalize(variant);
        if (current == Hand) return new[] { "default" };

        // 旧 PCK 没有脚链或新版时先保留所选款式，再尝试裸足和手。
        string classic = Classic(current);
        var names = new List<string>(5);
        if (showAnklet) names.Add(current + "_anklet");
        names.Add(current);
        if (classic != current) names.Add(classic);
        if (classic != Foot) names.Add(Foot);
        names.Add("default");
        return names.ToArray();
    }

    public static string DisplayName(string variant)
    {
        return variant switch
        {
            Foot => "Foot",
            White => "White",
            Black => "Black",
            FootNew => "Barefoot (New)",
            WhiteNew => "White (New)",
            BlackNew => "Black (New)",
            WhiteStirrup => "White stirrups",
            BlackStirrup => "Black stirrups",
            _ => "Hand",
        };
    }

    // ----------------------------------------------------- 按实际骨架限制选项

    /// <summary>
    /// 某商人 + 某「手部来源」实际能用的变体。
    ///
    /// 这里按**真正加载的那副手部骨架**判定，而不是按商人身份：
    /// 真商人借了假商人的手（handSet=other）→ 只剩 hand/foot；
    /// 假商人借了真商人的手（handSet=other）→ 支持全部八款脚部变体和可选脚链。
    /// </summary>
    public static string[] Allowed(MerchantKind kind, string handSet)
    {
        return SkeletonSetAssets.IsFakeHandArt(kind, handSet) ? HandAndFoot : FullSet;
    }

    public static bool IsAllowed(MerchantKind kind, string handSet, string? value)
    {
        return IsKnown(value) && Array.IndexOf(Allowed(kind, handSet), Normalize(value)) >= 0;
    }

    /// <summary>把不适用于当前手部骨架的变体夹回 <c>foot</c>（旧版也是这个降级方向）。</summary>
    public static string NormalizeFor(MerchantKind kind, string handSet, string? value)
    {
        string normalized = Normalize(value);
        return Array.IndexOf(Allowed(kind, handSet), normalized) >= 0 ? normalized : Foot;
    }

    /// <summary>按当前手部美术的可选集合循环。</summary>
    public static string NextFor(MerchantKind kind, string handSet, string current)
    {
        string[] allowed = Allowed(kind, handSet);
        int index = Array.IndexOf(allowed, NormalizeFor(kind, handSet, current));
        return allowed[(index + 1 + allowed.Length) % allowed.Length];
    }
}

/// <summary>美术来源切换开关（身体、手部各自独立）。</summary>
public static class SkeletonSets
{
    /// <summary>用这个部位「本来」的那套美术（真商人 = merchant_room，假商人 = fake_merchant_room）。</summary>
    public const string Own = "own";

    /// <summary>借用另一套美术（真商人借假商人的，假商人借真商人的）。</summary>
    public const string Other = "other";

    public static readonly string[] All = { Own, Other };

    public static string Normalize(string? value)
    {
        string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
        return normalized is Other or "fake" or "real" or "cross" ? Other : Own;
    }

    public static string DisplayName(string set)
    {
        return Normalize(set) == Other ? "Other" : "Own";
    }

    public static string Next(string set)
    {
        return Normalize(set) == Other ? Own : Other;
    }

    /// <summary>
    /// 某个商人允许选择的**身体**来源。
    /// 假商人房间只允许本套身体：借用商店商人的身体会连带动画/骨骼/尺寸一起错位，
    /// 实测调不出可接受的效果，故直接禁用（手部仍允许借用）。
    /// </summary>
    public static string[] AllowedBodySets(MerchantKind kind)
    {
        return kind == MerchantKind.Fake ? new[] { Own } : new[] { Own, Other };
    }
}

public static class VoiceLanguages
{
    public const string Default = "default";
    public const string Japanese = "jp";
    public const string Chinese = "zh";
    public const string English = "en";

    public static readonly string[] Legacy = { Default, Japanese, Chinese };
    public static readonly string[] All = { Default, Japanese, Chinese, English };

    public static string Normalize(string? value)
    {
        string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
        return normalized switch
        {
            Japanese or "ja" => Japanese,
            Chinese or "cn" or "zho" => Chinese,
            English or "eng" => English,
            _ => Default,
        };
    }
}

public static class VoiceTones
{
    public const string High = "high";
    public const string Girl = "girl";
    public const string Classic = "classic";
    private static readonly string[] Shared = { High, Girl };
    public static readonly string[] All = { High, Girl, Classic };

    public static string[] ForLanguage(string language) =>
        language is VoiceLanguages.Chinese or VoiceLanguages.Japanese ? All : Shared;

    public static string Normalize(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        Girl => Girl,
        Classic => Classic,
        _ => High,
    };
}

public enum MerchantKind
{
    Real = 0,
    Fake = 1,
}

/// <summary>
/// 单个商人的外观设置。
///
/// **身体和手部是分开选的**：这样才支持"身体用本套、手用另一套"这种混搭，
/// 而两副骨架的可用动画不同（手：merchant_room 有 white/black，fake 没有；
/// 身体：merchant_room 有 poison/nsfw，fake 只有 idle），所以必须分部位记录来源。
/// </summary>
public sealed class MerchantSkinSettings
{
    /// <summary>身体 / 购物界面骨架的来源（<see cref="SkeletonSets"/>）。</summary>
    public string BodySet { get; set; } = SkeletonSets.Own;

    /// <summary>手部骨架的来源（<see cref="SkeletonSets"/>）。</summary>
    public string HandSet { get; set; } = SkeletonSets.Own;

    /// <summary><see cref="HandVariants"/> 之一；实际可用集合取决于 <see cref="HandSet"/>。</summary>
    public string HandVariant { get; set; } = HandVariants.Hand;

    /// <summary>购物界面那条腿的装饰是否显示（只对真商人有意义）。</summary>
    public bool ShowInventoryLeg { get; set; } = true;

    /// <summary>仅商店手部美术的八种脚型支持可拆卸脚链。切换美术时保留开关。</summary>
    public bool ShowAnklet { get; set; }

    // The selected variant remains compatible with the active skeleton. Keep the
    // other art's last selection separately, including while the game is closed.
    public string? InactiveHandVariant { get; set; }

    public void SwitchHandSet(MerchantKind kind, string value)
    {
        string next = SkeletonSets.Normalize(value);
        if (next == SkeletonSets.Normalize(HandSet)) return;
        string previous = HandVariants.NormalizeFor(kind, HandSet, HandVariant);
        HandVariant = HandVariants.IsAllowed(kind, next, InactiveHandVariant)
            ? HandVariants.Normalize(InactiveHandVariant)
            : HandVariants.NormalizeFor(kind, next, previous);
        InactiveHandVariant = previous;
        HandSet = next;
    }

    public bool CanToggleAnklet(MerchantKind kind) =>
        !SkeletonSetAssets.IsFakeHandArt(kind, HandSet) && SettingsJson.IsFootLike(HandVariant);

    public string[] HandAnimations(MerchantKind kind) =>
        HandVariants.AnimationFallbackChain(HandVariant, ShowAnklet && CanToggleAnklet(kind));

    public MerchantSkinSettings Clone()
    {
        return new MerchantSkinSettings
        {
            BodySet = BodySet,
            HandSet = HandSet,
            HandVariant = HandVariant,
            InactiveHandVariant = InactiveHandVariant,
            ShowInventoryLeg = ShowInventoryLeg,
            ShowAnklet = ShowAnklet,
        };
    }

    public void Normalize(MerchantKind kind)
    {
        BodySet = SkeletonSets.Normalize(BodySet);

        // 假商人的身体固定为本套（借用商店商人的身体会整体错位，已禁用）
        if (kind == MerchantKind.Fake)
        {
            BodySet = SkeletonSets.Own;
        }

        HandSet = SkeletonSets.Normalize(HandSet);
        HandVariant = HandVariants.NormalizeFor(kind, HandSet, HandVariant);
        InactiveHandVariant = HandVariants.IsAllowed(kind, SkeletonSets.Next(HandSet), InactiveHandVariant)
            ? HandVariants.Normalize(InactiveHandVariant) : null;
    }
}

public sealed class VoiceSettings
{
    /// <summary><see cref="VoiceLanguages"/> 之一。</summary>
    public string Language { get; set; } = VoiceLanguages.Default;

    // 沿用旧配置中的通用音色。中文、日语各自记忆是否选用经典，英语始终使用通用音色。
    internal string SharedTone { get; private set; } = VoiceTones.High;
    internal bool ClassicChinese { get; set; }
    internal bool ClassicJapanese { get; set; }
    public string Tone
    {
        get => Language switch
        {
            VoiceLanguages.Chinese when ClassicChinese => VoiceTones.Classic,
            VoiceLanguages.Japanese when ClassicJapanese => VoiceTones.Classic,
            _ => SharedTone,
        };
        set
        {
            string tone = VoiceTones.Normalize(value);
            bool classic = tone == VoiceTones.Classic;
            if (Language == VoiceLanguages.Chinese) ClassicChinese = classic;
            if (Language == VoiceLanguages.Japanese) ClassicJapanese = classic;
            if (!classic) SharedTone = tone;
        }
    }

    // 试听和店内播放共用映射。日语四个首句直接使用旧包的三个 MP3（含原始拼写）。
    internal string ShopClipPath(string group, int take)
    {
        if (Language == VoiceLanguages.Japanese && Tone == VoiceTones.Classic && take == 1)
        {
            switch (group)
            {
                case "real_open":
                case "fake_welcome": return "res://debug_audio/jp/welcome.mp3";
                case "real_buy": return "res://debug_audio/jp/thanks.mp3";
                case "real_gold": return "res://debug_audio/jp/disapointment.mp3";
            }
        }
        return $"res://debug_audio/merchant2cute_ii/{Language}/{Tone}/{group}_{take:00}.wav";
    }

    /// <summary>相对原版商人的音量增量（dB），-12 ~ +12。</summary>
    public float VolumeDb { get; set; }

    public void Normalize()
    {
        Language = VoiceLanguages.Normalize(Language);
        VolumeDb = float.IsFinite(VolumeDb) ? System.Math.Clamp(VolumeDb, -12f, 12f) : 0f;
    }

    public float LinearGain => (float)System.Math.Pow(10d, VolumeDb / 20d);

    public VoiceSettings Clone()
    {
        return new VoiceSettings
        {
            Language = Language, SharedTone = SharedTone, VolumeDb = VolumeDb,
            ClassicChinese = ClassicChinese, ClassicJapanese = ClassicJapanese,
        };
    }
}

/// <summary>配置文件根结构（schema 2）。</summary>
public sealed class ModSettings
{
    public const int CurrentSchema = 2;

    public int Schema { get; set; } = CurrentSchema;

    public MerchantSkinSettings RealMerchant { get; set; } = new();

    public MerchantSkinSettings FakeMerchant { get; set; } = new();

    public VoiceSettings Voice { get; set; } = new();

    public MerchantSkinSettings For(MerchantKind kind)
    {
        return kind == MerchantKind.Fake ? FakeMerchant : RealMerchant;
    }

    public ModSettings Clone()
    {
        return new ModSettings
        {
            Schema = Schema,
            RealMerchant = RealMerchant.Clone(),
            FakeMerchant = FakeMerchant.Clone(),
            Voice = Voice.Clone(),
        };
    }

    public void Normalize()
    {
        RealMerchant.Normalize(MerchantKind.Real);
        FakeMerchant.Normalize(MerchantKind.Fake);
        Voice.Normalize();
    }
}
