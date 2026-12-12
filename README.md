<div align="center">

<img src="assets/TeToraLink.svg" alt="てトラリンク アイコン" width="128">

# てトラリンク（TeToraLink）

[![Latest release](https://img.shields.io/github/v/release/ParusuRblx/Hand-Tracker-Override-Bridge?style=flat&logo=github)](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ParusuRblx/Hand-Tracker-Override-Bridge/total?style=flat)](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?style=flat)

[ダウンロード](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/releases/latest) · [動作環境](#動作環境) · [使用方法](#使用方法) · [トラブルシューティング](#トラブルシューティング) · [ビルド](#ソースからのビルド)

</div>

てトラリンクは、手の甲に装着したトラッカーを使って、SteamVR上の左右の手の位置・向きを上書きするWindowsアプリです。トラッカーとコントローラーの位置・向きをキャリブレーションし、その結果をもとに手の姿勢を仮想トラッカーとしてSteamVRに出力します。

## ユースケース

- コントローラーを握らずに、手の甲のトラッカーで手の姿勢を動かしたい
- ダンスなど、手を大きく動かすときにトラッカーの動きを手へ反映したい
- ハンドトラッキングと併用し、手の位置・向きをトラッカーで取得したい

> [!NOTE]
> てトラリンクは指トラッキングに対応していません。指を動かすには、コントローラーやHMDのハンドトラッキングを併用してください。

<p align="center">
  <img src="docs/images/tracker-mount.png" alt="手の甲に装着したトラッカー" width="560">
</p>

## 動作環境

- Windows 10 / 11
- SteamVR
- 左右のコントローラー
- 左右の手の甲に装着するトラッカー

動作確認はLighthouseトラッカーで行っています。その他の機器も、SteamVR上で `Generic Tracker` として認識され、有効な姿勢を取得できれば選択できます。ただし、すべての機器で動作を確認したわけではありません。

> [!IMPORTANT]
> QuestやPicoなどのHMDとLighthouseトラッカーのように、異なる方式のトラッキングを併用する場合は、事前に追跡空間を合わせてください。てトラリンクはトラッカーとコントローラーの位置・向きを測定しますが、追跡空間の同期は行いません。

## インストール

1. [最新リリース](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/releases/latest) から `TeToraLink-Setup.exe` をダウンロードします。
2. インストーラーを実行し、ウィザードに従ってインストールします。
3. インストール後、SteamVRを再起動します。
4. スタートメニューまたはデスクトップの「TeToraLink」からアプリを起動します。

標準のインストール先は `%LOCALAPPDATA%\Programs\TeToraLink` です。

## 使用方法

<p align="center">
  <img src="docs/images/dashboard.png" alt="ダッシュボード画面" width="760">
</p>

### セットアップとキャリブレーション

1. SteamVRと、使用するコントローラーおよびトラッカーを起動します。
2. 画面の案内に従い、左右それぞれのコントローラーとトラッカーを選びます。
3. 自動検出を使う場合は、コントローラーを静止させ、手の甲のトラッカーだけを数秒間動かします。検出できない場合は一覧から選択できます。
4. コントローラーを普段どおりに握って手を静止させ、左右それぞれをキャリブレーションします。
5. ダッシュボードで「オーバーライドを有効化」を選びます。元のトラッキングに戻すには「オーバーライドを無効化」を選びます。

<p align="center">
  <img src="docs/images/setup.png" alt="トラッカーの選択画面" width="48%">
  <img src="docs/images/calibration.png" alt="キャリブレーション画面" width="48%">
</p>

### 再キャリブレーションとオフセット調整

ダッシュボードから左右別に再キャリブレーションできます。位置や向きはオフセット調整で微調整できます。オフセットは再キャリブレーション後も保持され、必要に応じてリセットできます。

### トラッキングが途切れた場合

| 状態 | 仮想トラッカーの動作 |
| --- | --- |
| 参照トラッカーの姿勢が一時的に無効になる | 最後に取得した姿勢を保持します |
| 姿勢が有効に戻る | 追従を再開します |
| 参照トラッカーがSteamVRから切断される | 約1.5秒後に仮想姿勢を無効化します |

## トラブルシューティング

### ドライバーの登録に失敗する

SteamVRがインストールされていることを確認してから、アプリを起動して登録を再試行してください。

### オーバーライドが反映されない

SteamVRの起動直後やキャリブレーション後にオーバーライドが反映されない場合は、該当するコントローラーを一度休止状態にしてから復帰させると改善することがあります。ハンドトラッキングへの切り替えなどでコントローラーを休止できます。

### 問題を報告する

不具合は [GitHub Issues](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/issues) から報告できます。必要に応じて、アプリ画面下部の「診断レポートを保存」から作成したレポートを添えてください。

> [!CAUTION]
> 診断レポートには、デバイスのシリアル番号やWindowsのユーザー名が含まれる場合があります。共有前に内容を確認してください。

## 更新とアンインストール

### 更新

1. アプリとSteamVRを終了します。
2. [最新リリース](https://github.com/ParusuRblx/Hand-Tracker-Override-Bridge/releases/latest) から新しい `TeToraLink-Setup.exe` をダウンロードし、既存のインストール先へ上書きインストールします。
3. インストール先を変更した場合は、SteamVRを再起動してからアプリを起動します。

### アンインストール

1. アプリで「オーバーライドを無効化」します。
2. アプリとSteamVRを終了します。
3. Windowsの「設定」>「アプリ」>「インストールされているアプリ」（Windows 10 は「アプリと機能」）から「TeToraLink」をアンインストールします。

SteamVRが起動中の場合や、ドライバーの登録解除に失敗した場合はアンインストールが中断されます。アプリと SteamVRを終了し、問題を解消してから再試行してください。アンインストール後も、SteamVR に保存されたセットアップ値とキャリブレーション値は残ります。

## ソースからのビルド

### 必要な環境

- Windows
- Visual Studio 2022（C++によるデスクトップ開発）
- CMake 3.20 以降
- .NET 8 SDK
- [Valve OpenVR SDK](https://github.com/ValveSoftware/openvr)
- Inno Setup 6

OpenVR SDKのルートディレクトリには、`headers/openvr_driver.h` と `lib/win64/openvr_api.lib` が必要です。

### ビルド手順

PowerShellでリポジトリのルートから実行します。`OPENVR_SDK_ROOT` にはOpenVR SDKの配置先を指定してください。

```powershell
cmake -S . -B build -DOPENVR_SDK_ROOT="C:/SDK/openvr"
.\tools\build-installer.ps1
```

ビルドが成功すると、`dist/TeToraLink-Setup.exe` が生成されます。

## ライセンス

ソースコードは [MIT License](LICENSE) のもとで公開しています。

サードパーティ製ソフトウェアは、それぞれのライセンスに従います。OpenVR SDKのライセンスと著作権表示は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
