using HarmonyLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;

#nullable enable
namespace SeededRandomMovement;

/// <summary>
/// AnimationSlider.OnApplyTemplate の Postfix で:
/// 1. シード値 TextBoxSlider (1～1000) を注入
/// 2. Span スライダーの Visibility を管理
///
/// 重要: Span スライダーの Visibility は XAML の Slider3Style 内の
/// DataTrigger (AnimationType==6 or 8) で制御されている。
/// カスタム ID はこの DataTrigger に含まれないため、
/// PropertyChanged でローカル値を直接セットして DataTrigger をオーバーライドする。
/// </summary>
[HarmonyPatch(typeof(AnimationSlider), "OnApplyTemplate")]
internal class SeedSliderPatch
{
    private static readonly FieldInfo? _spanSliderField =
        typeof(AnimationSlider).GetField("spanSlider",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly PropertyInfo? _animationProp =
        typeof(AnimationSlider).GetProperty("Animation",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private static readonly MethodInfo? _clickMethod =
        typeof(AnimationSlider).GetMethod("ContextMenuItem_Click",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private const string InjectedTag = "SeededRandomSeedSlider";
    private static readonly HashSet<TextBoxSlider> _syncing = new();

    private class SliderState
    {
        public Animation? PrevAnimation;
        public PropertyChangedEventHandler? PrevHandler;
    }
    private static readonly ConditionalWeakTable<AnimationSlider, SliderState> _states = new();

    private static void Postfix(AnimationSlider __instance)
    {
        try
        {
            var spanSlider = _spanSliderField?.GetValue(__instance) as FrameworkElement;
            if (spanSlider == null) return;

            var animation = _animationProp?.GetValue(__instance) as Animation;
            if (animation == null) return;

            var seedSlider = EnsureSeedSlider(__instance, spanSlider);

            // ── 初期状態を設定 ──
            int currentId = (int)animation.AnimationType;
            UpdateVisibility(spanSlider, seedSlider, currentId);
            SyncSliderValue(seedSlider, currentId);

            // ── PropertyChanged で Visibility とスライダー値を動的管理 ──
            var state = _states.GetOrCreateValue(__instance);
            if (state.PrevAnimation != null && state.PrevHandler != null)
                state.PrevAnimation.PropertyChanged -= state.PrevHandler;

            PropertyChangedEventHandler handler = (s, e) =>
            {
                if (e.PropertyName != nameof(Animation.AnimationType)) return;
                int typeId = (int)animation.AnimationType;
                UpdateVisibility(spanSlider, seedSlider, typeId);
                SyncSliderValue(seedSlider, typeId);
            };
            animation.PropertyChanged += handler;
            state.PrevAnimation = animation;
            state.PrevHandler = handler;
        }
        catch { }
    }

    // ─── Visibility 管理 ─────────────────────────────────
    private static void UpdateVisibility(
        FrameworkElement spanSlider, TextBoxSlider seedSlider, int typeId)
    {
        if (SeededRandomConsts.IsSeededRandom(typeId))
        {
            // カスタム ID → ローカル値で強制 Visible
            spanSlider.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
            seedSlider.Visibility = Visibility.Visible;
        }
        else
        {
            // 反復移動(拡張)の場合は、Spanスライダーを表示させる
            if (IsIterativeEasing(typeId))
            {
                spanSlider.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
            }
            else
            {
                // 通常 → ローカル値をクリアして DataTrigger に制御を戻す
                spanSlider.ClearValue(UIElement.VisibilityProperty);
            }
            seedSlider.Visibility = Visibility.Collapsed;
        }
    }

    private static bool IsIterativeEasing(int typeId)
    {
        try
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == "IterativeMovementExtension" || assembly.GetName().Name == "Test63")
                {
                    var type = assembly.GetType("IterativeMovementExtension.IterativeEasingConsts");
                    if (type != null)
                    {
                        var method = type.GetMethod("IsIterativeEasing", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        if (method != null)
                        {
                            return (bool)method.Invoke(null, new object[] { typeId })!;
                        }
                    }
                }
            }
        }
        catch { }
        return typeId >= 1_200_000 && typeId <= 1_200_623;
    }

    // ─── TextBoxSlider 注入 ────────────────────────────────
    private static TextBoxSlider EnsureSeedSlider(
        AnimationSlider sliderControl, FrameworkElement spanSlider)
    {
        var grid = VisualTreeHelper.GetParent(spanSlider) as Grid;
        if (grid == null) return new TextBoxSlider();

        // 既存のものを探す
        foreach (UIElement child in grid.Children)
            if (child is TextBoxSlider tbs && tbs.Tag is string t && t == InjectedTag)
                return tbs;

        // 新しい行を追加
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        int sliderRow = grid.RowDefinitions.Count - 1;

        // YMM4 ネイティブの TextBoxSlider を使用
        var seedSlider = new TextBoxSlider
        {
            Tag = InjectedTag,
            Height = 26,
            Visibility = Visibility.Collapsed,
            DefaultValue = 1,
            Value = 1,
            Min = SeededRandomConsts.MinSeed,
            Max = SeededRandomConsts.MaxSeed,
            DefaultMin = SeededRandomConsts.MinSeed,
            DefaultMax = SeededRandomConsts.MaxSeed,
            StringFormat = "F0",
            Delta = 1,
            Unit = "シード値",
        };

        // BeginEdit / EndEdit をスライダーコントロールに中継
        seedSlider.BeginEdit += (s, e) =>
        {
            // AnimationSlider の BeginEdit を発火
            var beginEditEvent = typeof(AnimationSlider).GetEvent("BeginEdit",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (beginEditEvent != null)
            {
                var field = typeof(AnimationSlider).GetField(
                    beginEditEvent.Name,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var handler = field?.GetValue(sliderControl) as EventHandler;
                handler?.Invoke(sliderControl, EventArgs.Empty);
            }
        };

        seedSlider.EndEdit += (s, e) =>
        {
            try
            {
                int newSeed = (int)Math.Round(seedSlider.Value);
                // 範囲クランプ
                newSeed = Math.Clamp(newSeed, SeededRandomConsts.MinSeed, SeededRandomConsts.MaxSeed);

                if (_syncing.Contains(seedSlider)) return;
                if (_clickMethod == null) return;

                var anim = _animationProp?.GetValue(sliderControl) as Animation;
                if (anim == null) return;

                int currentId = (int)anim.AnimationType;
                if (!SeededRandomConsts.IsSeededRandom(currentId)) return;

                int newId = SeededRandomConsts.EncodeSeedId(newSeed);
                if (newId == currentId) return;

                var fakeItem = new MenuItem { Tag = newId.ToString() };
                _clickMethod.Invoke(sliderControl, new object[] { fakeItem, new RoutedEventArgs() });
            }
            catch { }

            // AnimationSlider の EndEdit を発火
            var endEditEvent = typeof(AnimationSlider).GetEvent("EndEdit",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (endEditEvent != null)
            {
                var field = typeof(AnimationSlider).GetField(
                    endEditEvent.Name,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var handler = field?.GetValue(sliderControl) as EventHandler;
                handler?.Invoke(sliderControl, EventArgs.Empty);
            }
        };

        Grid.SetRow(seedSlider, sliderRow);
        Grid.SetColumnSpan(seedSlider, 2);
        grid.Children.Add(seedSlider);

        return seedSlider;
    }

    // ─── スライダー値同期 ──────────────────────────────────
    private static void SyncSliderValue(TextBoxSlider slider, int typeId)
    {
        if (!SeededRandomConsts.IsSeededRandom(typeId)) return;
        int seed = SeededRandomConsts.DecodeSeed(typeId);
        _syncing.Add(slider);
        try { slider.Value = seed; }
        finally { _syncing.Remove(slider); }
    }
}
