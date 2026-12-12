namespace HandTrackerOverrideBridge;

// 日本語UIの文言を一元管理する。翻訳や複数言語対応は現時点では行わない。
internal static class UiText
{
public const string WindowTitle = "てトラリンク";
    public const string InitialStepCounter = "ステップ 1 / 7";
    public const string StepCounter = "ステップ {0} / 7";

    public const string ControllerTitleLeft = "左手のコントローラー";
    public const string ControllerTitleRight = "右手のコントローラー";
    public const string ControllerInstruction = "使用するコントローラーを選択してください。";
    public const string ControllerLabel = "コントローラー";

    public const string TrackerTitleLeft = "左手のトラッカー";
    public const string TrackerTitleRight = "右手のトラッカー";
    public const string TrackerSelectionInstruction = "トラッカーを自動検出するか、一覧から選択してください。";
    public const string TrackerDetectionInstruction = "検出中は対象のトラッカーを振ってください。";
    public const string TrackerForThisHand = "割り当てるトラッカー";
    public const string FindAutomatically = "自動検出";

    public const string CalibrationTitleLeft = "左手のキャリブレーション";
    public const string CalibrationTitleRight = "右手のキャリブレーション";
    public const string CalibrationInstruction = "コントローラーを自然に握り、手を動かさずにキャリブレーションを実行してください。";
    public const string TrackerLabel = "トラッカー";
    public const string Calibrate = "キャリブレーションを開始";
    public const string NotCalibrated = "キャリブレーション未実施";
    public const string Ready = "準備完了";

    public const string OverrideInstruction = "左右のコントローラーの位置と回転を、割り当てられたトラッカーのトラッキング情報でオーバーライドします。";
    public const string LeftHand = "左手";
    public const string RightHand = "右手";
    public const string EnableOverride = "オーバーライドを有効化";
    public const string DisableOverride = "オーバーライドを無効化";

    public const string Dashboard = "ダッシュボード";
    public const string DashboardInstruction = "デバイスの状態確認、キャリブレーション、オフセット調整を行います。";
    public const string TrackerUnselected = "トラッカー: 未選択";
    public const string ControllerUnselected = "コントローラー: 未選択";
    public const string CalibrateOnDashboard = "キャリブレーション";
    public const string EditOffset = "オフセットを調整";

    public const string Setup = "セットアップ";
    public const string Close = "閉じる";
    public const string ShowLog = "ログを表示";
    public const string HideLog = "ログを非表示";
    public const string SaveDiagnosticReport = "診断レポートを保存";
    public const string Back = "戻る";
    public const string Next = "次へ";
    public const string DashboardNavigation = "ダッシュボードへ移動";

    public const string LeftOffsetTitle = "左手のオフセット調整";
    public const string RightOffsetTitle = "右手のオフセット調整";
    public const string OffsetDescription = "キャリブレーション結果に適用する追加オフセットを設定します。この設定は再キャリブレーション後も保持されます。";
    public const string PositionCm = "位置オフセット (cm)";
    public const string RotationDegrees = "回転オフセット (°)";
    public const string ResetAdjustment = "追加オフセットをリセット";
    public const string Cancel = "キャンセル";
    public const string Save = "保存";
    public const string InvalidOffsetNumbers = "すべての項目に有効な数値を入力してください。";
    public const string OffsetRange = "位置オフセットは ±100 cm、回転オフセットは ±3600° の範囲で入力してください。";

    public const string AppStarted = "アプリケーションを起動";
    public const string AppStartedDetails = "SteamVR の接続状態の監視を開始しました。";
    public const string AppClosed = "アプリケーションを終了";
    public const string Success = "成功";
    public const string Failure = "失敗";

    public const string SteamVrConnected = "SteamVR に接続";
    public const string SteamVrDisconnected = "SteamVR との接続を切断";

    public const string ControllerSelected = "{0}のコントローラーを選択";
    public const string TrackerSelected = "{0}のトラッカーを選択";
    public const string Selected = "選択済み: {0}";

    public const string DetectingTracker = "トラッカーを検出しています。対象のトラッカーを振ってください…";
    public const string TrackerDetected = "トラッカーを検出しました: {0}";
    public const string TrackerNotDetected = "トラッカーを検出できませんでした。対象のトラッカーを振って再試行するか、一覧から選択してください。";

    public const string CalibrationStarted = "{0}のキャリブレーションを開始";
    public const string Calibrating = "{0}のキャリブレーションを実行中…";
    public const string CalibrationFinished = "{0}のキャリブレーション";
    public const string TrackingDidNotResume = "コントローラーのトラッキングが復帰しませんでした。";
    public const string CalibrationFailed = "キャリブレーションに失敗しました。";
    public const string CalibrationCompleteCheckLog = "キャリブレーションが完了しました。詳細な結果はログを確認してください。";
    public const string CalibrationCompleteSummary = "キャリブレーションが完了しました。";

    public const string SaveDeviceSelection = "デバイスの選択設定を保存";
    public const string DeviceSelectionSaveFailed = "デバイスの選択設定を保存できませんでした。";

    public const string OverrideEnabled = "オーバーライドを有効化";
    public const string OverrideDisabled = "オーバーライドを無効化";
    public const string SetupStarted = "セットアップを開始";

    public const string DiagnosticReportQuestion = "診断レポートを保存しますか？";
    public const string DiagnosticReportPrivacy = "診断レポートには、SteamVR の設定、SteamVR サーバーログ、およびアプリケーションの操作履歴が含まれます。デバイスのシリアル番号や Windows ユーザー名などの情報が含まれる場合があります。第三者と共有する前に、レポートの内容を確認してください。";
    public const string ChooseSaveLocation = "保存先を選択";
    public const string ReportCreated = "診断レポートを生成";
    public const string ReportSaved = "診断レポートを保存";
    public const string ReportSavedTitle = "診断レポートの保存完了";
    public const string ReportSavedMessage = "診断レポートを保存しました。";
    public const string ReportSaveFailed = "診断レポートの保存に失敗";
    public const string ReportSaveFailedTitle = "診断レポートの保存に失敗しました";
    public const string ReportSaveFailedMessage = "診断レポートを保存できませんでした。\n{0}";

    public const string OffsetSaved = "{0}のオフセット設定を保存";
    public const string AdjustmentSaved = "{0}の追加オフセットを保存しました。";
    public const string SaveFailedCheckLog = "設定を保存できませんでした。";

    public const string ControllerWithDevice = "コントローラー: {0}";
    public const string TrackerWithDevice = "トラッカー: {0}";
    public const string Calibrated = "キャリブレーション済み";
    public const string SwitchFailed = "状態の切り替えに失敗しました。";

    public const string Unselected = "未選択";
    public const string Tracking = "トラッキング中";
    public const string Disconnected = "未接続";
    public const string WaitingForTracking = "トラッキング待機中";

    public const string AssignedLeft = "  · 左手に割り当て済み";
    public const string AssignedRight = "  · 右手に割り当て済み";
    public const string LeftRole = "  · 左手";
    public const string RightRole = "  · 右手";

    public const string PositionAxisX = "X";
    public const string PositionAxisY = "Y";
    public const string PositionAxisZ = "Z";

    public const string HandoffTimeout = "SteamVR の状態確認が {0:0} 秒でタイムアウトしました。\n";
}
