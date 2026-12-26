using System.Collections.Generic;

namespace Merchant2CuteII.script.Settings;

/// <summary>设置界面支持的语言。</summary>
public enum UiLanguage
{
    English = 0,
    SimplifiedChinese = 1,
    TraditionalChinese = 2,
}

/// <summary>
/// 设置界面的文案，**跟随游戏语言**（由 <see cref="SettingsLocale"/> 从
/// <c>LocManager.Instance.Language</c> 读出并写入 <see cref="Language"/>）。
///
/// 命名约定：不使用"本套/另一套/另一个"这种相对说法，一律用美术归属来称呼
/// （商店商人美术 / 假商人美术）。
///
/// 本文件**不依赖 Godot**，可被单测直接编译（语言通过 <see cref="Language"/> 注入）。
/// </summary>
public static class SettingsText
{
    /// <summary>当前界面语言。默认英文（游戏默认语言也是 eng）。</summary>
    public static UiLanguage Language { get; set; } = UiLanguage.English;

    private static bool IsChinese => Language != UiLanguage.English;

    internal static string T(string en, string zh)
    {
        return IsChinese ? zh : en;
    }

    public static string Title => T("Merchant Appearance", "商人外观设置");

    public static string Section(string key) => key switch
    {
        "real" => T("Shop merchant", "商店商人"),
        "fake" => T("Reverse merchant", "假商人"),
        "voice" => T("Merchant voice", "商人语音"),
        _ => key,
    };

    public static string Field(string key) => key switch
    {
        "bodySet" => T("Body art", "身体美术"),
        "handSet" => T("Hand art", "手脚美术"),
        "handVariant" => T("Hand variant", "手脚款式"),
        "showAnklet" => T("Show anklet", "显示脚链"),
        "showLeg" => T("Show legs in shop", "购买界面显示腿部"),
        "language" => T("Voice language", "语音语言"),
        "tone" => T("Voice style", "语音音色"),
        "volume" => T("Voice volume", "语音音量"),
        _ => key,
    };

    public static string Option(string key) => key switch
    {
        "hand" => T("Hand", "手"),
        "foot" => T("Barefoot", "裸足"),
        "white" => T("White stockings", "白丝"),
        "black" => T("Black stockings", "黑丝"),
        "foot_new" => T("Barefoot (New)", "裸足（新版）"),
        "white_new" => T("White stockings (New)", "白丝（新版）"),
        "black_new" => T("Black stockings (New)", "黑丝（新版）"),
        "white_stirrup" => T("White stirrups", "白丝（踩脚）"),
        "black_stirrup" => T("Black stirrups", "黑丝（踩脚）"),
        "default" => T("Vanilla", "原版"),
        "jp" => T("Japanese", "日语"),
        "zh" => T("Chinese", "中文"),
        "en" => T("English", "英语"),
        "high" => T("High", "高音（萝莉音）"),
        "girl" => T("Girl", "少女音"),
        "classic" => T("Classic (Chinese)", "经典（清冷）"),
        _ => key,
    };

    public static string ToneLabel(VoiceToneOption option) => option == VoiceToneOption.ClassicJapanese
        ? T("Classic (Japanese)", "经典（日语）") : Option(SettingsOptions.ToValue(option));

    /// <summary>美术来源显示名：直接说这套美术属于谁。</summary>
    public static string ArtOwner(bool fakeArt)
    {
        return fakeArt
            ? T("Reverse merchant art", "假商人美术")
            : T("Shop merchant art", "商店商人美术");
    }

    public static string Hint(string key) => key switch
    {
        "real" => T(
            "The merchant you meet in shops. Body art and hand art can be chosen independently.",
            "商店里出现的商人。身体与手部可以分别选择使用哪一套美术。"),
        "fake" => T(
            "The merchant from the reverse-merchant event. Only the hand art can be changed.",
            "事件里出现的商人。手部可以选择使用哪一套美术。"),
        "bodySet" => T(
            "Body art for regular shops. Blitz uses its own merchant art.",
            "仅影响普通商店。极速商人使用独立立绘。"),
        "handSet" => T(
            "Art used for the hands. White / black stockings are only available with the shop merchant's hand art.",
            "只有商店商人的手脚美术支持白丝和黑丝。"),
        "handVariant" => T(
            "Each hand art remembers its own choice. Switching back restores it.",
            "两套手脚美术分别记住上次选择的款式，切换回来时自动恢复。"),
        "anklet" => T(
            "Available with all eight foot styles from the shop merchant.",
            "商店商人的八款脚部变体均可搭配脚链，包括踩脚款。"),
        "ankletNeedsFoot" => T(
            "Select a foot style first.",
            "选择裸足或丝袜后可用"),
        "ankletUnavailable" => T(
            "Included in the reverse merchant art.",
            "假商人的脚链已包含在美术中"),
        "leg" => T(
            "Shows the leg overlay in regular shops when using Hand.",
            "仅在普通商店的购买界面显示，极速模式始终隐藏。"),
        "legNeedsHand" => T(
            "Select Hand to enable.",
            "选择「手」后可用"),
        "legUnavailable" => T(
            "Requires both shop art sets.",
            "身体和手脚需使用商店商人美术"),
        "bodyLocked" => T(
            "The reverse merchant's body always uses its own art.",
            "假商人的身体固定使用假商人美术。"),
        "voice" when ContextualVoice => T(
            "Both merchants share a voice. Chinese and Japanese each offer a classic voice. Combat sounds stay unchanged.",
            "两位商人共用音色。中文、日语均可选择经典配音，战斗保留原声。"),
        "voice" => T(
            "Replaces the merchant's voice lines.",
            "替换商人的语音。"),
        "whiteBlack" => T(
            "White and black stockings are only provided by the shop merchant's hand art.",
            "白丝、黑丝两种变体只有商店商人的手部美术提供。"),
        _ => string.Empty,
    };

    /// <summary>当前手部来源下真正可用的变体。</summary>
    public static string[] HandVariantOptions(MerchantKind kind, string handSet) => HandVariants.Allowed(kind, handSet);

    public static string[] BodySetOptions(MerchantKind kind) => SkeletonSets.AllowedBodySets(kind);

    public static string[] HandSetOptions(MerchantKind kind) => SkeletonSets.All;

    public static bool ContextualVoice { get; internal set; } = true;

    public static string[] VoiceLanguageOptions => ContextualVoice ? VoiceLanguages.All : VoiceLanguages.Legacy;

    public static IReadOnlyList<string> All => new[] { Title };
}
