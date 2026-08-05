using HarmonyLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Resources.Localization;

#nullable enable
namespace SeededRandomMovement;

[HarmonyPatch(typeof(AnimationSlider), "OnApplyTemplate")]
internal class SeedSliderPatch
{
    private static readonly FieldInfo? _spanSliderField =
        typeof(AnimationSlider).GetField("spanSlider",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _spanSliderHostField =
        typeof(AnimationSlider).GetField("spanSliderHost",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly FieldInfo? _ownsSpanSliderField =
        typeof(AnimationSlider).GetField("ownsSpanSlider",
            BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly PropertyInfo? _animationProp =
        typeof(AnimationSlider).GetProperty("Animation",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private static readonly PropertyInfo? _animationsProp =
        typeof(AnimationSlider).GetProperty("Animations",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private static readonly PropertyInfo? _viewModelProp =
        typeof(AnimationSlider).GetProperty("ViewModel",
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
    private static readonly ConditionalWeakTable<AnimationSlider, object> _hookedSliders = new();

    private static void Postfix(AnimationSlider __instance)
    {
        ProcessSeedSlider(__instance);
    }

    internal static void ProcessSeedSlider(AnimationSlider sliderControl)
    {
        try
        {
            var animation = GetAnimation(sliderControl);
            int typeId = animation != null ? (int)animation.AnimationType : -1;

            if (SeededRandomConsts.IsSeededRandom(typeId))
            {
                EnsureSpanSlider(sliderControl);
            }

            var spanSlider = _spanSliderField?.GetValue(sliderControl) as FrameworkElement;
            if (spanSlider == null) return;

            var seedSlider = EnsureSeedSlider(sliderControl, spanSlider);
            SetupVisibilityBindings(spanSlider, seedSlider);

            if (!_hookedSliders.TryGetValue(sliderControl, out _))
            {
                _hookedSliders.Add(sliderControl, new object());
                sliderControl.DataContextChanged += (s, e) =>
                {
                    UpdateSync(sliderControl, seedSlider);
                };
            }

            UpdateSync(sliderControl, seedSlider);
        }
        catch { }
    }

    private static TextBoxSlider? EnsureSpanSlider(AnimationSlider slider)
    {
        var spanSlider = _spanSliderField?.GetValue(slider) as TextBoxSlider;
        if (spanSlider != null) return spanSlider;

        var host = _spanSliderHostField?.GetValue(slider) as Grid;
        if (host == null) return null;

        var textBoxSlider = new TextBoxSlider
        {
            Name = "PART_Slider3",
            Height = 26.0,
            DefaultValue = 0.0,
            Unit = Texts.SecUnit,
            StringFormat = "F2",
            Delta = 0.01,
            Min = 0.0,
            Max = 1000.0,
            DefaultMin = 0.0,
            DefaultMax = 0.5
        };

        var style = (host.TryFindResource("Slider3Style") ?? slider.TryFindResource("Slider3Style")) as Style;
        if (style != null) textBoxSlider.Style = style;

        var beginHandler = Delegate.CreateDelegate(typeof(EventHandler), slider, "Slider_BeginEdit", false, false) as EventHandler;
        var endHandler = Delegate.CreateDelegate(typeof(EventHandler), slider, "Slider_EndEdit", false, false) as EventHandler;

        if (beginHandler != null) textBoxSlider.BeginEdit += beginHandler;
        if (endHandler != null) textBoxSlider.EndEdit += endHandler;

        host.Children.Add(textBoxSlider);
        _spanSliderField?.SetValue(slider, textBoxSlider);
        _ownsSpanSliderField?.SetValue(slider, true);

        var viewModel = _viewModelProp?.GetValue(slider);
        if (viewModel != null)
        {
            BindingOperations.SetBinding(textBoxSlider, TextBoxSlider.ValueProperty, new Binding("Span")
            {
                Source = viewModel,
                Mode = BindingMode.TwoWay
            });
        }
        BindingOperations.SetBinding(textBoxSlider, TextBoxSlider.DelayProperty, new Binding("Delay")
        {
            Source = slider,
            Mode = BindingMode.OneWay
        });

        return textBoxSlider;
    }

    private static Animation? GetAnimation(AnimationSlider sliderControl)
    {
        var anim = _animationProp?.GetValue(sliderControl) as Animation;
        if (anim != null) return anim;

        var anims = _animationsProp?.GetValue(sliderControl) as Animation[];
        if (anims != null && anims.Length > 0) return anims[0];

        return null;
    }

    private static void UpdateSync(AnimationSlider sliderControl, TextBoxSlider seedSlider)
    {
        try
        {
            var animation = GetAnimation(sliderControl);
            var state = _states.GetOrCreateValue(sliderControl);

            if (state.PrevAnimation != animation)
            {
                if (state.PrevAnimation != null && state.PrevHandler != null)
                {
                    state.PrevAnimation.PropertyChanged -= state.PrevHandler;
                }

                state.PrevAnimation = animation;
                state.PrevHandler = null;

                if (animation != null)
                {
                    PropertyChangedEventHandler handler = (s, e) =>
                    {
                        if (e.PropertyName == nameof(Animation.AnimationType))
                        {
                            SyncSliderValue(seedSlider, (int)animation.AnimationType);
                        }
                    };
                    animation.PropertyChanged += handler;
                    state.PrevHandler = handler;
                }
            }

            if (animation != null)
            {
                SyncSliderValue(seedSlider, (int)animation.AnimationType);
            }
        }
        catch { }
    }

    private static void SetupVisibilityBindings(FrameworkElement spanSlider, TextBoxSlider seedSlider)
    {
        if (BindingOperations.GetBinding(spanSlider, UIElement.VisibilityProperty) == null)
        {
            spanSlider.SetBinding(UIElement.VisibilityProperty, new Binding("AnimationType")
            {
                Converter = SpanSliderVisibilityConverter.Instance,
                FallbackValue = Visibility.Collapsed,
                Mode = BindingMode.OneWay,
            });
        }

        if (BindingOperations.GetBinding(seedSlider, UIElement.VisibilityProperty) == null)
        {
            seedSlider.SetBinding(UIElement.VisibilityProperty, new Binding("AnimationType")
            {
                Converter = SeedSliderVisibilityConverter.Instance,
                FallbackValue = Visibility.Collapsed,
                Mode = BindingMode.OneWay,
            });
        }
    }

    private static TextBoxSlider EnsureSeedSlider(
        AnimationSlider sliderControl, FrameworkElement spanSlider)
    {
        var grid = (_spanSliderHostField?.GetValue(sliderControl) as Grid) ?? (VisualTreeHelper.GetParent(spanSlider) as Grid);
        if (grid == null) return new TextBoxSlider();

        foreach (UIElement child in grid.Children)
            if (child is TextBoxSlider tbs && tbs.Tag is string t && t == InjectedTag)
                return tbs;

        if (grid.RowDefinitions.Count == 0)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        int sliderRow = grid.RowDefinitions.Count - 1;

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

        seedSlider.BeginEdit += (s, e) =>
        {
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
                newSeed = Math.Clamp(newSeed, SeededRandomConsts.MinSeed, SeededRandomConsts.MaxSeed);

                if (_syncing.Contains(seedSlider)) return;
                if (_clickMethod == null) return;

                var anim = GetAnimation(sliderControl);
                if (anim == null) return;

                int currentId = (int)anim.AnimationType;
                if (!SeededRandomConsts.IsSeededRandom(currentId)) return;

                int newId = SeededRandomConsts.EncodeSeedId(newSeed);
                if (newId == currentId) return;

                var fakeItem = new MenuItem { Tag = newId.ToString() };
                _clickMethod.Invoke(sliderControl, new object[] { fakeItem, new RoutedEventArgs() });
            }
            catch { }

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

    private static void SyncSliderValue(TextBoxSlider slider, int typeId)
    {
        if (!SeededRandomConsts.IsSeededRandom(typeId)) return;
        int seed = SeededRandomConsts.DecodeSeed(typeId);
        _syncing.Add(slider);
        try { slider.Value = seed; }
        finally { _syncing.Remove(slider); }
    }

    internal static bool IsIterativeEasing(int typeId)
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
}

[HarmonyPatch(typeof(AnimationSlider), "UpdateSpanSlider")]
internal class SeedSliderUpdateSpanSliderPatch
{
    private static bool Prepare()
        => AccessTools.Method(typeof(AnimationSlider), "UpdateSpanSlider") != null;

    private static void Postfix(AnimationSlider __instance)
    {
        SeedSliderPatch.ProcessSeedSlider(__instance);
    }
}

internal sealed class SpanSliderVisibilityConverter : IValueConverter
{
    public static readonly SpanSliderVisibilityConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int id = value is AnimationType at ? (int)at : (value is int i ? i : -1);
        if (id < 0) return Visibility.Collapsed;

        // 6(ランダム移動), 8(反復移動) は Span 必要
        if (id == 6 || id == 8) return Visibility.Visible;

        // YMM4組み込み標準の Span 不要タイプ (AnimationType.cs より)
        if (id == 0 || id == 1 || id == 3 || id == 5 || id == 15 || id == 103) return Visibility.Collapsed;
        if (id >= 10001 && id <= 10908) return Visibility.Collapsed; // 標準イージング (Quad_In 〜 Bounce_OutIn)
        if (id == 100000 || id == 100001) return Visibility.Collapsed; // 標準ベジェ

        // 上記以外のすべてのプラグイン拡張 ID (33433 や 2,000,000系 など) は Span を表示
        return Visibility.Visible;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => throw new NotImplementedException();
}

internal sealed class SeedSliderVisibilityConverter : IValueConverter
{
    public static readonly SeedSliderVisibilityConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int id = value is AnimationType at ? (int)at : -1;
        return SeededRandomConsts.IsSeededRandom(id)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => throw new NotImplementedException();
}


