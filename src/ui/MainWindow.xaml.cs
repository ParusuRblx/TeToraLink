using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Color = Windows.UI.Color;
using Microsoft.UI.Xaml;
using WinRT.Interop;
using Microsoft.UI.Xaml.Controls;


namespace HandTrackerOverrideBridge;

public partial class MainWindow : Window
{
    private sealed record DeviceChoice(string Type, string Serial, string Model, string Role, string CurrentHand)
    {
        public string Label => Type == "C"
            ? $"{Model}  ({Serial})" + (Role == "left role" ? "  · 左" : Role == "right role" ? "  · 右" : "")
            : $"{Model}  ({Serial})" + (CurrentHand == "/user/hand/left" ? "  · 左手に割当済み" : CurrentHand == "/user/hand/right" ? "  · 右手に割当済み" : "");
    }

    private sealed record HelperResult(int ExitCode, string Output);
    private readonly ObservableCollection<DeviceChoice> _controllers = new();
    private readonly ObservableCollection<DeviceChoice> _trackers = new();
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _busy, _polling, _suppressSelection, _initialized;
    private bool _showDashboard;
    private bool _returnToDashboardAfterCalibration;
    private int _step;
    private string _leftController = "", _rightController = "", _leftTracker = "", _rightTracker = "";
    private string _leftTrackerState = "disconnected", _rightTrackerState = "disconnected";
    private string _leftControllerState = "disconnected", _rightControllerState = "disconnected";
    private PoseAdjustment _leftAdjustment = new(0, 0, 0, 1, 0, 0, 0), _rightAdjustment = new(0, 0, 0, 1, 0, 0, 0);
    private bool _leftCalibrated, _rightCalibrated, _overrideEnabled, _overrideError;

    public MainWindow()
    {
        Title = "Hand Tracker Override Bridge";
        ApplyDarkTitleBar();
        try { InitializeComponent(); }
        catch (Exception e)
        {
            try { File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.txt"), $"{e}\\nHRESULT=0x{e.HResult:X8}\\nINNER={e.InnerException}"); } catch { }
            throw;
        }
        ApplyDarkTitleBar();
        ControllerCombo.ItemsSource = _controllers;
        ControllerCombo.DisplayMemberPath = nameof(DeviceChoice.Label);
        ControllerCombo.SelectedValuePath = nameof(DeviceChoice.Serial);
        TrackerCombo.ItemsSource = _trackers;
        TrackerCombo.DisplayMemberPath = nameof(DeviceChoice.Label);
        TrackerCombo.SelectedValuePath = nameof(DeviceChoice.Serial);
        RootGrid.Loaded += MainWindow_Loaded;
        Closed += (_, _) => _pollTimer.Stop();
        _pollTimer.Tick += async (_, _) => await RefreshFromSteamVrAsync();
    }

    private void ApplyDarkTitleBar()
    {
        var windowId = Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this));
        var titleBar = AppWindow.GetFromWindowId(windowId).TitleBar;
        titleBar.BackgroundColor = Color.FromArgb(255, 32, 32, 32);
        titleBar.ForegroundColor = Colors.White;
        titleBar.InactiveBackgroundColor = Color.FromArgb(255, 32, 32, 32);
        titleBar.InactiveForegroundColor = Color.FromArgb(255, 197, 197, 197);
        titleBar.ButtonBackgroundColor = Color.FromArgb(255, 32, 32, 32);
        titleBar.ButtonForegroundColor = Colors.White;
        titleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 64, 64, 64);
        titleBar.ButtonPressedBackgroundColor = Color.FromArgb(255, 80, 80, 80);
    }
    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshFromSteamVrAsync();
        _showDashboard = _leftCalibrated && _rightCalibrated &&
            !string.IsNullOrWhiteSpace(_leftTracker) && !string.IsNullOrWhiteSpace(_rightTracker);
        UpdatePage();
        _pollTimer.Start();
    }

    private string CurrentController => _step is 0 or 1 or 2 ? _leftController : _rightController;
    private string CurrentTracker => _step is 0 or 1 or 2 ? _leftTracker : _rightTracker;
    private bool IsLeftStep => _step <= 2;

    private async Task<HelperResult> RunHelperAsync(params string[] arguments)
    {
        var executable = Path.Combine(AppContext.BaseDirectory, "bridge_setup.exe");
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            return new HelperResult(process.ExitCode, (await stdout) + (await stderr));
        }
        catch (Exception ex)
        {
            return new HelperResult(1, ex.Message);
        }
    }

    private async Task RefreshFromSteamVrAsync()
    {
        if (_busy || _polling || ControllerCombo.IsDropDownOpen || TrackerCombo.IsDropDownOpen) return;
        _polling = true;
        try
        {
            var snapshot = await RunHelperAsync("--ui-refresh");
            var allOutput = snapshot.Output;
            ApplyDeviceList(snapshot.Output, connected: snapshot.ExitCode == 0);
            var connected = snapshot.ExitCode == 0;
            ApplyStatus(snapshot.Output, connected);
            ConnectionText.Text = connected ? "SteamVR 接続中" : "SteamVR 未接続";
            if (!connected && !_initialized) LogText.Text = allOutput.Trim();
            UpdatePage();
        }
        finally { _polling = false; }
    }

    private void ApplyDeviceList(string output, bool connected)
    {
        var controllers = new List<DeviceChoice>();
        var trackers = new List<DeviceChoice>();
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = line.TrimEnd('\r').Split('\t');
            if (f.Length < 6 || (f[0] != "T" && f[0] != "C")) continue;
            var choice = new DeviceChoice(f[0], f[1], f[2], f[3], f[3]);
            if (f[0] == "C") controllers.Add(choice); else trackers.Add(choice);
            if (!_initialized && connected)
            {
                if (f[4] == "L") { if (f[0] == "C") _leftController = f[1]; else _leftTracker = f[1]; }
                if (f[5] == "R") { if (f[0] == "C") _rightController = f[1]; else _rightTracker = f[1]; }
            }
        }
        CurrentControllerList = controllers;
        CurrentTrackerList = trackers;
        _suppressSelection = true;
        ReplaceItems(_controllers, controllers);
        ReplaceItems(_trackers, trackers);
        if (string.IsNullOrEmpty(_leftController)) _leftController = controllers.FirstOrDefault(d => d.Role == "left role")?.Serial ?? "";
        if (string.IsNullOrEmpty(_rightController)) _rightController = controllers.FirstOrDefault(d => d.Role == "right role")?.Serial ?? "";
        ControllerCombo.SelectedValue = CurrentController;
        TrackerCombo.SelectedValue = CurrentTracker;
        _suppressSelection = false;
    }

    private static void ReplaceItems(ObservableCollection<DeviceChoice> target, IEnumerable<DeviceChoice> replacement)
    {
        target.Clear();
        foreach (var item in replacement) target.Add(item);
    }

    private void ApplyStatus(string output, bool connected)
    {
        var hasSideState = false;
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var f = line.TrimEnd('\r').Split('|');
            if (f.Length == 9 && f[0] == "ADJUSTMENT")
            {
                if (TryReadAdjustment(f, out var offset))
                {
                    if (f[1] == "left") _leftAdjustment = offset;
                    else if (f[1] == "right") _rightAdjustment = offset;
                }
                continue;
            }
            if (f.Length == 2 && f[0] == "OVERRIDES")
            {
                _overrideEnabled = f[1] == "enabled";
            }
            if (f.Length < 6 || (f[0] != "LEFT" && f[0] != "RIGHT")) continue;
            hasSideState = true;
            if (!_initialized && connected)
            {
                if (f[0] == "LEFT") { if (f[1].Length > 0) _leftTracker = f[1]; if (f[3].Length > 0) _leftController = f[3]; }
                if (f[0] == "RIGHT") { if (f[1].Length > 0) _rightTracker = f[1]; if (f[3].Length > 0) _rightController = f[3]; }
            }
            if (f[0] == "LEFT") _leftCalibrated = f[5] == "active" && f[1] == _leftTracker;
            if (f[0] == "RIGHT") _rightCalibrated = f[5] == "active" && f[1] == _rightTracker;
            if (f[0] == "LEFT") { _leftTrackerState = f[2]; _leftControllerState = f[4]; }
            if (f[0] == "RIGHT") { _rightTrackerState = f[2]; _rightControllerState = f[4]; }
        }
        if (connected && hasSideState) _initialized = true;
    }

    private static bool TryReadAdjustment(string[] fields, out PoseAdjustment offset)
    {
        var values = new double[7];
        for (var i = 0; i < values.Length; i++)
            if (!double.TryParse(fields[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) || !double.IsFinite(values[i]))
            { offset = new PoseAdjustment(0, 0, 0, 1, 0, 0, 0); return false; }
        offset = new PoseAdjustment(values[0], values[1], values[2], values[3], values[4], values[5], values[6]);
        return true;
    }

    private void ControllerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection || ControllerCombo.SelectedValue is not string serial) return;
        if (IsLeftStep) { _leftController = serial; _leftCalibrated = false; }
        else { _rightController = serial; _rightCalibrated = false; }
        UpdatePage();
    }

    private void TrackerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection || TrackerCombo.SelectedValue is not string serial) return;
        if (IsLeftStep) { _leftTracker = serial; _leftCalibrated = false; }
        else { _rightTracker = serial; _rightCalibrated = false; }
        DetectionStatus.Text = "選択中: " + (_trackers.FirstOrDefault(d => d.Serial == serial)?.Label ?? serial);
        UpdatePage();
    }

    private async void DetectButton_Click(object sender, RoutedEventArgs e)
    {
        var sideController = CurrentController;
        if (string.IsNullOrWhiteSpace(sideController)) return;
        SetBusy(true);
        DetectionStatus.Text = "検知中です。トラッカーを振ってください…";
        var excludedTracker = IsLeftStep ? _rightTracker : _leftTracker;
        var result = await RunHelperAsync("--detect-tracker", sideController, excludedTracker);
        SetBusy(false);
        LogText.Text = result.Output;
        var marker = result.Output.IndexOf("AUTO_DETECT|", StringComparison.Ordinal);
        if (result.ExitCode == 0 && marker >= 0)
        {
            var fields = result.Output[marker..].Split('|');
            if (fields.Length > 1)
            {
                var serial = fields[1].Trim();
                if (IsLeftStep) { _leftTracker = serial; _leftCalibrated = false; }
                else { _rightTracker = serial; _rightCalibrated = false; }
                _suppressSelection = true;
                TrackerCombo.SelectedValue = serial;
                _suppressSelection = false;
                DetectionStatus.Text = "検出しました: " + (_trackers.FirstOrDefault(d => d.Serial == serial)?.Label ?? serial);
            }
        }
        else
        {
            DetectionStatus.Text = "検知できませんでした。トラッカーを振るか、一覧から選択してください。";
        }
        UpdatePage();
    }

    private async void CalibrateButton_Click(object sender, RoutedEventArgs e)
    {
        await CalibrateSideAsync(IsLeftStep ? "left" : "right");
    }

    private async Task CalibrateSideAsync(string side)
    {
        SetBusy(true);
        CalibrationStatus.Text = "キャリブレーション中…";
        var result = await RunHelperAsync("--calibrate-" + side);
        SetBusy(false);
        LogText.Text = result.Output;
        if (result.ExitCode == 0)
        {
            if (IsLeftStep) _leftCalibrated = true; else _rightCalibrated = true;
            CalibrationStatus.Text = CalibrationSummary(result.Output);
            DashboardMessage.Text = CalibrationStatus.Text;
        }
        else
        {
            CalibrationStatus.Text = "キャリブレーションできませんでした。ログで原因を確認してください。";
            DashboardMessage.Text = CalibrationStatus.Text;
        }
        await RefreshFromSteamVrAsync();
        UpdatePage();
        if (result.ExitCode == 0) CalibrationStatus.Text = CalibrationSummary(result.Output);
        else CalibrationStatus.Text = "キャリブレーションできませんでした。ログで原因を確認してください。";
    }

    private static string CalibrationSummary(string output)
    {
        var match = Regex.Match(output,
            @"change from prior baseline: ([^,]+), ([^,]+), ([^ ]+) m; rotation change from prior baseline: ([^ ]+) deg");
        if (!match.Success) return "キャリブレーション完了。結果をログで確認してください。";
        var xyz = new double[4];
        for (var i = 0; i < xyz.Length; i++)
            if (!double.TryParse(match.Groups[i + 1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out xyz[i]))
                return "キャリブレーション完了。結果をログで確認してください。";
        var positionChangeCm = Math.Sqrt(xyz[0] * xyz[0] + xyz[1] * xyz[1] + xyz[2] * xyz[2]) * 100.0;
        return $"キャリブレーション完了。基準位置の変化 {positionChangeCm:0.00} cm、回転の変化 {xyz[3]:0.00}°。結果を確認して「次へ」へ進んでください。";
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 6) { _showDashboard = true; UpdatePage(); return; }
        if (_returnToDashboardAfterCalibration && _step is 2 or 5)
        {
            _returnToDashboardAfterCalibration = false;
            _showDashboard = true;
            UpdatePage();
            return;
        }
        if (_step is 0 or 3)
        {
            if (string.IsNullOrWhiteSpace(CurrentController)) return;
            _step++;
            UpdatePage();
            return;
        }
        if (_step is 1 or 4)
        {
            if (string.IsNullOrWhiteSpace(CurrentTracker)) return;
            if (_step == 1) await SaveSourcesAsync(_leftTracker, _rightTracker, _leftController, _rightController, true);
            else await SaveSourcesAsync(_leftTracker, _rightTracker, _leftController, _rightController, false);
            return;
        }
        if (_step is 2 or 5)
        {
            if (!(IsLeftStep ? _leftCalibrated : _rightCalibrated)) return;
            _step++;
            UpdatePage();
        }
    }

    private async Task SaveSourcesAsync(string leftTracker, string rightTracker, string leftController, string rightController, bool leftSide)
    {
        SetBusy(true);
        var result = await RunHelperAsync("--set-sources", leftTracker, rightTracker, leftController, rightController);
        SetBusy(false);
        LogText.Text = result.Output;
        if (result.ExitCode == 0) _step = leftSide ? 2 : 5;
        else DetectionStatus.Text = "選択を保存できませんでした。ログを確認してください。";
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _step <= 0) return;
        if (_returnToDashboardAfterCalibration && _step is 2 or 5)
        {
            _returnToDashboardAfterCalibration = false;
            _showDashboard = true;
            UpdatePage();
            return;
        }
        _step--;
        UpdatePage();
    }

    private async void OverrideButton_Click(object sender, RoutedEventArgs e) =>
        await RunOverrideActionAsync(_overrideEnabled ? "--restore-overrides" : "--enable-overrides");

    private async Task RunOverrideActionAsync(string command)
    {
        SetBusy(true);
        var result = await RunHelperAsync(command);
        SetBusy(false);
        LogText.Text = result.Output;
        _overrideError = result.ExitCode != 0;
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        DetectButton.IsEnabled = CalibrateButton.IsEnabled = ControllerCombo.IsEnabled = TrackerCombo.IsEnabled = !busy;
        OverrideButton.IsEnabled = !busy;
        DashboardOverrideButton.IsEnabled = !busy;
        LeftRecalibrateButton.IsEnabled = LeftOffsetButton.IsEnabled = RightRecalibrateButton.IsEnabled = RightOffsetButton.IsEnabled = !busy;
        DashboardSetupButton.IsEnabled = DashboardCloseButton.IsEnabled = !busy;
        NextButton.IsEnabled = BackButton.IsEnabled = !busy;
    }

    private void DashboardSetupButton_Click(object sender, RoutedEventArgs e)
    {
        _returnToDashboardAfterCalibration = false;
        _showDashboard = false;
        _step = 0;
        UpdatePage();
    }

    private void DashboardCloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void LogToggle_Click(object sender, RoutedEventArgs e)
    {
        var show = LogText.Visibility != Visibility.Visible;
        LogText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        LogToggle.Content = show ? "ログを隠す" : "ログを表示";
    }

    private void LeftRecalibrateButton_Click(object sender, RoutedEventArgs e) => OpenCalibrationStep("left");
    private void RightRecalibrateButton_Click(object sender, RoutedEventArgs e) => OpenCalibrationStep("right");

    private void OpenCalibrationStep(string side)
    {
        _returnToDashboardAfterCalibration = true;
        _showDashboard = false;
        _step = side == "left" ? 2 : 5;
        UpdatePage();
    }

    private async void LeftOffsetButton_Click(object sender, RoutedEventArgs e) => await EditOffsetAsync("left");
    private async void RightOffsetButton_Click(object sender, RoutedEventArgs e) => await EditOffsetAsync("right");

    private async Task EditOffsetAsync(string side)
    {
        var editor = new OffsetEditorWindow(side, side == "left" ? _leftAdjustment : _rightAdjustment) { XamlRoot = RootGrid.XamlRoot };
        await editor.ShowAsync();
        if (editor.Result is not { } offset) return;
        var args = new[] { "--set-adjustment", side,
            offset.X.ToString("R", CultureInfo.InvariantCulture), offset.Y.ToString("R", CultureInfo.InvariantCulture), offset.Z.ToString("R", CultureInfo.InvariantCulture),
            offset.Qw.ToString("R", CultureInfo.InvariantCulture), offset.Qx.ToString("R", CultureInfo.InvariantCulture),
            offset.Qy.ToString("R", CultureInfo.InvariantCulture), offset.Qz.ToString("R", CultureInfo.InvariantCulture) };
        SetBusy(true);
        var result = await RunHelperAsync(args);
        SetBusy(false);
        LogText.Text = result.Output;
        DashboardMessage.Text = result.ExitCode == 0 ? $"{(side == "left" ? "左手" : "右手")}の追加補正を保存しました。" : "保存できませんでした。ログを確認してください。";
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private async void DashboardOverrideButton_Click(object sender, RoutedEventArgs e) =>
        await RunOverrideActionAsync(_overrideEnabled ? "--restore-overrides" : "--enable-overrides");

    private void UpdatePage()
    {
        DashboardPage.Visibility = _showDashboard ? Visibility.Visible : Visibility.Collapsed;
        ProgressArea.Visibility = _showDashboard ? Visibility.Collapsed : Visibility.Visible;
        NavigationArea.Visibility = _showDashboard ? Visibility.Collapsed : Visibility.Visible;
        ControllerPage.Visibility = !_showDashboard && _step is 0 or 3 ? Visibility.Visible : Visibility.Collapsed;
        TrackerPage.Visibility = !_showDashboard && _step is 1 or 4 ? Visibility.Visible : Visibility.Collapsed;
        CalibrationPage.Visibility = !_showDashboard && _step is 2 or 5 ? Visibility.Visible : Visibility.Collapsed;
        FinalPage.Visibility = !_showDashboard && _step == 6 ? Visibility.Visible : Visibility.Collapsed;
        StepCounter.Text = $"ステップ {_step + 1} / 7";
        StepProgress.Value = _step + 1;
        ControllerTitle.Text = IsLeftStep ? "左手のコントローラー" : "右手のコントローラー";
        TrackerTitle.Text = IsLeftStep ? "左手のトラッカー" : "右手のトラッカー";
        var controllerChoice = CurrentControllerList.FirstOrDefault(d => d.Serial == CurrentController);
        DetectionController.Text = "コントローラー　" + (controllerChoice?.Label ?? CurrentController);
        if (_step is 1 or 4 && (IsLeftStep ? _leftTracker : _rightTracker).Length == 0)
            DetectionStatus.Text = "検知中はトラッカーを振ってください。";
        else if (_step is 1 or 4 && !string.IsNullOrEmpty(CurrentTracker))
            DetectionStatus.Text = "選択中: " + (CurrentTrackerList.FirstOrDefault(d => d.Serial == CurrentTracker)?.Label ?? CurrentTracker);
        CalibrationTitle.Text = IsLeftStep ? "左手のキャリブレーション" : "右手のキャリブレーション";
        CalibrationTracker.Text = "トラッカー　" + (IsLeftStep ? _leftTracker : _rightTracker);
        CalibrationController.Text = "コントローラー　" + (IsLeftStep ? _leftController : _rightController);
        var calibrated = IsLeftStep ? _leftCalibrated : _rightCalibrated;
        CalibrationStatus.Text = calibrated ? "キャリブレーション済み" : "未実施";
        var usedControllers = IsLeftStep ? _rightController : _leftController;
        _suppressSelection = true;
        _controllers.Clear();
        foreach (var d in CurrentControllerList.Where(d => d.Serial != usedControllers)) _controllers.Add(d);
        _trackers.Clear();
        var usedTracker = IsLeftStep ? _rightTracker : _leftTracker;
        foreach (var d in CurrentTrackerList.Where(d => d.Serial != usedTracker)) _trackers.Add(d);
        ControllerCombo.SelectedValue = CurrentController;
        TrackerCombo.SelectedValue = CurrentTracker;
        _suppressSelection = false;
        BackButton.Visibility = _step == 0 ? Visibility.Collapsed : Visibility.Visible;
        NextButton.Content = _returnToDashboardAfterCalibration && _step is 2 or 5
            ? "ダッシュボードへ戻る" : _step == 6 ? "ダッシュボードへ" : "次へ";
        NextButton.Visibility = Visibility.Visible;
        NextButton.IsEnabled = !_busy && (_step == 6 || ((_step is 0 or 3) ? !string.IsNullOrEmpty(CurrentController)
            : (_step is 1 or 4) ? !string.IsNullOrEmpty(CurrentTracker)
            : (_step is 2 or 5) && calibrated));
        DetectButton.IsEnabled = !_busy && !string.IsNullOrEmpty(CurrentController);
        CalibrateButton.IsEnabled = !_busy && !string.IsNullOrEmpty(CurrentTracker) && !string.IsNullOrEmpty(CurrentController);
        FinalLeft.Text = "左手　" + _leftTracker;
        FinalRight.Text = "右手　" + _rightTracker;
        OverrideButton.Content = _overrideEnabled ? "上書きを解除" : "上書きを有効にする";
        DashboardOverrideButton.Content = OverrideButton.Content;
        DashboardLeftTracker.Text = "トラッカー　" + DashboardDeviceLabel("T", _leftTracker) + " · " + StateLabel(_leftTrackerState);
        DashboardLeftController.Text = "コントローラー　" + DashboardDeviceLabel("C", _leftController) + " · " + StateLabel(_leftControllerState);
        DashboardLeftCalibration.Text = _leftCalibrated ? "キャリブレーション済み" : "未実施";
        DashboardRightTracker.Text = "トラッカー　" + DashboardDeviceLabel("T", _rightTracker) + " · " + StateLabel(_rightTrackerState);
        DashboardRightController.Text = "コントローラー　" + DashboardDeviceLabel("C", _rightController) + " · " + StateLabel(_rightControllerState);
        DashboardRightCalibration.Text = _rightCalibrated ? "キャリブレーション済み" : "未実施";
        LeftRecalibrateButton.IsEnabled = !_busy && !string.IsNullOrWhiteSpace(_leftTracker) && !string.IsNullOrWhiteSpace(_leftController);
        RightRecalibrateButton.IsEnabled = !_busy && !string.IsNullOrWhiteSpace(_rightTracker) && !string.IsNullOrWhiteSpace(_rightController);
        LeftOffsetButton.IsEnabled = !_busy && _leftCalibrated;
        RightOffsetButton.IsEnabled = !_busy && _rightCalibrated;
        FinalInstruction.Text = _overrideError
            ? "切替できませんでした。ログを開いて内容を確認してください。"
            : "トラッカーの姿勢を、左右の手に上書きします。";
    }

    private string DashboardDeviceLabel(string type, string serial)
    {
        if (string.IsNullOrWhiteSpace(serial)) return "未選択";
        var device = (type == "T" ? CurrentTrackerList : CurrentControllerList).FirstOrDefault(d => d.Serial == serial);
        return device is null ? serial : $"{device.Model} ({serial})";
    }

    private static string StateLabel(string state) => state switch
    {
        "tracking" => "追跡中", "disconnected" => "未接続", "pose_invalid" => "追跡待ち", _ => state
    };

    private List<DeviceChoice> CurrentControllerList { get; set; } = new();
    private List<DeviceChoice> CurrentTrackerList { get; set; } = new();
}
