namespace HandTrackerOverrideBridge;

internal static class LogTextEnglish
{
    public const string FindAutomatically = "Auto-detect tracker";
    public static string Hand(bool left) => left ? "Left hand" : "Right hand";
    public static string Error(Exception ex) => $"{ex.GetType().Name} (HRESULT 0x{ex.HResult:X8})";
    public const string AppStarted = "App started";
    public const string AppStartedDetails = "Monitoring the SteamVR connection.";
    public const string AppClosed = "App closed";
    public const string Success = "Success";
    public const string Failure = "Failed";
    public const string SteamVrConnected = "Connected to SteamVR";
    public const string SteamVrDisconnected = "Disconnected from SteamVR";
    public const string ControllerSelected = "{0}: Controller selected";
    public const string TrackerSelected = "{0}: Tracker selected";
    public const string CalibrationStarted = "Starting calibration for {0}";
    public const string CalibrationFinished = "{0}: Calibration";
    public const string SaveDeviceSelection = "Save device selection";
    public const string OverrideEnabled = "Override enabled";
    public const string OverrideDisabled = "Override disabled";
    public const string SetupStarted = "Setup started";
    public const string ReportCreated = "Create diagnostic report";
    public const string ReportSaved = "Save diagnostic report";
    public const string ReportSaveFailed = "Failed to save diagnostic report";
    public const string OffsetSaved = "{0}: Save offset";
    public const string HandoffTimeout = "SteamVR status check timed out after {0:0} seconds.\n";
}
