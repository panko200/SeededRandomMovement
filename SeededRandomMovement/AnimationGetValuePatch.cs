using HarmonyLib;
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

/// <summary>
/// Animation.GetValue をパッチして、シード付きランダム移動の計算を挿入する。
///
/// 既存の GetValue は animationType フィールドを直接参照した if-else チェーンで
/// ランダム移動 (AnimationType=6) を処理している。
/// 我々のカスタム ID はそのチェーンに引っかからないので、
/// Prefix でインターセプトして独自計算を行い、結果を返す。
/// </summary>
[HarmonyPatch]
internal class AnimationGetValuePatch
{
    // Animation の private フィールドにアクセス
    private static readonly FieldInfo? _animationTypeField =
        typeof(Animation).GetField("animationType", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _spanField =
        typeof(Animation).GetField("span", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _valuesField =
        typeof(Animation).GetField("values", BindingFlags.Instance | BindingFlags.NonPublic);

    private static MethodBase? TargetMethod()
        => typeof(Animation).GetMethod(
               "GetValue",
               BindingFlags.Instance | BindingFlags.Public,
               null,
               new Type[] { typeof(long), typeof(long), typeof(int) },
               null);

    private static bool Prefix(
        Animation __instance,
        long frame, long totalFrame, int fps,
        ref double __result)
    {
        try
        {
            int typeId = (int)__instance.AnimationType;
            if (!SeededRandomConsts.IsSeededRandom(typeId)) return true;

            int seed = SeededRandomConsts.DecodeSeed(typeId);

            double rate = (double)frame / (double)totalFrame;

            // values フィールドから値を取得
            var values = _valuesField?.GetValue(__instance) as ImmutableList<AnimationValue>;
            double defaultValue = __instance.DefaultValue;

            AnimationValue? first = values?.FirstOrDefault();
            double val1 = first != null ? first.Value : defaultValue;

            AnimationValue? second = values?.Skip(1).FirstOrDefault();
            double val2 = second != null ? second.Value : defaultValue;

            double span = __instance.Span;

            if (span == 0.0)
            {
                // span == 0: 毎フレーム完全ランダム (シード付き)
                double randomRate = SeededRandomConsts.CalculateSeededRandomNoSpan(
                    rate, __instance, seed);
                __result = val1 + (val2 - val1) * randomRate;
            }
            else
            {
                // span > 0: Cubic 補間ランダム (シード付き)
                int currentFrame = (int)Math.Round(
                    (double)totalFrame * rate, 0, MidpointRounding.AwayFromZero);
                double randomRate = SeededRandomConsts.CalculateSeededRandomRate(
                    (object)__instance, 0, currentFrame, fps, span, seed);
                __result = val1 + (val2 - val1) * randomRate;
            }

            // Loop 処理
            double loop = __instance.Loop;
            if (loop != 0.0)
                __result = __result % loop;

            return false; // 元のメソッドをスキップ
        }
        catch
        {
            return true; // エラー時は元のメソッドにフォールバック
        }
    }
}
