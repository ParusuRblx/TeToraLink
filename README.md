<div align="center">

<img src="assets/TeToraLink.svg" alt="てトラリンク アイコン" width="128">

# てトラリンク（TeToraLink）

[![Latest release](https://img.shields.io/github/v/release/ParusuRblx/TeToraLink?style=flat&logo=github)](https://github.com/ParusuRblx/TeToraLink/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ParusuRblx/TeToraLink/total?style=flat)](https://github.com/ParusuRblx/TeToraLink/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?style=flat)

[ダウンロード](https://github.com/ParusuRblx/TeToraLink/releases/latest) · [動作環境](#動作環境) · [使用方法](#使用方法) · [トラブルシューティング](#トラブルシューティング) · [ビルド](#ソースからのビルド)

</div>

てトラリンクは、手の甲に付けたトラッカーの動きを、SteamVR上の左右の手に反映するWindowsアプリです。

## このアプリがすること

手の甲に付けたトラッカーと、手に握ったコントローラーは、位置も向きも異なります。最初にコントローラーを普段どおりに握り、このずれを測ります（キャリブレーション）。

てトラリンクは、測ったずれを補正してから、手の位置と向きを仮想トラッカーとしてSteamVRに送ります。たとえば、ゲーム内の手が少し前に出ているときは、てトラリンクで手の位置を手前に調整できます。同じ調整がSteamVRを使うほかのゲームにも反映されます。

この仮想トラッカーでSteamVR上の手の位置と向きを上書きする機能を「オーバーライド」と呼びます。**有効・無効の切り替えにはSteamVRの再起動が必要です。** 有効化した後は、SteamVRを再起動せずにトラッカーを切り替えたり、位置や向きを微調整したりできます。

仕組みについては[技術的解説](#技術的解説)をご覧ください。

## ユースケース

- コントローラーを握らずに、手の甲のトラッカーで手の姿勢を動かしたい
- ダンスなど、激しく動くときにコントローラーを握らずに動きを反映したい
- ハンドトラッキングと併用し、手の位置・向きをトラッカーで取得したい
- ヘッドセットのハンドトラッキングより安定した手の位置を使いたい

> [!NOTE]
> 指のトラッキングには対応していません。指を動かすには、コントローラーやHMDのハンドトラッキングを併用してください。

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
2. SteamVRを終了し、インストーラーを実行してウィザードに従います。
3. インストール後、SteamVRを起動します。
4. スタートメニューまたはデスクトップの「TeToraLink」からアプリを起動します。

標準のインストール先は `%LOCALAPPDATA%\Programs\TeToraLink` です。

> [!NOTE]
> ダウンロードや起動がブロックされた場合は、[ウイルス対策ソフトで警告が出る場合](#ウイルス対策ソフトで警告が出る場合)をご覧ください。

## 使用方法

`TrackingOverrides` を手動で設定していた方も、事前の編集は不要です。オーバーライドを有効にすると、左右の手への既存の割り当てを一時保存し、仮想トラッカーに切り替えます。無効にすると元の割り当てが戻ります。退避中に同じデバイスに別の割り当てを設定した場合は、その変更を優先します。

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

### ウイルス対策ソフトで警告が出る場合

1. 警告に表示されたファイル名と検出名を確認します。Microsoft Defenderの場合は「Windows セキュリティ」の[保護の履歴](https://support.microsoft.com/ja-jp/windows/security/windows-security/protection-history-in-the-windows-security-app)で確認できます。
2. `TeToraLink-Setup.exe` が手元にある場合は、保存先のフォルダーでPowerShellを開き、以下のコマンドを実行します。表示された値を[同じバージョンのリリースページ](https://github.com/ParusuRblx/TeToraLink/releases)に記載されたSHA-256と照合してください。

   ```powershell
   (Get-FileHash -Algorithm SHA256 -LiteralPath .\TeToraLink-Setup.exe).Hash
   ```

3. 値が異なる場合は実行せず、公式リリースからダウンロードし直してください。一致しても警告が続く場合や、ファイルが隔離された場合は、保護を有効にしたまま、アプリのバージョン、ウイルス対策ソフト名、ファイル名、検出名を添えて[問題を報告](#問題を報告する)してください。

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
3. SteamVRを起動してからアプリを起動します。

v1.0.0からの更新時は、オーバーライドを無効化する必要はありません。インストーラーがデバイス選択、キャリブレーション、オフセット、オーバーライドの設定を新しいドライバー名に引き継ぎます。オーバーライドが有効な場合は、更新時に左右の手への既存の割り当てを自動で退避します。

設定の移行時には、`steamvr.vrsettings` と同じフォルダーに移行前のバックアップ（`steamvr.vrsettings.*.tetoralink.bak`）が作成されます。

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
   - `driver_tetoralink`
   - `driver_tetoralink_setup`
4. `TrackingOverrides` セクションに次の項目が残っていれば、その項目だけを削除します。`TrackingOverrides` セクション内の他の項目や、セクション自体は削除しないでください。
   - `/devices/tetoralink/HTOB-LEFT-001`
   - `/devices/tetoralink/HTOB-RIGHT-001`
5. ファイルを保存して閉じます。

> [!CAUTION]
> JSONの形式が崩れるとSteamVRの設定が読み込めなくなります。項目を削除するときは、前後の`,`や`{}`を壊さないよう注意してください。問題が起きた場合は、手順2のバックアップから復元します。

## 技術的解説

てトラリンクは、SteamVRのTrackingOverrides機能を利用しています。

1. キャリブレーション時に、参照トラッカーとコントローラーの相対的な位置・向きを測定し、オフセットとして保存します。
2. 動作中は、参照トラッカーの姿勢にオフセットを適用した姿勢を、仮想トラッカーとして出力します。
3. TrackingOverridesには実機ではなく、この仮想トラッカーを指定します。

オーバーライドが有効な間は、TrackingOverridesの参照先が仮想トラッカーのままなので、参照するトラッカーの切り替えやオフセット調整はアプリ内で完結します。オフセットはすべてのアプリに共通して反映されます。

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
