using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using Merchant2CuteII.script.Compat;

namespace Merchant2CuteII.script.Patches;

/// <summary>热切换从离树的临时场景取出部件时，只解除部件根节点对旧场景的归属。</summary>
[HarmonyPatch]
internal static class ManagedMerchantOwnerPatch
{
    static bool Prepare() => SkinChangerCompatibility.MerchantOwnerTransfer()?.ReturnType == typeof(void);
    static MethodBase TargetMethod() => SkinChangerCompatibility.MerchantOwnerTransfer()!;

    [HarmonyPrefix]
    static void Prefix(Node __0, Node __1)
    {
        // 管理器递归设置后代 Owner，根本身仍可能指向即将释放的场景。
        if (!ReferenceEquals(__0, __1) || __0.IsInsideTree() || __0.GetParent() != null || __0.Owner == null)
            return;
        if (__0 is NMerchantButton || (__0 is Node2D && __0.Name == "MerchantHandContainer"
            && __0.FindChild("MerchantHand", true, false) is NMerchantHand))
            __0.Owner = null;
    }
}
