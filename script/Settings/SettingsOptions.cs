using System;

namespace Merchant2CuteII.script.Settings;

/// <summary>
/// 设置界面用的枚举（BaseLib 的 SimpleModConfig 与 RitsuLib 的 AddEnumChoice 都靠 enum 生成下拉框）。
///
/// 说明：手部变体的**可用集合随「手部来源」变化**（真商人手部骨架有 white/black，
/// 假商人那副没有），而库的下拉框只能从一个固定的 enum 生成，所以这里统一列 9 项，
/// 由模型层的 <see cref="HandVariants.NormalizeFor"/> 按当前手部来源夹取（白/黑 → 脚）。
/// 我们自带的面板则会按当前手部来源动态只列出真正可用的项。
/// </summary>
public enum HandVariantOption
{
    Hand = 0,
    Foot = 1,
    White = 2,
    Black = 3,
    FootNew = 4,
    WhiteNew = 5,
    BlackNew = 6,
    WhiteStirrup = 7,
    BlackStirrup = 8,
}

public enum SkeletonSetOption
{
    /// <summary>商店商人那套美术。</summary>
    ShopArt = 0,

    /// <summary>假商人那套美术。</summary>
    EventArt = 1,
}

public enum VoiceLanguageOption
{
    Vanilla = 0,
    Japanese = 1,
    Chinese = 2,
    English = 3,
}

public enum VoiceToneOption
{
    High = 0,
    Girl = 1,
    ClassicChinese = 2,
    ClassicJapanese = 3,
}

public static class SettingsOptions
{
    public static string ToValue(HandVariantOption option) => option switch
    {
        HandVariantOption.Foot => HandVariants.Foot,
        HandVariantOption.White => HandVariants.White,
        HandVariantOption.Black => HandVariants.Black,
        HandVariantOption.FootNew => HandVariants.FootNew,
        HandVariantOption.WhiteNew => HandVariants.WhiteNew,
        HandVariantOption.BlackNew => HandVariants.BlackNew,
        HandVariantOption.WhiteStirrup => HandVariants.WhiteStirrup,
        HandVariantOption.BlackStirrup => HandVariants.BlackStirrup,
        _ => HandVariants.Hand,
    };

    public static HandVariantOption ToHandOption(string? value) => HandVariants.Normalize(value) switch
    {
        HandVariants.Foot => HandVariantOption.Foot,
        HandVariants.White => HandVariantOption.White,
        HandVariants.Black => HandVariantOption.Black,
        HandVariants.FootNew => HandVariantOption.FootNew,
        HandVariants.WhiteNew => HandVariantOption.WhiteNew,
        HandVariants.BlackNew => HandVariantOption.BlackNew,
        HandVariants.WhiteStirrup => HandVariantOption.WhiteStirrup,
        HandVariants.BlackStirrup => HandVariantOption.BlackStirrup,
        _ => HandVariantOption.Hand,
    };

    public static string ToValue(SkeletonSetOption option)
        => option == SkeletonSetOption.EventArt ? SkeletonSets.Other : SkeletonSets.Own;

    public static SkeletonSetOption ToSetOption(string? value)
        => SkeletonSets.Normalize(value) == SkeletonSets.Other ? SkeletonSetOption.EventArt : SkeletonSetOption.ShopArt;

    public static string ToValue(VoiceToneOption option) => option switch
    {
        VoiceToneOption.Girl => VoiceTones.Girl,
        VoiceToneOption.ClassicChinese or VoiceToneOption.ClassicJapanese => VoiceTones.Classic,
        _ => VoiceTones.High,
    };

    public static VoiceToneOption ToToneOption(string? value) => VoiceTones.Normalize(value) switch
    {
        VoiceTones.Girl => VoiceToneOption.Girl,
        VoiceTones.Classic => VoiceToneOption.ClassicChinese,
        _ => VoiceToneOption.High,
    };

    public static VoiceToneOption ToToneOption(string? value, string language)
    {
        var option = ToToneOption(value);
        return option == VoiceToneOption.ClassicChinese && language == VoiceLanguages.Japanese
            ? VoiceToneOption.ClassicJapanese : option;
    }

    // 第三方设置页使用固定枚举，选择经典音色时同时切换到对应语言。
    internal static void SelectTone(VoiceSettings voice, VoiceToneOption option)
    {
        if (!SettingsText.ContextualVoice) return;
        if (option == VoiceToneOption.ClassicChinese) voice.Language = VoiceLanguages.Chinese;
        if (option == VoiceToneOption.ClassicJapanese) voice.Language = VoiceLanguages.Japanese;
        voice.Tone = ToValue(option);
    }

    public static string ToValue(VoiceLanguageOption option) => option switch
    {
        VoiceLanguageOption.Japanese => VoiceLanguages.Japanese,
        VoiceLanguageOption.Chinese => VoiceLanguages.Chinese,
        VoiceLanguageOption.English => VoiceLanguages.English,
        _ => VoiceLanguages.Default,
    };

    public static VoiceLanguageOption ToLanguageOption(string? value) => VoiceLanguages.Normalize(value) switch
    {
        VoiceLanguages.Japanese => VoiceLanguageOption.Japanese,
        VoiceLanguages.Chinese => VoiceLanguageOption.Chinese,
        VoiceLanguages.English => VoiceLanguageOption.English,
        _ => VoiceLanguageOption.Vanilla,
    };
}

/// <summary>枚举 → 下拉框显示文字。</summary>
public static class SettingsOptionLabels
{
    public static string Hand(HandVariantOption option) => option switch
    {
        HandVariantOption.Foot => "Foot / 脚",
        HandVariantOption.White => "White / 白（需真商人手部美术）",
        HandVariantOption.Black => "Black / 黑（需真商人手部美术）",
        HandVariantOption.FootNew => "Barefoot (New) / 裸足（新版）",
        HandVariantOption.WhiteNew => "White (New) / 白丝（新版）",
        HandVariantOption.BlackNew => "Black (New) / 黑丝（新版）",
        HandVariantOption.WhiteStirrup => "White stirrups / 白丝（踩脚）",
        HandVariantOption.BlackStirrup => "Black stirrups / 黑丝（踩脚）",
        _ => "Hand / 手",
    };

    /// <summary>美术来源下拉项文字：直接写这套美术属于谁，避免"本套/另一套"这种相对说法。</summary>
    public static string Set(MerchantKind kind, string part, SkeletonSetOption option)
    {
        string set = SettingsOptions.ToValue(option);
        bool fakeArt = part == "body"
            ? SkeletonSetAssets.IsFakeBodyArt(kind, set)
            : SkeletonSetAssets.IsFakeHandArt(kind, set);
        return SettingsText.ArtOwner(fakeArt);
    }
}
