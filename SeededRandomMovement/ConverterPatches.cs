using HarmonyLib;
using System;
using System.Globalization;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;

#nullable enable
namespace SeededRandomMovement;

[HarmonyPatch(typeof(AnimationTypeToCharConverter), "Convert",
    new Type[] { typeof(object), typeof(Type), typeof(object), typeof(CultureInfo) })]
internal class AnimationTypeToCharConverterPatch
{
    private static bool Prefix(object value, ref object __result)
    {
        try
        {
            if (value is AnimationType typeId &&
                SeededRandomConsts.IsSeededRandom((int)typeId))
            {
                __result = SeededRandomConsts.GetShortLabel();
                return false;
            }
        }
        catch { }
        return true;
    }
}

[HarmonyPatch(typeof(AnimationTypeToToolTipConverter), "ConvertText",
    new Type[] { typeof(AnimationType), typeof(bool) })]
internal class ConvertTextPatch
{
    private static bool Prefix(AnimationType type, bool ignoreModes, ref string __result)
    {
        try
        {
            int typeId = (int)type;
            if (SeededRandomConsts.IsSeededRandom(typeId))
            {
                __result = SeededRandomConsts.GetTooltip(typeId);
                return false;
            }
        }
        catch { }
        return true;
    }
}
