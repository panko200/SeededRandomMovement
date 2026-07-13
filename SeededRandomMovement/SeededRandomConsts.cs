using System;
using MathNet.Numerics.Random;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

/// <summary>
/// シード付きランダム移動の ID エンコードと計算ロジック。
///
/// ID エンコード: BaseId + SeedValue  (SeedValue: 1～1000)
/// → ID 範囲: BaseId+1 ～ BaseId+1000
/// </summary>
internal static class SeededRandomConsts
{
    public static int BaseId    => SeededRandomConfig.BaseId;
    public static int MinSeed   => 1;
    public static int MaxSeed   => 1000;

    public static int MinId => BaseId + MinSeed;
    public static int MaxId => BaseId + MaxSeed;

    // ─── 判定 ────────────────────────────────────────────
    public static bool IsSeededRandom(int typeId)
        => typeId >= MinId && typeId <= MaxId;

    // ─── エンコード / デコード ────────────────────────────
    public static int EncodeSeedId(int seed)
        => BaseId + Math.Clamp(seed, MinSeed, MaxSeed);

    public static int DecodeSeed(int typeId)
        => typeId - BaseId;

    // ─── シード付きランダム計算 (Cubic 補間) ──────────────
    /// <summary>
    /// 既存の Animation.GetRandomMoveRate と同じ Cubic 補間ロジック。
    /// MersenneTwister のシードにユーザー指定 seed * 7919 を加算して
    /// 異なるランダムパターンを生成する。
    ///
    /// YMM4 の Cubic クラス (A=-0.5, Taps=2) と
    /// Interpolation.GetWeightedValue を直接使用。
    /// </summary>
    public static int GetStableHashCode(string? str)
    {
        if (string.IsNullOrEmpty(str)) return 0;
        unchecked
        {
            int hash = 23;
            foreach (char c in str)
            {
                hash = hash * 31 + c;
            }
            return hash;
        }
    }

    public static double CalculateSeededRandomRate(
        object key, int id, int frame, int fps, double span, int seed)
    {
        Cubic algorithm = new Cubic();
        double valuePosition = fps == 0 || span == 0.0
            ? 0.0
            : (double)frame / (double)fps / span;
        int num = (int)valuePosition;

        // シードオフセット: seed * 素数でパターンを十分に散らす
        int seedOffset = seed * 7919;

        double result = 0.0;
        for (int index = -algorithm.Taps; index <= algorithm.Taps; ++index)
        {
            int propHash = 0;
            if (key is Animation anim && AnimationPropertyTracker.GetPropertyName(anim) is string name)
            {
                propHash = GetStableHashCode(name);
            }
            else
            {
                propHash = key.GetHashCode() / (id + 1);
            }

            int mtSeed = propHash + num + index + seedOffset;
            double buffer = new MersenneTwister(mtSeed).NextDouble();
            result += Interpolation.GetWeightedValue(
                (IInterpolationAlgorithm)algorithm, valuePosition, buffer, (double)(num + index));
        }
        return result;
    }

    /// <summary>
    /// span == 0 の場合: 毎フレーム完全ランダム (シード付き)
    /// </summary>
    public static double CalculateSeededRandomNoSpan(double rate, object key, int seed)
    {
        int propHash = 0;
        if (key is Animation anim && AnimationPropertyTracker.GetPropertyName(anim) is string name)
        {
            propHash = GetStableHashCode(name);
        }
        else
        {
            propHash = key.GetHashCode();
        }

        long combined = (long)(rate * 10000000) + propHash + (long)seed * 7919;
        int mtSeed = (int)(combined & 0x7FFFFFFF);
        return new MersenneTwister(mtSeed).NextDouble();
    }

    // ─── UI 表示 ──────────────────────────────────────────
    public static string GetShortLabel() => "種";

    public static string GetTooltip(int typeId)
    {
        int seed = DecodeSeed(typeId);
        return $"シード付きランダム移動\nシード値: {seed}";
    }
}
