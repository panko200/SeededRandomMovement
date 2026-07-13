using HarmonyLib;
using System.Reflection;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

/// <summary>
/// AnimationTypeEx.ToExoString をパッチして
/// 我々のIDが AviUtl 側で壊れた文字列を出力するのを防ぐ。
///
/// 拡張メソッド（static）のため属性方式ではなく
/// SeededRandomMovement.Initialize() から手動で適用する。
/// </summary>
internal static class ToExoStringPatch
{
    internal static void Apply(Harmony harmony)
    {
        var original = AccessTools.Method(typeof(AnimationTypeEx), "ToExoString");
        var prefix   = new HarmonyMethod(
            typeof(ToExoStringPatch),
            nameof(Prefix));
        harmony.Patch(original, prefix: prefix);
    }

    private static bool Prefix(AnimationType animationType, ref string __result)
    {
        if (SeededRandomConsts.IsSeededRandom((int)animationType))
        {
            __result = "6"; // ランダム移動としてフォールバック
            return false;
        }
        return true;
    }
}
