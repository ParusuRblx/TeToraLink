<div align="center">

<img src="assets/TeToraLink.svg" alt="てトラリンク アイコン" width="128">

<a name="tetoralink"></a>

# てトラリンク（TeToraLink）

[English](README.md) | **日本語**

[![Latest release](https://img.shields.io/github/v/release/ParusuRblx/TeToraLink?style=flat&logo=github)](https://github.com/ParusuRblx/TeToraLink/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ParusuRblx/TeToraLink/total?style=flat)](https://github.com/ParusuRblx/TeToraLink/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?style=flat)

[ダウンロード](https://github.com/ParusuRblx/TeToraLink/releases/latest) · [インストール](#インストール) · [動作環境](#動作環境) · [使用方法](#使用方法) · [トラブルシューティング](#トラブルシューティング) · [ビルド](#ソースからのビルド)

</div>

てトラリンクは、手の甲に付けたトラッカーの動きを、SteamVR上の左右の手に反映するWindowsアプリです。

<a name="overview"></a>

## 概要

手の甲に付けたトラッカーと、手に握ったコントローラーでは、位置も向きもずれています。最初にコントローラーを普段どおりに握り、このずれを測ります。

てトラリンクは、測ったずれを補正したうえで、手の位置と向きを仮想トラッカーとしてSteamVRに送ります。手の甲のトラッカーの動きでSteamVR上の手の位置と向きを置き換える機能を「オーバーライド」と呼びます。有効・無効の切り替えにはSteamVRの再起動が必要です。有効化した後は、SteamVRを再起動せずにトラッカーを切り替えたり、位置や向きを微調整したりできます。

仕組みについては[技術的解説](#技術的解説)をご覧ください。

<a name="use-cases"></a>

## ユースケース

- コントローラーを握らずに、手の甲のトラッカーで手の姿勢を反映したい
- ダンスなど、激しく動くときにコントローラーを握らずに動きを反映したい
- ハンドトラッキングと併用し、手の位置・向きをトラッカーで取得したい
- ヘッドセットのハンドトラッキングより安定した手の位置を使いたい

> [!NOTE]
> 指のトラッキングには対応していません。指を動かすには、コントローラーやHMDのハンドトラッキングを併用してください。

<a name="requirements"></a>

## 動作環境

- Windows 10 / 11
- SteamVR
- 左右のコントローラー（キャリブレーション用）
- 左右の手の甲に装着するトラッカー

トラッカーを手に装着するストラップは別途ご用意ください。

動作確認はLighthouse方式のトラッカーで行っています。その他の機器も、SteamVR上で `Generic Tracker` として認識され、有効な姿勢を取得できれば選択できます。ただし、すべての機器での動作は確認できていません

> [!IMPORTANT]
> QuestやPicoなどのHMDとLighthouseトラッカーのように、異なる方式のトラッキングを併用する場合は、事前に追跡空間を合わせてください。てトラリンクはトラッカーとコントローラーの位置・向きを測定しますが、追跡空間の同期は行いません。

<p align="center">
  <img src="docs/images/tracker-mount.png" alt="手の甲に装着したトラッカー" width="560">
</p>

<a name="installation"></a>

## インストール

1. [最新リリース](https://github.com/ParusuRblx/TeToraLink/releases/latest) から `TeToraLink-Setup.exe` をダウンロードします。
2. SteamVRを終了し、インストーラーを実行してウィザードの指示に従います。
3. インストール後、SteamVRを起動します。
4. スタートメニューまたはデスクトップの「TeToraLink」からアプリを起動します。

標準のインストール先は `%LOCALAPPDATA%\Programs\TeToraLink` です。

> [!NOTE]
> ダウンロードや起動がブロックされた場合は、[ウイルス対策ソフトで警告が出る場合](#ウイルス対策ソフトで警告が出る場合)をご覧ください。

<a name="usage"></a>

## 使用方法

<a name="setup-and-calibration"></a>

### セットアップとキャリブレーション

1. SteamVRと使用するコントローラー、およびトラッカーを起動します。
2. 画面の案内に従って、左右それぞれのコントローラーとトラッカーを選びます。
3. 自動検出を使う場合は、コントローラーを静止させ、手の甲のトラッカーだけを数秒間動かします。検出できない場合は一覧から選択できます。
4. コントローラーを普段どおりに握って手を静止させ、左右それぞれをキャリブレーションします。
5. アプリのダッシュボードで「オーバーライドを有効化」を選び、SteamVRを再起動します。

> [!NOTE]
> SteamVRが停止中はキャリブレーションとオーバーライドの切り替えは操作できません。

<p align="center">
  <img src="docs/images/dashboard_jp.png" alt="ダッシュボード画面" width="760">
</p>

<a name="recalibration-and-offset-adjustment"></a>

### 再キャリブレーションとオフセット調整

SteamVRの起動中にダッシュボードから再キャリブレーションができます。位置や向きは「オフセットを調整」で微調整でき、再キャリブレーション後も保持されます。必要に応じてリセットできます。

<a name="tracking-interruptions"></a>

### トラッキングが途切れた場合

| 状態 | 仮想トラッカーの動作 |
| --- | --- |
| 参照トラッカーの姿勢が一時的に無効になる | 最後に取得した姿勢を保持します |
| 姿勢が有効に戻る | 追従を再開します |
| 参照トラッカーがSteamVRから切断される | 約1.5秒後に仮想姿勢を無効化します |

<a name="settings"></a>

### 設定

画面下部の「設定」から設定画面を開くことができます。

- 表示言語：デフォルトではシステムの言語設定に従います。
- SteamVRの再起動案内を表示しない：再起動の案内で「今後このメッセージを表示しない」にチェックを入れると、次回から案内が表示されなくなります。再び表示するにはチェックを外してください。

<a name="troubleshooting"></a>

## トラブルシューティング

<a name="i-cant-calibrate-my-hands-or-switch-the-override-on-or-off"></a>

### キャリブレーションやオーバーライドの切り替えが操作できない

SteamVRが起動していることを確認してください。

<a name="antivirus-warnings"></a>

### ウイルス対策ソフトで警告が出る場合

インストーラーのダウンロードや実行時に、Windowsやウイルス対策ソフトが警告を出すことがあります。てトラリンクは悪意のあるソフトではありませんが、次の理由で誤検知されやすい状態です。

- インストーラーにコード署名がない
- 公開されたばかりで、利用実績が少ない
- SteamVRの設定ファイルを書き換える

ソースコードは公開しており、[自分でビルド](#ソースからのビルド)することもできます。

> [!IMPORTANT]
> 以下は、[公式のリリースページ](https://github.com/ParusuRblx/TeToraLink/releases/latest)から入手したファイルに対してのみ行ってください。

<a name="smartscreen-displays-a-warning"></a>

#### SmartScreenの警告が出た場合

「WindowsによってPCが保護されました」と表示された場合は、「詳細情報」を選び、「実行」を選択します。

<a name="a-file-was-removed-or-quarantined"></a>

#### ファイルが削除・隔離された場合

1. ウイルス対策ソフトの隔離や履歴の画面から、該当ファイルを復元します。Windowsセキュリティでは、「ウイルスと脅威の防止」>「保護の履歴」から操作できます。
2. 再び削除されないよう、除外設定にインストール先（標準では `%LOCALAPPDATA%\Programs\TeToraLink`）を追加します。Windowsセキュリティでは、「ウイルスと脅威の防止」>「設定の管理」>「除外の追加または削除」から追加できます。
3. インストールを再試行します。

<a name="verify-the-installer"></a>

#### ファイルの整合性を確認する

PowerShellで次を実行し、リリースページに載せたハッシュと一致するか確認します。

```powershell
Get-FileHash .\TeToraLink-Setup.exe -Algorithm SHA256
```

誤検知の場合は、ウイルス対策ソフトの提供元へ報告いただけると、解消されやすくなります。解決しない場合は[Issues](https://github.com/ParusuRblx/TeToraLink/issues)でお知らせください（[問題を報告する](#問題を報告する)を参照）。

<a name="driver-registration-fails"></a>

### ドライバーの登録に失敗する

インストール時などにドライバーの登録に失敗する場合は、SteamVRがインストールされていることを確認してから、インストーラーを起動して登録を再試行してください。

<a name="the-override-doesnt-take-effect"></a>

### オーバーライドが反映されない

SteamVRの起動直後やキャリブレーション後にオーバーライドが反映されない場合は、該当するコントローラーを一度休止状態にしてから復帰させると改善することがあります。ハンドトラッキングへの切り替えなどでコントローラーを休止できます。

<a name="report-an-issue"></a>

### 問題を報告する

不具合は[Issues](https://github.com/ParusuRblx/TeToraLink/issues)から報告できます。必要に応じて、以下の手順で作成した診断レポートを添付してください。

- 画面下部の「設定」→「診断レポートを保存」

> [!CAUTION]
> 診断レポートには、デバイスのシリアル番号やWindowsのユーザー名が含まれる場合があります。共有前に内容を確認してください。

<a name="updates-and-removal"></a>

## 更新とアンインストール

<a name="update"></a>

### 更新

1. アプリとSteamVRを終了します。
2. 新しいバージョンのインストーラーを実行し、既存のインストール先へ上書きインストールします。

前回と異なるインストール先を選んだ場合のみ、SteamVRを再起動してからアプリを起動してください。

<a name="uninstall"></a>

### アンインストール

1. SteamVRを起動し、アプリで「オーバーライドを無効化」します。
2. アプリとSteamVRを終了します。
3. Windowsの「設定」>「アプリ」>「インストールされているアプリ」（Windows 10 は「アプリと機能」）から「TeToraLink」をアンインストールします。

SteamVRが起動中の場合や、ドライバーの登録解除に失敗した場合はアンインストールが中断されます。アプリとSteamVRを終了し、問題を解消してから再試行してください。アンインストール後も、SteamVRに保存されたセットアップ値とキャリブレーション値は残ります。

<a name="remove-saved-settings"></a>

### 設定値を完全に削除する

表示言語と再起動案内の設定を初期化するには、アプリを終了して `%LOCALAPPDATA%\TeToraLink\settings.json` を削除してください。

アンインストール後も、SteamVRの設定ファイルには設定値が残ります。これらも削除したい場合は、以下の手順で編集します。

作業前に、[アンインストール](#アンインストール)の手順に従ってアプリでオーバーライドを無効化し、アプリをアンインストールしてください。オーバーライドが有効なまま設定値を削除すると、以前のTrackingOverrides設定を復元できなくなることがあります。

1. SteamVRを終了します。
2. `steamvr.vrsettings` のバックアップを作成します。このファイルは、標準では `C:\Program Files (x86)\Steam\config\steamvr.vrsettings` にあります。Steamを別の場所にインストールしている場合は、そのインストール先の `config` フォルダーを確認してください。
3. テキストエディターで `steamvr.vrsettings` を開き、次の2つのセクションを削除します。
   - `driver_tetoralink`
   - `driver_tetoralink_setup`
4. `TrackingOverrides` セクションに次の項目が残っていれば、その項目だけを削除します。`TrackingOverrides` セクション内の他の項目や、セクション自体は削除しないでください。
   - `/devices/tetoralink/HTOB-LEFT-001`
   - `/devices/tetoralink/HTOB-RIGHT-001`
5. ファイルを保存して閉じます。

> [!CAUTION]
> JSONの形式が崩れるとSteamVRの設定が読み込めなくなります。項目を削除するときは、前後の`,`や`{}`を壊さないよう注意してください。問題が起きた場合は、手順2のバックアップから復元します。

<a name="how-it-works"></a>

## 技術的解説

てトラリンクは、SteamVRのTrackingOverrides機能を利用しています。

1. キャリブレーション時に、参照トラッカーとコントローラーの相対的な位置・向きを測定し、オフセットとして保存します。
2. 動作中は、参照トラッカーの姿勢にオフセットを適用した姿勢を、仮想トラッカーとして出力します。
3. TrackingOverridesにはこの仮想トラッカーを指定します。

オーバーライドが有効な間は、TrackingOverridesの参照先が仮想トラッカーのままなので、参照するトラッカーの切り替えやオフセット調整はアプリ内で完結します。オフセットはすべてのアプリに共通して反映されます。

> [!NOTE]
> TrackingOverridesは、コントローラーの割り当て先を別デバイスに差し替えるSteamVRの設定です。

<a name="build-from-source"></a>

## ソースからのビルド

<a name="build-requirements"></a>

### 必要な環境

- Windows 10 / 11
- Visual Studio 2022（C++によるデスクトップ開発）
- CMake 3.20 以降
- .NET 8 SDK
- [Valve OpenVR SDK](https://github.com/ValveSoftware/openvr)
- Inno Setup 6

OpenVR SDKのルートディレクトリには、`headers/openvr_driver.h` と `lib/win64/openvr_api.lib` が必要です。

<a name="build-steps"></a>

### ビルド手順

PowerShellでリポジトリのルートから実行します。`OPENVR_SDK_ROOT` にはOpenVR SDKの配置先を指定してください。

```powershell
cmake -S . -B build -DOPENVR_SDK_ROOT="C:/SDK/openvr"
.\tools\build-installer.ps1
```

`build-installer.ps1` は、ドライバーとアプリのビルド、およびインストーラーの作成までを行います。ビルドが成功すると、`dist/TeToraLink-Setup.exe` が生成されます。

<a name="license"></a>

## ライセンス

ソースコードは [MIT License](LICENSE) のもとで公開しています。

サードパーティ製ソフトウェアは、それぞれのライセンスに従います。OpenVR SDKのライセンスと著作権表示は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。

<a name="use-of-generative-ai"></a>

## 生成AIの利用

開発・保守の一部で生成AIを補助的に利用しています。コードの作成・修正案、調査、ドキュメント作成などに利用し、成果物は開発者が動作確認をしたうえで公開しています。
