using HarmonyLib;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

internal static class AnimationTypeExPatches
{
    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsBeizer))]
    internal class IsBeizerPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (SeededRandomConsts.IsSeededRandom((int)animationType))
            {
                __result = false; // ベジエ UI は非表示
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsKeyFrameSupported))]
    internal class IsKeyFrameSupportedPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (SeededRandomConsts.IsSeededRandom((int)animationType))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(AnimationTypeEx), nameof(AnimationTypeEx.IsInterpolationEasing))]
    internal class IsInterpolationEasingPatch
    {
        private static bool Prefix(AnimationType animationType, ref bool __result)
        {
            if (SeededRandomConsts.IsSeededRandom((int)animationType))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
