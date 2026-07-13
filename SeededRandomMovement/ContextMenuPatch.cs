using HarmonyLib;
using System;
using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using YukkuriMovieMaker.Controls;

#nullable enable
namespace SeededRandomMovement;

/// <summary>
/// AnimationSlider の右クリックメニューに「シード付きランダム移動(_S)」を追加する。
/// </summary>
[HarmonyPatch]
internal class ContextMenuPatch
{
    private const string ParentMenuTag = "SeededRandomMovement_Parent";

    private static MethodBase? TargetMethod()
        => typeof(AnimationSlider).GetMethod(
               "ContextMenu_Opened",
               BindingFlags.Instance | BindingFlags.NonPublic);

    private static void Prefix(object __instance)
    {
        try
        {
            var cm = GetContextMenu(__instance);
            if (cm == null) return;
            MenuItem? found = null;
            foreach (object item in (IEnumerable)cm.Items)
                if (item is MenuItem mi && mi.Tag is string t && t == ParentMenuTag)
                { found = mi; break; }
            if (found != null) cm.Items.Remove(found);
        }
        catch { }
    }

    private static void Postfix(object __instance)
    {
        try
        {
            var cm = GetContextMenu(__instance);
            if (cm == null) return;

            var clickMethod = typeof(AnimationSlider).GetMethod(
                "ContextMenuItem_Click",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (clickMethod == null) return;

            int currentId = TryGetCurrentTypeId(__instance);
            int currentSeed = SeededRandomConsts.IsSeededRandom(currentId)
                ? SeededRandomConsts.DecodeSeed(currentId)
                : 1;

            // デフォルトシード値 (1) でメニュー項目を作成
            int defaultId = SeededRandomConsts.EncodeSeedId(currentSeed);

            var menuItem = new MenuItem
            {
                Header    = "シード付きランダム移動(_S)",
                Tag       = ParentMenuTag,
                IsCheckable = true,
                IsChecked = SeededRandomConsts.IsSeededRandom(currentId),
            };

            menuItem.Click += (sender, e) =>
            {
                try
                {
                    int latestId = TryGetCurrentTypeId(__instance);
                    int seed = SeededRandomConsts.IsSeededRandom(latestId)
                        ? SeededRandomConsts.DecodeSeed(latestId)
                        : 1;
                    int finalId = SeededRandomConsts.EncodeSeedId(seed);
                    var fakeItem = new MenuItem { Tag = finalId.ToString() };
                    clickMethod.Invoke(__instance, new object[] { fakeItem, e });
                }
                catch { }
            };

            cm.Items.Add(menuItem);
        }
        catch { }
    }

    private static ContextMenu? GetContextMenu(object instance)
        => typeof(AnimationSlider)
               .GetField("contextMenu", BindingFlags.Instance | BindingFlags.NonPublic)
               ?.GetValue(instance) as ContextMenu;

    internal static int TryGetCurrentTypeId(object instance)
    {
        try
        {
            var animProp = typeof(AnimationSlider).GetProperty(
                "Animation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var anim = animProp?.GetValue(instance);
            if (anim == null) return -1;
            var atProp = anim.GetType().GetProperty("AnimationType");
            return atProp != null ? (int)(atProp.GetValue(anim) ?? -1) : -1;
        }
        catch { }
        return -1;
    }
}
