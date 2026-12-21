using System;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Merchant2CuteII.script.Compat;

/// <summary>
/// v0.113.0 的极速商人使用独立的身体骨架，但仍继承普通商人节点类型。
/// 通过运行时类型名识别，避免在 v0.111.0 中硬引用不存在的 Blitz 类型。
/// </summary>
public static class BlitzMerchantCompatibility
{
    public const string NativeBodySkeletonPath =
        "res://animations/backgrounds/blitz_merchant_room/top/blitz_merchant_top_skel_data.tres";

    // 使用独立路径：未打包、损坏或契约不匹配时，仍可保留游戏原生资源。
    public const string CustomBodySkeletonPath =
        "res://animations/customs/merchant2cute_ii/blitz_merchant/top/blitz_merchant_top_skel_data.tres";

    private static Resource? _customBody;
    private static readonly PropertyInfo? IsBlitzShopProperty = typeof(MerchantInventory).GetProperty("IsBlitzShop");

    private static readonly PropertyInfo? ChoicesRemainingProperty = typeof(MerchantInventory).GetProperty("BlitzChoicesRemaining");

    internal static bool NoChoicesLeft(NMerchantInventory shop) =>
        shop.Inventory != null && ChoicesRemainingProperty?.GetValue(shop.Inventory) is int left && left <= 0;

    public static bool IsRoom(Node? node) => HasType(node, "NBlitzMerchantRoom");

    public static bool IsButton(Node? node) => HasType(node, "NBlitzMerchantButton");

    public static bool IsVfx(Node? node) => HasType(node, "NBlitzMerchantVfx");

    public static bool IsInBlitzShop(Node? node)
    {
        for (Node? current = node; current != null; current = current.GetParent())
        {
            if (IsRoom(current) || IsButton(current) || IsVfx(current)) return true;
            // 独立库存或预览可能尚未挂到房间；旧游戏没有该属性时保留原规则。
            if (current is NMerchantInventory { Inventory: { } inventory }
                && IsBlitzShopProperty?.GetValue(inventory) is true) return true;
        }
        return false;
    }

    private static bool HasType(Node? node, string name)
    {
        // 其它 mod 可能派生这些节点，仍然需要保留极速骨架契约。
        for (Type? type = node?.GetType(); type != null; type = type.BaseType)
            if (type.Name == name) return true;
        return false;
    }

    /// <summary>
    /// 在实例入树前检查专用骨架。绝不把普通商人的骨架作为极速模式回退。
    /// 仅在已识别的极速场景调用，因此 v0.111 不会加载新资源。
    /// </summary>
    // Skin Changer 1.0.36 用无参签名识别极速契约，不能仅用带可选参数的方法替代。
    public static Resource? LoadCustomBody() => LoadCustomBodyFor(null);

    public static Resource? LoadCustomBodyFor(Node? context)
    {
        bool managed = SkinChangerCompatibility.IsManaged;
        if (!managed && _customBody != null && GodotObject.IsInstanceValid(_customBody))
        {
            return _customBody;
        }

        if (!managed && !ResourceLoader.Exists(CustomBodySkeletonPath))
        {
            return null;
        }

        try
        {
            Resource? resource = SkinChangerCompatibility.LoadResource(CustomBodySkeletonPath, context, Settings.MerchantKind.Real);
            if (resource == null || !resource.HasMethod("is_skeleton_data_loaded")
                || !resource.Call("is_skeleton_data_loaded").AsBool())
            {
                GD.PrintErr("[Merchant2CuteII] blitz custom body could not be loaded; native body retained");
                return null;
            }

            foreach (string animation in new[] { "animation", "done", "done_loop" })
            {
                if (!HasEntry(resource, "find_animation", animation)) return null;
            }
            foreach (string skin in new[] { "default", "outline" })
            {
                if (!HasEntry(resource, "find_skin", skin)) return null;
            }
            for (int index = 1; index <= 6; index++)
            {
                if (!HasEntry(resource, "find_slot", $"TOKEN_{index}")) return null;
            }

            if (!managed) _customBody = resource;
            return resource;
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Merchant2CuteII] blitz custom body rejected; native body retained: {ex.Message}");
            return null;
        }
    }

    private static bool HasEntry(Resource resource, string method, string name)
    {
        if (resource.HasMethod(method))
        {
            // find_* 每次都会创建临时 Spine 对象。检查后立即在调用线程断开它的信号。
            using Variant result = resource.Call(method, name);
            using GodotObject? entry = result.AsGodotObject();
            if (entry != null) return true;
        }

        GD.PrintErr($"[Merchant2CuteII] blitz custom body missing {method}('{name}'); native body retained");
        return false;
    }
}
