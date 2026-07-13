using HarmonyLib;
using System;
using System.Reflection;
using System.Windows;
using YukkuriMovieMaker.Plugin;

#nullable enable
namespace SeededRandomMovement;

public class SeededRandomMovement : IPlugin
{
    private static bool _initialized;

    static SeededRandomMovement()
    {
        if (_initialized) return;
        Initialize();
        _initialized = true;
    }

    public string Name => "シード付きランダム移動";

    private static void Initialize()
    {
        try
        {
            SeededRandomConfig.Load();

            var harmony = new Harmony("com.panko200.seededrandommove");

            // 属性で書けるパッチは一括適用
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            // 拡張メソッドは手動で適用
            ToExoStringPatch.Apply(harmony);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"初期化エラー: {ex.Message}\n\n{ex.StackTrace}",
                "SeededRandomMovement Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
