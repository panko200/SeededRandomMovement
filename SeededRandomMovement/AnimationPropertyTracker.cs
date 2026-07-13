using System;
using System.Runtime.CompilerServices;
using YukkuriMovieMaker.Commons;

#nullable enable
namespace SeededRandomMovement;

internal static class AnimationPropertyTracker
{
    private static readonly ConditionalWeakTable<Animation, string> _propertyNames = new();

    public static void Register(Animation animation, string propertyName)
    {
        if (animation == null || propertyName == null) return;
        _propertyNames.AddOrUpdate(animation, propertyName);
    }

    public static string? GetPropertyName(Animation animation)
    {
        if (animation == null) return null;
        _propertyNames.TryGetValue(animation, out var name);
        return name;
    }
}
