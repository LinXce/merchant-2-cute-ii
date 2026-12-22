using System;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using System.IO;
using Godot;
using Merchant2CuteII.script.Settings;

namespace Merchant2CuteII.script.Compat;

/// <summary>可选协作接口，无外部 DLL 引用；选项和资源归属仍由管理器决定。</summary>
public static class SkinChangerCompatibility
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static Type? _loader, _service, _appearance, _settingsApi, _settingsBridge;
    private static bool _reported;

    private static void Discover()
    {
        if (!VersionProfile.SkinChangerCooperation || _loader != null) return;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var loader = assembly.GetType("STS2SkinChanger.Core.ManagedSkinModLoader");
            if (loader == null) continue;
            _loader = loader;
            _service = assembly.GetType("STS2SkinChanger.Core.SkinService");
            _appearance = assembly.GetType("STS2SkinChanger.Ui.MerchantRuntimeAppearance");
            _settingsApi = assembly.GetType("STS2SkinChanger.ProviderSettingsApi");
            _settingsBridge = assembly.GetType("STS2SkinChanger.Core.ManagedMerchantSettingsBridge");
            break;
        }
    }

    // 无法查询归属时禁止全局替换。下一次查询仍会重试，以便管理器在重载后恢复。
    public static bool IsManaged => ManagedState() != false;

    private static bool? ManagedState()
    {
        if (!VersionProfile.SkinChangerCooperation) return false;
        try
        {
            Discover();
            if (_loader?.GetMethod("IsManagedProviderAssembly", Static, new[] { typeof(Assembly) }) is { } query)
                return query.Invoke(null, new object[] { typeof(SkinChangerCompatibility).Assembly }) is true;
            // 注册表保留已切走的提供者，避免延迟回调在停用后回退到全局刷新。
            return _loader?.GetField("ProviderIdsByAssembly", Static)?.GetValue(null) is IDictionary providers
                && providers.Contains(typeof(SkinChangerCompatibility).Assembly);
        }
        catch (Exception ex) { Report(ex); return null; }
    }

    private static string Group(Node? node, MerchantKind kind) =>
        (node == null ? null : _appearance?.GetMethod("ResolveMerchantGroupId", Static,
            new[] { typeof(Node) })?.Invoke(null, new object[] { node }) as string)
        ?? (kind == MerchantKind.Fake ? "fake_merchant_monster" : "merchant");

    public static bool MayApply(Node? node, MerchantKind kind)
    {
        bool? managed = ManagedState();
        if (managed != true) return managed == false;
        try
        {
            string group = Group(node, kind);
            string? selected = _service?.GetMethod("GetSelectedRuntimeProvider", Static,
                new[] { typeof(string) })?.Invoke(null, new object[] { group }) as string;
            selected ??= _service?.GetMethod("GetSelectedFullRuntimeProvider", Static,
                new[] { typeof(string) })?.Invoke(null, new object[] { group }) as string;
            return OwnsProvider(selected);
        }
        catch (Exception ex) { Report(ex); return false; }
    }

    private static bool OwnsProvider(string? selected)
    {
        if (selected != null && _loader?.GetMethod("ResolveBehaviorProviderId", Static,
                new[] { typeof(string) }) is { } alias)
            selected = alias.Invoke(null, new object[] { selected }) as string;
        return selected != null && _loader?.GetMethod("IsProviderAssemblyFor", Static,
            new[] { typeof(string), typeof(Assembly) })?.Invoke(null,
            new object[] { selected, typeof(SkinChangerCompatibility).Assembly }) is true;
    }

    // 仅在管理器初次挂载时补旧配置。管理器在 SanitizeSelections 里会先把缺项填成
    // __base__，所以还要用它自己的加载器核对写回前的选择。已有原版和其他皮肤都不覆盖。
    internal static void MigrateBlitzSelection()
    {
        const string standard = "merchant", blitz = "blitz_merchant";
        try
        {
            if (!VersionProfile.SkinChangerBlitz || !IsManaged || _service == null
                || _service.GetField("_initialized", Static)?.GetValue(null) is not false
                || _service.GetField("_configLoaded", Static)?.GetValue(null) is not true)
                return;

            object? catalog = _service.GetProperty("Catalog", Static)?.GetValue(null);
            object? config = _service.GetProperty("Config", Static)?.GetValue(null);
            var property = config?.GetType().GetProperty("Selections");
            if (property?.GetValue(config) is not IDictionary<string, string> choices
                || !choices.TryGetValue(standard, out string? selected) || !OwnsProvider(selected)
                || (choices.TryGetValue(blitz, out string? current) && current != "__base__")
                || catalog?.GetType().GetMethod("IsRuntimeProviderOption", new[] { typeof(string), typeof(string) })
                    ?.Invoke(catalog, new object[] { blitz, selected }) is not true)
                return;

            string? path = _service.GetProperty("ConfigPath", Static)?.GetValue(null) as string;
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                path = _service.GetProperty("LegacyConfigPath", Static)?.GetValue(null) as string;
            if (string.IsNullOrEmpty(path)) return;
            object? stored = config!.GetType().GetMethod("Load", Static, new[] { typeof(string) })
                ?.Invoke(null, new object[] { path });
            if (stored == null || property.GetValue(stored) is not IDictionary<string, string> previous
                || previous.ContainsKey(blitz) || !previous.TryGetValue(standard, out string? original)
                || !string.Equals(original, selected, StringComparison.OrdinalIgnoreCase))
                return;

            // 此时已因普通商人选中本提供者。沿用管理器紧接着的保存，避免递归触发 MountOverlay。
            choices[blitz] = selected;
            GD.Print("[Merchant2CuteII] Inherited the regular merchant skin for the new Blitz selection.");
        }
        catch (Exception ex) { Report(ex); }
    }

    // 管理器接管了 NMerchantHand._Ready，但在极速房间跳过回放和设置绑定。
    // 入树前登记弱引用，等原生 _Ready 写完 default 再按当前选肤应用一次。
    internal static void PrepareBlitzHand(Node hand)
    {
        const string marker = "_merchant2cute_blitz_ready";
        if (!IsManaged || hand.IsInsideTree() || hand.HasMeta(marker)) return;
        try
        {
            string group = Group(hand, MerchantKind.Real);
            string? provider = _service?.GetMethod("GetSelectedFullRuntimeProvider", Static,
                new[] { typeof(string) })?.Invoke(null, new object[] { group }) as string;
            if (provider != null && OwnsProvider(provider))
                _settingsBridge?.GetMethod("Bind", Static, new[] { typeof(Node), typeof(string), typeof(string) })
                    ?.Invoke(null, new object[] { hand, group, provider });
        }
        catch (Exception ex) { Report(ex); }

        var ready = Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(hand) && BlitzMerchantCompatibility.IsInBlitzShop(hand))
                SkinApplier.ApplyToHand(hand); // 再检查节点、分组和皮肤归属，允许期间切回原版。
        });
        if (hand.Connect(Node.SignalName.Ready, ready, (uint)GodotObject.ConnectFlags.OneShot) == Error.Ok)
            hand.SetMeta(marker, true);
    }

    internal static MethodInfo? MerchantOwnerTransfer() =>
        IsManaged ? _appearance?.GetMethod("SetOwnerRecursive", Static, new[] { typeof(Node), typeof(Node) }) : null;

    public static bool TryRefresh(out int count)
    {
        count = 0;
        bool? managed = ManagedState();
        if (managed != true) return managed == null;
        try
        {
            count = (int?)_settingsApi?.GetMethod("Refresh", Static, new[] { typeof(Type) })
                ?.Invoke(null, new object[] { typeof(SkinChangerCompatibility) }) ?? 0;
        }
        catch (Exception ex) { Report(ex); }
        return true; // 接管后接口缺失也不回退到全树刷新。
    }

    public static Resource? LoadResource(string path, Node? context, MerchantKind kind)
    {
        if (!IsManaged) return ResourceLoader.Load<Resource>(path);
        if (!MayApply(context, kind)) return null;
        try
        {
            return _service?.GetMethod("GetOrLoadRuntimeResource", Static,
                new[] { typeof(string), typeof(string), typeof(bool) })?.Invoke(null,
                new object[] { Group(context, kind), path, true }) as Resource;
        }
        catch (Exception ex) { Report(ex); return null; }
    }

    private static void Report(Exception ex)
    {
        if (_reported) return;
        _reported = true;
        GD.PrintErr("[Merchant2CuteII] Skin Changer bridge unavailable; selected skin retained: "
                    + ex.GetBaseException().Message);
    }
}
