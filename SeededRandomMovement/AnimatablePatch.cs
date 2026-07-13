using HarmonyLib;
using System;
using System.Reflection;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

[HarmonyPatch(typeof(Animatable), nameof(Animatable.SetKeyFrames))]
internal class SetKeyFramesPatch
{
    private static void Postfix(Animatable __instance)
    {
        AnimatablePatchHelper.RegisterAnimatables(__instance);
    }
}

[HarmonyPatch(typeof(Animatable), nameof(Animatable.SetAnimationParameters))]
internal class SetAnimationParametersPatch
{
    private static void Postfix(Animatable __instance)
    {
        AnimatablePatchHelper.RegisterAnimatables(__instance);
    }
}

internal static class AnimatablePatchHelper
{
    public static void RegisterAnimatables(Animatable __instance)
    {
        try
        {
            var type = __instance.GetType();
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                try
                {
                    if (prop.CanRead && prop.GetIndexParameters().Length == 0 && typeof(Animation).IsAssignableFrom(prop.PropertyType))
                    {
                        var anim = prop.GetValue(__instance) as Animation;
                        if (anim != null)
                        {
                            AnimationPropertyTracker.Register(anim, prop.Name);
                        }
                    }
                }
                catch { }
            }
        }
        catch { }
    }
}
