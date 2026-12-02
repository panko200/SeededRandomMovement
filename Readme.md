# プラグイン情報

[![Release](https://img.shields.io/github/v/release/panko200/SeededRandomMovement)](https://github.com/panko200/SeededRandomMovement)
[![Downloads](https://img.shields.io/github/downloads/panko200/SeededRandomMovement/total)](https://github.com/panko200/SeededRandomMovement/releases/latest)
[![License](https://img.shields.io/github/license/panko200/SeededRandomMovement)](https://github.com/panko200/SeededRandomMovement/blob/master/LICENSE)
[![Last Commit](https://img.shields.io/github/last-commit/panko200/SeededRandomMovement)](https://github.com/panko200/SeededRandomMovement/commits/master)

シード付きランダム移動  
製作者：Panko200  
配布場所：https://github.com/panko200/SeededRandomMovement

## 概要

YukkuriMovieMaker4 にて動作するイージングプラグインです。  
標準のランダム移動を拡張し、シード値を自由に設定できる「シード付きランダム移動」をアニメーションスライダーに追加します。

## 使用方法

1. プラグインをインストールして YMM4 を起動する。
2. アイテムを追加し、アニメーションスライダーの右のボタンから、「シード付きランダム移動」を適用する。
3. 任意の設定にすれば、動きます。

## アンインストール方法

1. YMM4 を起動して `ヘルプ(H)` > `その他` > `プラグインフォルダを開く` をクリックする。
2. YMM4 を終了する。
3. `SeededRandomMovement` という名前のフォルダを削除する。

## 注意点

OS : Windows11 (64bit)  
ゆっくりMovieMaker4 : v4.53.0.9  
CPU : Ryzen 7 9700X  
GPU : NVIDIA Geforce RTX 4070 Ti  
RAM : DDR5 32GB x2 (64GB)  
にて動作確認をしています。

### 運用上の注意

_免責事項: 作者は、本プラグインの使用または使用不能に起因するいかなる損害についても、一切の責任を負いません。_

### ID競合について

本プラグインは内部で AnimationType に独自の ID（デフォルト: 2,000,000〜2,001,000）を割り当てています。  
他のプラグインと ID が競合した場合、プラグインフォルダ内の `config.json` を開き、`BaseId` の値を別の大きな整数に変更してから YMM4 を再起動してください。

```json
{
  "BaseId": 2000000
}
```

**ただし、BaseId を変更すると、変更前の設定で保存されたプロジェクトでは「シード付きランダム移動」の設定が読み込めなくなります。**

## アップデート内容

v1.0.0  
公開

v1.0.1  
UIが表示されないことがある問題を修正

v1.0.2  
ゆっくりムービーメーカー v4.55.0.1に対応。

ｖ1.0.3  
YMM4 v4.58以降に対応

## ライセンス

このプラグインは、以下のライブラリを使用しています。

Harmony (Lib.Harmony)

- License: MIT License
- https://github.com/pardeike/Harmony

本プロジェクトは、MIT License のもと公開しています。  
[MIT License](./LICENSE)
