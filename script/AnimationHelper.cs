using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using Merchant2CuteII.script.Settings;

namespace Merchant2CuteII.script
{
    /// <summary>
    /// Spine 动画操作的小工具。变体选择与骨架切换已挪到 <see cref="SkinApplier"/>；
    /// 这里保留「按名字放一段动画」的通用能力，供投毒动画等场景使用。
    /// </summary>
    internal static class AnimationHelper
    {
        // 阈值 NewSpineReadyVersion = 0.108.0 已集中到 Compat/VersionProfile.cs

        /// <summary>对 <c>NMerchantHand</c> 套用「它所在那个商人」的变体设置。</summary>
        public static bool TryApplyVariantToHandNode(Node handNode)
        {
            return SkinApplier.ApplyToHand(handNode);
        }

        /// <summary>旧版 set_animation 签名判断，统一由 <see cref="Compat.VersionProfile"/> 提供。</summary>
        public static bool ShouldUseLegacyHandSwitching()
        {
            return Compat.VersionProfile.LegacyAnimationSignature;
        }

        /// <summary>在目标节点上播放指定动画；不存在则返回 false（不会乱塞不存在的动画名）。</summary>
        public static bool TrySetAnimationOnTarget(Node target, string animationName)
        {
            if (target == null || string.IsNullOrEmpty(animationName))
                return false;

            try
            {
                var ms = new MegaSprite(target);
                if (!HasAnimation(ms, animationName))
                {
                    return false;
                }

                MegaAnimationState state = ms.GetAnimationState();
                return Play(state, animationName);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[Merchant2CuteII] AnimationHelper.TrySetAnimationOnTarget failed: {ex.Message}");
            }

            return false;
        }

        // 让 Spine 自己按实际片长接回待机，避免计时器在离开房间后访问旧骨架。
        internal static bool TryPlayFoulReaction(Node target)
        {
            if (target is not Node2D visual || !visual.IsInsideTree() || visual.IsQueuedForDeletion())
                return false;

            var sprite = new MegaSprite(visual);
            var state = sprite.GetAnimationState();
            string? idle = AnimationLogic.BodyFallbackChain.FirstOrDefault(name => HasAnimation(sprite, name));
            string? reaction = AnimationLogic.FoulPotionCandidates().FirstOrDefault(name => HasAnimation(sprite, name));
            if (reaction == null || idle == null)
            {
                // 假商人只有静态待机。保留它的骨架、描边和点击区域，用短暂的后仰与变色反馈投药。
                if (idle != null) Play(state, idle, loop: true);
                PotionReaction.Play(visual);
                return true;
            }

            Play(state, reaction);
            using (ShouldUseLegacyHandSwitching()
                ? state.BoundObject.Call("add_animation", idle, 0f, true)
                : state.BoundObject.Call("add_animation", idle, 0f, true, 0)) { }
            GC.KeepAlive(state);
            return true;
        }

        public static bool HasAnimation(MegaSprite sprite, string animationName)
        {
            try
            {
                if (!Compat.VersionProfile.IsPublic1111)
                    return sprite.HasAnimation(animationName);

                // 0.111.1 的 HasAnimation 会把临时动画留给终结器线程。
                // 和新版游戏一样在查询线程释放 find_animation 返回的对象，保留共享骨架。
                using Variant data = sprite.BoundObject.Get("skeleton_data_res");
                if (data.AsGodotObject() is not Resource skeleton) return false;
                using Variant result = skeleton.Call("find_animation", animationName);
                using GodotObject? animation = result.AsGodotObject();
                GC.KeepAlive(skeleton);
                return animation != null;
            }
            catch
            {
                return false;
            }
        }

        internal static bool Play(MegaAnimationState state, string animationName, bool loop = false, int track = 0)
        {
            if (state == null)
            {
                return false;
            }

            // 与游戏的 MegaAnimationState.SetAnimation 一样，在调用线程释放返回的轨道对象。
            // 保留跨版本的动态调用，不释放 SpineSprite 持有的动画状态。
            using (ShouldUseLegacyHandSwitching()
                ? state.BoundObject.Call("set_animation", animationName, loop)
                : state.BoundObject.Call("set_animation", animationName, loop, track)) { }
            GC.KeepAlive(state);
            return true;
        }
    }
}
