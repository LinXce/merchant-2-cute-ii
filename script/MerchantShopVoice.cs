using System;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using Merchant2CuteII.script.Compat;
using Merchant2CuteII.script.Patches;
using Merchant2CuteII.script.Settings;

namespace Merchant2CuteII.script;

/// <summary>v0.115 商店语音。以实际触发音效的本地库存为准，不改交易、气泡、联机消息或战斗。</summary>
internal static class MerchantShopVoice
{
    private sealed class Visit
    {
        internal readonly MerchantVoicePlayer Player = new();
        internal bool Reopened;
        internal bool Responded;
        internal bool StartingFight;
        private bool _genericNext;
        private bool _classicZhNext = true;
        private bool _classicJpNext = true;

        internal ref bool GenericNext(VoiceSettings voice)
        {
            if (voice.Tone != VoiceTones.Classic) return ref _genericNext;
            if (voice.Language == VoiceLanguages.Japanese) return ref _classicJpNext;
            return ref _classicZhNext;
        }
    }

    private static readonly ConditionalWeakTable<NMerchantInventory, Visit> Visits = new();
    // 0.111.1 没有 MerchantEntry.Player，管理器会在执行语音分支前检查整个 DLL。
    // 仅在本地玩家归属明确时替换购买音效，接口缺失或商品未绑定时保留游戏原声。
    private static readonly System.Reflection.PropertyInfo? EntryPlayer = typeof(MerchantEntry).GetProperty("Player");
    private static bool IsLocalEntry(MerchantEntry? entry) =>
        entry != null && EntryPlayer?.GetValue(entry) is Player owner && LocalContext.IsMe(owner);

    private static bool _reported;

    internal static void Initialize()
    {
        SettingsHost.Changed += MerchantVoicePlayer.SyncActiveSettings;
        try { CombatManager.Instance.CombatSetUp += _ => MerchantVoicePlayer.StopActive(); }
        catch (Exception ex) { Report(ex.Message); }
    }

    internal static void Report(string message)
    {
        if (_reported) return;
        _reported = true;
        GD.PrintErr($"[Merchant2CuteII] Shop voice unavailable, leaving game audio intact. {message}");
    }

    internal static void Close(NMerchantInventory shop)
    {
        try
        {
            if (!Visits.TryGetValue(shop, out var visit)) return;
            visit.Reopened = true;
            visit.Responded = false;
            visit.Player.Stop();
        }
        catch (Exception ex) { Report(ex.Message); }
    }

    private static bool Live(Node? node) => node != null && GodotObject.IsInstanceValid(node)
        && node.IsInsideTree() && !node.IsQueuedForDeletion();

    private static NMerchantInventory? FindLocalShop(Node source, out MerchantKind kind)
    {
        kind = MerchantKind.Real;
        if (!Live(source) || SettingsHost.Current.Voice.Language == VoiceLanguages.Default
            || NonInteractiveMode.IsActive || CombatManager.Instance.IsStarting
            || CombatManager.Instance.IsInProgress || CombatManager.Instance.IsEnding) return null;

        Node? scene = MerchantContextResolver.TryGetMerchantSceneRoot(source);
        if (!Live(scene)) return null;
        var shop = scene switch
        {
            NFakeMerchant fake => fake.Inventory,
            NMerchantRoom real => real.Inventory,
            _ => null
        };
        if (!Live(shop) || !LocalContext.IsMe(shop!.Inventory?.Player)) return null;
        if (source is NMerchantInventory inventory && inventory != shop) return null;
        if (source is NMerchantSlot slot && (!shop.IsAncestorOf(slot) || !IsLocalEntry(slot.Entry))) return null;

        if (scene is NFakeMerchant) kind = MerchantKind.Fake;
        else if (shop is NFakeMerchantInventory) return null;
        return SkinChangerCompatibility.MayApply(shop, kind) ? shop : null;
    }

    internal static bool TryReplace(string sfx, float volume)
    {
        var scope = MerchantVoiceScope.Take(sfx);
        if (scope == null) return false;
        try
        {
            var shop = FindLocalShop(scope.Source, out var kind);
            if (shop == null) return false;
            var visit = Visits.GetOrCreateValue(shop);
            bool fake = kind == MerchantKind.Fake;
            bool Play(string group, int count = 1) => visit.Player.Play(shop, kind, group, count, volume);

            // 进事件与开货摊分别延时 0.75 秒。若已经点开货摊或进入转场，跳过迟到的叫卖。
            if (sfx == MerchantVoiceScope.Laugh)
                return fake && (shop.IsOpen || visit.Reopened || visit.StartingFight || Play("fake_welcome", 3));
            if (visit.StartingFight) return false;
            if (scope.Source is NMerchantRoom)
            {
                if (fake || !LocalContext.IsMine(scope.Potion)) return false;
                visit.Responded = shop.IsOpen;
                return Play("real_foul", 3);
            }

            if (!shop.IsOpen) return false;
            bool blitz = !fake && BlitzMerchantCompatibility.IsInBlitzShop(shop);
            if (sfx == MerchantVoiceScope.Welcome)
            {
                if (visit.Responded) return true;
                if (fake) return Play("fake_browse", 3);
                if (blitz) return Play(BlitzMerchantCompatibility.NoChoicesLeft(shop) ? "blitz_back" : "blitz_open", 2);
                return visit.Reopened ? Play("real_reopen", 2) : Play("real_open", 3);
            }
            if (sfx == MerchantVoiceScope.Failure)
            {
                visit.Responded = true;
                return scope.Status switch
                {
                    PurchaseStatus.FailureGold => fake ? Play("fake_gold", 2) : Play("real_gold", 3),
                    PurchaseStatus.FailureSpace when !fake => Play("real_space", 2),
                    PurchaseStatus.FailureForbidden when !fake => Play("real_blocked", 2),
                    _ => false
                };
            }

            if (scope.Status != PurchaseStatus.Success || !IsLocalEntry(scope.Entry)) return false;
            visit.Responded = true;
            if (fake) return Play("fake_buy", 3);
            // 库存先更新剩余次数，随后 UI 才发感谢音，额外次数也已计入。
            if (blitz) return BlitzMerchantCompatibility.NoChoicesLeft(shop) ? Play("blitz_end", 2) : Play("blitz_pick", 3);

            string? specific = scope.Entry switch
            {
                MerchantCardEntry => "real_card",
                MerchantRelicEntry => "real_relic",
                MerchantPotionEntry => "real_potion",
                MerchantCardRemovalEntry => "real_remove",
                _ => null
            };
            // 经典配音首次购买先播原有的感谢，再交替播放商品专属台词。
            ref bool genericNext = ref visit.GenericNext(SettingsHost.Current.Voice);
            bool useSpecific = specific != null && !genericNext;
            bool played = useSpecific ? Play(specific!) : Play("real_buy", 3);
            if (played) genericNext = useSpecific;
            return played;
        }
        catch (Exception ex)
        {
            Report(ex.Message);
            return false;
        }
    }

    internal static void OnDialogue(NMerchantButton button, LocString line)
    {
        try
        {
            bool dead = line.LocTable == "merchant_room" && line.LocEntryKey.StartsWith("MERCHANT.talk.playerDead.line", StringComparison.Ordinal);
            bool foul = line.LocTable == "events" && line.LocEntryKey.StartsWith("FAKE_MERCHANT.talk.foulPotion.line", StringComparison.Ordinal);
            if (!dead && !foul) return;
            var shop = FindLocalShop(button, out var kind);
            if (shop == null || foul != (kind == MerchantKind.Fake)) return;
            var visit = Visits.GetOrCreateValue(shop);
            if (visit.StartingFight) return;
            visit.StartingFight = foul;
            visit.Player.Play(shop, kind, foul ? "fake_foul" : "real_dead", foul ? 3 : 2, 1f);
        }
        catch (Exception ex) { Report(ex.Message); }
    }
}
