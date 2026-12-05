# Phase 0 実機確認

対象: `build/package/handtracker_override_bridge`

1. まだこのドライバーを登録していない場合だけ、SteamVR を起動してパッケージ内の `tools/install-driver.ps1` を実行します。同じパッケージ場所でPhase 0/1/2を続ける場合、登録は一度でよく、更新ごとの再実行は不要です。仮想デバイスが表示されなければSteamVRを再起動します。
2. `tools/bridge_setup.exe` を起動し、左手・右手に使う実トラッカーを選びます。一覧の `current SteamVR mapping` が `/user/hand/left` のserialは左手、`/user/hand/right` のserialは右手に選んでください。この選択はBridge専用設定だけを更新し、既存の `TrackingOverrides` は変更しません。SteamVR のデバイス一覧に `HTOB-LEFT-001` と `HTOB-RIGHT-001` が現れ、選んだ実トラッカーと同じ動きをすることを確認します。
3. 2台の動きが正しいことを確認してから VRChat を閉じ、`tools/bridge_setup.exe --enable-overrides` を実行します。反映されなければ SteamVR を再起動します。
4. VRChat で手の位置とコントローラーのボタン・スティックを確認します。次に片側の実トラッカーの電源を切り、手の姿勢が固まるか、消えるか、コントローラー姿勢へ戻るか、入力が続くかを記録します。自動復帰するとは限りません。
5. トラッカーを再接続し、SteamVR の再起動なしで追跡が戻るか確認します。確認後、`tools/bridge_setup.exe --restore-overrides` を実行します。
6. 次のPhaseへ続ける場合はドライバー登録を残します。このプロジェクトの利用を終了するときだけ、`tools/remove-driver.ps1` を実行して登録を解除します。

結果には SteamVR/VRChat のバージョン、左右の仮想デバイスが表示・追従したか、電源断と再接続後の挙動、コントローラー入力が続いたか、SteamVR再起動が必要だったかを含めてください。すでに同じ手の割当がSteamVRにある場合、セットアップツールは上書きせず停止します。

TrackingOverride は手の姿勢だけを差し替えます。Generic Trackerはボタン、スティック、指のスケルトンを提供しません。姿勢や入力に想定外の変化があれば、すぐ `--restore-overrides` を実行して結果を知らせてください。
