using System.Threading;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using Merchant2CuteII.script.Compat;

namespace Merchant2CuteII.script.Patches;

/// <summary>
/// 两次欢迎都有 await。只给发出音效的原方法及其异步延续携带上下文，
/// 返回 Task 时就恢复调用者的上下文。不能用一个全局的“当前商人”标记。
/// </summary>
internal sealed class MerchantVoiceScope
{
    internal const string Welcome = "event:/sfx/npcs/merchant/merchant_welcome";
    internal const string Thanks = "event:/sfx/npcs/merchant/merchant_thank_yous";
    internal const string Failure = "event:/sfx/npcs/merchant/merchant_dissapointment";
    internal const string Laugh = "event:/sfx/npcs/reverse_merchant/reverse_merchant_laugh";

    private static readonly AsyncLocal<MerchantVoiceScope?> Current = new();
    private readonly MerchantVoiceScope? _previous = Current.Value;
    private readonly string _expected;
    private bool _consumed;
    internal readonly Node Source;
    internal readonly PurchaseStatus Status;
    internal readonly MerchantEntry? Entry;
    internal readonly FoulPotion? Potion;

    // 外部枚举不能作为可选参数默认值。Skin Changer 在改写常量时会尝试额外解析游戏程序集。
    internal MerchantVoiceScope(Node source, string expected, PurchaseStatus status,
        MerchantEntry? entry = null, FoulPotion? potion = null)
    {
        Source = source;
        _expected = expected;
        Status = status;
        Entry = entry;
        Potion = potion;
        Current.Value = this;
    }

    internal static MerchantVoiceScope? Take(string sfx)
    {
        var scope = Current.Value;
        // SfxCmd 可能被内联，也可能继续调用 NAudioManager。只处理一个匹配事件一次。
        if (scope == null || scope._consumed || scope._expected != sfx) return null;
        scope._consumed = true;
        return scope;
    }

    internal void Restore() => Current.Value = _previous;
}

// 公开版 0.111.1 没有这个方法。只在新版语音分支启用时让 Harmony 按名称解析。
[HarmonyPatch(typeof(NMerchantInventory), "ShowOpenInventory", new System.Type[0])]
internal static class VoiceOpenPatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPrefix] static void Prefix(NMerchantInventory __instance, out MerchantVoiceScope __state)
        => __state = new(__instance, MerchantVoiceScope.Welcome, PurchaseStatus.Success);
    [HarmonyFinalizer] static void Finalizer(MerchantVoiceScope? __state) => __state?.Restore();
}

[HarmonyPatch(typeof(NFakeMerchant), "ShowWelcomeDialogue", new System.Type[0])]
internal static class VoiceFakeWelcomePatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPrefix] static void Prefix(NFakeMerchant __instance, out MerchantVoiceScope __state)
        => __state = new(__instance, MerchantVoiceScope.Laugh, PurchaseStatus.Success);
    [HarmonyFinalizer] static void Finalizer(MerchantVoiceScope? __state) => __state?.Restore();
}

[HarmonyPatch(typeof(NMerchantInventory), "OnPurchaseCompleted", new[] { typeof(PurchaseStatus), typeof(MerchantEntry) })]
internal static class VoicePurchasePatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPrefix] static void Prefix(NMerchantInventory __instance, PurchaseStatus __0, MerchantEntry __1,
        out MerchantVoiceScope __state) => __state = new(__instance, MerchantVoiceScope.Thanks, __0, __1);
    [HarmonyFinalizer] static void Finalizer(MerchantVoiceScope? __state) => __state?.Restore();
}

[HarmonyPatch(typeof(NMerchantSlot), "OnPurchaseFailed", new[] { typeof(PurchaseStatus) })]
internal static class VoiceFailurePatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPrefix] static void Prefix(NMerchantSlot __instance, PurchaseStatus __0, out MerchantVoiceScope __state)
        => __state = new(__instance, MerchantVoiceScope.Failure, __0);
    [HarmonyFinalizer] static void Finalizer(MerchantVoiceScope? __state) => __state?.Restore();
}

[HarmonyPatch(typeof(NMerchantRoom), "FoulPotionThrown", new[] { typeof(FoulPotion) })]
internal static class VoiceFoulPotionPatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPrefix] static void Prefix(NMerchantRoom __instance, FoulPotion __0, out MerchantVoiceScope __state)
        => __state = new(__instance, MerchantVoiceScope.Thanks, PurchaseStatus.Success, potion: __0);
    [HarmonyFinalizer] static void Finalizer(MerchantVoiceScope? __state) => __state?.Restore();
}

[HarmonyPatch(typeof(NMerchantButton), nameof(NMerchantButton.PlayDialogue), new[] { typeof(LocString), typeof(double) })]
internal static class VoiceDialoguePatch
{
    [HarmonyPrepare] static bool Prepare() => VersionProfile.ContextualMerchantVoice;
    [HarmonyPostfix] static void Postfix(NMerchantButton __instance, LocString? __0, NSpeechBubbleVfx? __result)
    {
        if (__0 != null && GodotObject.IsInstanceValid(__result))
            MerchantShopVoice.OnDialogue(__instance, __0);
    }
}
