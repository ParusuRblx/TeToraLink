<div align="center">

<img src="assets/TeToraLink.svg" alt="てトラリンク アイコン" width="128">

# てトラリンク（TeToraLink）

[![Latest release](https://img.shields.io/github/v/release/ParusuRblx/TeToraLink?style=flat&logo=github)](https://github.com/ParusuRblx/TeToraLink/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ParusuRblx/TeToraLink/total?style=flat)](https://github.com/ParusuRblx/TeToraLink/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?style=flat)

[ダウンロード](https://github.com/ParusuRblx/TeToraLink/releases/latest) · [動作環境](#動作環境) · [使用方法](#使用方法) · [トラブルシューティング](#トラブルシューティング) · [ビルド](#ソースからのビルド)

</div>

てトラリンクは、手の甲に装着したトラッカーを使って、SteamVR上の左右の手の姿勢を上書きするWindowsアプリです。トラッカーとコントローラーの相対的な位置・向きをキャリブレーションし、その結果を反映した仮想トラッカーをSteamVRに出力します。

TrackingOverridesを手動で設定する従来の方法では、使用するデバイスを変えるたびに設定の書き換えが必要で、オフセットの調整もアプリごとに行う必要がありました。てトラリンクは、TrackingOverridesの参照先を仮想トラッカーに固定します。そのため、一度オーバーライドを有効化すれば、対象デバイスの切り替えやオフセット調整をSteamVRの再起動なしで、すべてのアプリに共通して行えます。

## ユースケース

- コントローラーを握らずに、手の甲のトラッカーで手の姿勢を動かしたい
- ダンスなど、激しく動くときにコントローラーを握らずに動きを反映したい
- ハンドトラッキングと併用し、手の位置・向きをトラッカーで取得したい
- ヘッドセットのハンドトラッキングより安定した手の位置を使いたい

> [!NOTE]
> 指トラッキングは対応していません。指を動かすには、コントローラーやHMDのハンドトラッキングを併用してください。

## 動作環境

- Windows 10 / 11
- SteamVR
- 左右のコントローラー（キャリブレーション用）
- 左右の手の甲に装着するトラッカー

トラッカーを手に装着するストラップは別途ご用意ください。

動作確認はLighthouseトラッカーで行っています。その他の機器も、SteamVR上で `Generic Tracker` として認識され、有効な姿勢を取得できれば選択できます。ただし、すべての機器で動作を確認したわけではありません。

> [!IMPORTANT]
> QuestやPicoなどのHMDとLighthouseトラッカーのように、異なる方式のトラッキングを併用する場合は、事前に追跡空間を合わせてください。てトラリンクはトラッカーとコントローラーの位置・向きを測定しますが、追跡空間の同期は行いません。

<p align="center">
  <img src="docs/images/tracker-mount.png" alt="手の甲に装着したトラッカー" width="560">
</p>

## インストール

1. [最新リリース](https://github.com/ParusuRblx/TeToraLink/releases/latest) から `TeToraLink-Setup.exe` をダウンロードします。
2. インストーラーを実行し、ウィザードに従ってインストールします。
3. インストール後、SteamVRを再起動します。
4. スタートメニューまたはデスクトップの「TeToraLink」からアプリを起動します。

標準のインストール先は `%LOCALAPPDATA%\Programs\TeToraLink` です。

## 使用方法

### セットアップとキャリブレーション

1. SteamVRと、使用するコントローラーおよびトラッカーを起動します。
2. 画面の案内に従い、左右それぞれのコントローラーとトラッカーを選びます。
3. 自動検出を使う場合は、コントローラーを静止させ、手の甲のトラッカーだけを数秒間動かします。検出できない場合は一覧から選択できます。
4. コントローラーを普段どおりに握って手を静止させ、左右それぞれをキャリブレーションします。
5. ダッシュボードで「オーバーライドを有効化」を選び、SteamVRを再起動します。元のトラッキングに戻すには「オーバーライドを無効化」を選びます。

> [!NOTE]
> オーバーライド設定の変更は、SteamVRの再起動後に適用されます。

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

インストール時などにドライバーの登録に失敗する場合は、SteamVRがインストールされていることを確認してから、アプリを起動して登録を再試行してください。

### オーバーライドが反映されない

SteamVRの起動直後やキャリブレーション後にオーバーライドが反映されない場合は、該当するコントローラーを一度休止状態にしてから復帰させると改善することがあります。ハンドトラッキングへの切り替えなどでコントローラーを休止できます。

### 問題を報告する

不具合は [GitHub Issues](https://github.com/ParusuRblx/TeToraLink/issues) から報告できます。必要に応じて、アプリ画面下部の「診断レポートを保存」から作成したレポートを添えてください。

> [!CAUTION]
> 診断レポートには、デバイスのシリアル番号やWindowsのユーザー名が含まれる場合があります。共有前に内容を確認してください。

## 更新とアンインストール

### 更新

1. アプリとSteamVRを終了します。
2. 新しいバージョンのインストーラーを実行し、既存のインストール先へ上書きインストールします。

前回と異なるインストール先を選んだ場合のみ、SteamVRを再起動してからアプリを起動してください。

### アンインストール

1. アプリで「オーバーライドを無効化」します。
2. アプリとSteamVRを終了します。
3. Windowsの「設定」>「アプリ」>「インストールされているアプリ」（Windows 10 は「アプリと機能」）から「TeToraLink」をアンインストールします。

SteamVRが起動中の場合や、ドライバーの登録解除に失敗した場合はアンインストールが中断されます。アプリとSteamVRを終了し、問題を解消してから再試行してください。アンインストール後も、SteamVRに保存されたセットアップ値とキャリブレーション値は残ります。

### 設定値を完全に削除する

アンインストール後も、SteamVRの設定ファイルには設定値が残ります。これらも削除したい場合は、以下の手順で編集します。

作業前に、前節の手順に従ってアプリでオーバーライドを無効化し、アプリをアンインストールしてください。オーバーライドが有効なまま設定値を削除すると、以前のTrackingOverrides設定を復元できなくなることがあります。

1. SteamVRを終了します。
2. `steamvr.vrsettings` のバックアップを作成します。このファイルは、標準では `C:\Program Files (x86)\Steam\config\steamvr.vrsettings` にあります。Steamを別の場所にインストールしている場合は、そのインストール先の `config` フォルダーを確認してください。
3. テキストエディターで `steamvr.vrsettings` を開き、次の2つのセクションを削除します。
   - `driver_handtracker_override_bridge`
   - `driver_handtracker_override_bridge_setup`
4. `TrackingOverrides` セクションに次の項目が残っていれば、その項目だけを削除します。`TrackingOverrides` セクション内の他の項目や、セクション自体は削除しないでください。
   - `/devices/handtracker_override_bridge/HTOB-LEFT-001`
   - `/devices/handtracker_override_bridge/HTOB-RIGHT-001`
5. ファイルを保存して閉じます。

> [!CAUTION]
> JSONの形式が崩れるとSteamVRの設定が読み込めなくなります。項目を削除するときは、前後の`,`や`{}`を壊さないよう注意してください。問題が起きた場合は、手順2のバックアップから復元します。

## 技術的解説

てトラリンクは、SteamVRのTrackingOverrides機能を利用しています。

1. キャリブレーション時に、参照トラッカーとコントローラーの相対的な位置・向きを測定し、オフセットとして保存します。
2. 動作中は、参照トラッカーの姿勢にオフセットを適用した姿勢を、仮想トラッカーとして出力します。
3. TrackingOverridesには実機ではなく、この仮想トラッカーを指定します。

TrackingOverridesの参照先は常に仮想トラッカーのままなので、参照するトラッカーの切り替えやオフセット調整はアプリ内で完結します。オフセットはすべてのアプリに共通して反映されます。

> [!NOTE]
> オーバーライド自体の有効化・無効化には、SteamVRの再起動が必要です。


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

`build-installer.ps1` は、ドライバーとアプリのビルド、およびインストーラーの作成までを行います。ビルドが成功すると、`dist/TeToraLink-Setup.exe` が生成されます。

## ライセンス

ソースコードは [MIT License](LICENSE) のもとで公開しています。

サードパーティ製ソフトウェアは、それぞれのライセンスに従います。OpenVR SDKのライセンスと著作権表示は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。

## 生成AIの利用

開発・保守の一部で生成AIを補助的に利用しています。コードの作成・修正案、調査、ドキュメント作成などに利用し、成果物は開発者が確認しています。リリース前にはビルドと実機での動作確認を行っています。
