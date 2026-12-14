using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Color = Windows.UI.Color;
using Microsoft.UI.Xaml;
using WinRT.Interop;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Windows.Storage.Pickers;


namespace HandTrackerOverrideBridge;

public partial class MainWindow : Window
{
    private sealed record DeviceChoice(string Type, string Serial, string Model, string Role, string CurrentHand)
    {
        public string Label => Type == "C"
            ? $"{Model}  ({Serial})" + (Role == "left role" ? UiText.LeftRole : Role == "right role" ? UiText.RightRole : "")
            : $"{Model}  ({Serial})" + (CurrentHand == "/user/hand/left" ? UiText.AssignedLeft : CurrentHand == "/user/hand/right" ? UiText.AssignedRight : "");
    }

    private sealed record HelperResult(int ExitCode, string Output);
    private readonly ObservableCollection<DeviceChoice> _controllers = new();
    private readonly ObservableCollection<DeviceChoice> _trackers = new();
    private readonly StringBuilder _sessionLog = new();
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _busy, _polling, _suppressSelection, _initialized;
    private bool _steamVrConnected, _connectionStateKnown;
    private bool _showDashboard;
    private bool _setupReentry;
    private bool _stepProgressInitialized;
    private int _step;
    private float _stepProgressTarget;
    private string _leftController = "", _rightController = "", _leftTracker = "", _rightTracker = "";
    private string _leftTrackerState = "disconnected", _rightTrackerState = "disconnected";
    private string _leftControllerState = "disconnected", _rightControllerState = "disconnected";
    private PoseAdjustment _leftAdjustment = new(0, 0, 0, 1, 0, 0, 0), _rightAdjustment = new(0, 0, 0, 1, 0, 0, 0);
    private bool _leftCalibrated, _rightCalibrated, _overrideEnabled, _overrideError;

    public MainWindow()
    {
        Title = UiText.WindowTitle;
        ApplyDarkTitleBar();
        try { InitializeComponent(); }
        catch (Exception e)
        {
            try { File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.txt"), $"{e}\\nHRESULT=0x{e.HResult:X8}\\nINNER={e.InnerException}"); } catch { }
            throw;
        }
        ApplyDarkTitleBar();
        AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(this)))
            .SetIcon(Path.Combine(AppContext.BaseDirectory, "TeToraLink.ico"));
        ControllerCombo.ItemsSource = _controllers;
        ControllerCombo.DisplayMemberPath = nameof(DeviceChoice.Label);
        ControllerCombo.SelectedValuePath = nameof(DeviceChoice.Serial);
        TrackerCombo.ItemsSource = _trackers;
        TrackerCombo.DisplayMemberPath = nameof(DeviceChoice.Label);
        TrackerCombo.SelectedValuePath = nameof(DeviceChoice.Serial);
        RootGrid.Loaded += MainWindow_Loaded;
        StepProgressTrack.Loaded += (_, _) => SetStepProgress(animate: false);
        AppendLog(LogTextEnglish.AppStarted, LogTextEnglish.AppStartedDetails);
        Closed += (_, _) => { AppendLog(LogTextEnglish.AppClosed); _pollTimer.Stop(); };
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
        UpdatePage();
        _pollTimer.Start();
    }

    private string CurrentController => _step is 0 or 1 or 2 ? _leftController : _rightController;
    private string CurrentTracker => _step is 0 or 1 or 2 ? _leftTracker : _rightTracker;
    private bool IsLeftStep => _step <= 2;

    private static bool SteamVrRunning()
    {
        using var app = Process.GetCurrentProcess();
        var servers = Process.GetProcessesByName("vrserver");
        try
        {
            foreach (var server in servers)
            {
                try { if (server.SessionId == app.SessionId && !server.HasExited) return true; }
                catch (InvalidOperationException) { } // Exited during enumeration.
                catch (System.ComponentModel.Win32Exception) { }
            }
            return false;
        }
        finally { foreach (var server in servers) server.Dispose(); }
    }

    private Task<HelperResult> RunHelperAsync(params string[] arguments) =>
        SteamVrRunning() ? RunHelperAsync(null, arguments)
                         : Task.FromResult(new HelperResult(2, "SteamVR is not running."));

    private async Task<HelperResult> RunHelperAsync(TimeSpan? timeout, params string[] arguments)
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
            var waitTask = process.WaitForExitAsync();
            if (timeout is { } limit && await Task.WhenAny(waitTask, Task.Delay(limit)) != waitTask)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                await waitTask;
                return new HelperResult(1, string.Format(LogTextEnglish.HandoffTimeout, limit.TotalSeconds) + (await stdout) + (await stderr));
            }
            await waitTask;
            return new HelperResult(process.ExitCode, (await stdout) + (await stderr));
        }
        catch (Exception ex)
        {
            return new HelperResult(1, LogTextEnglish.Error(ex));
        }
    }

    private void AppendLog(string title, string? details = null)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        _sessionLog.Append('[').Append(timestamp).Append("] ").AppendLine(title);
        if (!string.IsNullOrWhiteSpace(details))
        {
            foreach (var line in details.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                _sessionLog.Append('[').Append(timestamp).Append("] ").AppendLine(line.TrimEnd('\r'));
        }
        LogText.Text = _sessionLog.ToString();
    }

    private void AppendHelperResult(string title, HelperResult result) =>
        AppendLog($"{title} ({(result.ExitCode == 0 ? LogTextEnglish.Success : LogTextEnglish.Failure)})",
            result.ExitCode == 0 ? null : result.Output);

    private void LoadOfflineDashboard()
    {
        try
        {
            var saved = SavedSteamVrSettings.Load();
            if (saved is null) return;
            (_leftTracker, _leftController, _leftCalibrated, _leftAdjustment) = saved.Left;
            (_rightTracker, _rightController, _rightCalibrated, _rightAdjustment) = saved.Right;
            _overrideEnabled = saved.OverrideEnabled;
            _showDashboard = _leftCalibrated && _rightCalibrated;
            // Leave _initialized false so the first live snapshot supersedes these values.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            System.Text.Json.JsonException or InvalidOperationException or System.Security.SecurityException)
        {
            AppendLog("Could not load saved SteamVR settings", LogTextEnglish.Error(ex));
        }
    }

    private async Task RefreshFromSteamVrAsync()
    {
        if (_busy || _polling || ControllerCombo.IsDropDownOpen || TrackerCombo.IsDropDownOpen) return;
        _polling = true;
        try
        {
            var running = SteamVrRunning();
            if (!running && _connectionStateKnown && !_steamVrConnected) return;
            var snapshot = running
                ? await RunHelperAsync(TimeSpan.FromSeconds(5), "--ui-refresh")
                : new HelperResult(2, "");
            var lines = snapshot.Output.Split('\n');
            var connected = snapshot.ExitCode == 0 &&
                lines.Any(line => line.StartsWith("LEFT|", StringComparison.Ordinal) && line.Split('|').Length == 6) &&
                lines.Any(line => line.StartsWith("RIGHT|", StringComparison.Ordinal) && line.Split('|').Length == 6) &&
                SteamVrRunning();
            var firstConnection = !_initialized && connected;
            if (!connected && !_connectionStateKnown) LoadOfflineDashboard();
            if (firstConnection)
                _leftTracker = _rightTracker = _leftController = _rightController = "";
            ApplyDeviceList(connected ? snapshot.Output : "", connected);
            if (connected) ApplyStatus(snapshot.Output, true);
            if (firstConnection && !_setupReentry)
                _showDashboard = _leftCalibrated && _rightCalibrated &&
                    !string.IsNullOrWhiteSpace(_leftTracker) && !string.IsNullOrWhiteSpace(_rightTracker);
            if (!connected)
                _leftTrackerState = _rightTrackerState = _leftControllerState = _rightControllerState = "disconnected";
            if (!_connectionStateKnown || connected != _steamVrConnected)
            {
                AppendLog(connected ? LogTextEnglish.SteamVrConnected : LogTextEnglish.SteamVrDisconnected, connected ? null : snapshot.Output);
                _steamVrConnected = connected;
                _connectionStateKnown = true;
            }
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
        AppendLog(string.Format(LogTextEnglish.ControllerSelected, LogTextEnglish.Hand(IsLeftStep)), serial);
        UpdatePage();
    }

    private void TrackerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection || TrackerCombo.SelectedValue is not string serial) return;
        if (IsLeftStep) { _leftTracker = serial; _leftCalibrated = false; }
        else { _rightTracker = serial; _rightCalibrated = false; }
        AppendLog(string.Format(LogTextEnglish.TrackerSelected, LogTextEnglish.Hand(IsLeftStep)), serial);
        DetectionStatus.Text = string.Format(UiText.Selected, _trackers.FirstOrDefault(d => d.Serial == serial)?.Label ?? serial);
        UpdatePage();
    }

    private async void DetectButton_Click(object sender, RoutedEventArgs e)
    {
        var sideController = CurrentController;
        if (string.IsNullOrWhiteSpace(sideController)) return;
        SetBusy(true);
        DetectionStatus.Text = UiText.DetectingTracker;
        var excludedTracker = IsLeftStep ? _rightTracker : _leftTracker;
        var result = await RunHelperAsync("--detect-tracker", sideController, excludedTracker);
        SetBusy(false);
        AppendHelperResult(LogTextEnglish.FindAutomatically, result);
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
                DetectionStatus.Text = string.Format(UiText.TrackerDetected, _trackers.FirstOrDefault(d => d.Serial == serial)?.Label ?? serial);
            }
        }
        else
        {
            DetectionStatus.Text = UiText.TrackerNotDetected;
        }
        UpdatePage();
    }

    private async void CalibrateButton_Click(object sender, RoutedEventArgs e)
    {
        await CalibrateSideAsync(IsLeftStep ? "left" : "right");
    }

    private async Task CalibrateSideAsync(string side)
    {
        var onDashboard = _showDashboard;
        var sideName = side == "left" ? UiText.LeftHand : UiText.RightHand;
        AppendLog(string.Format(LogTextEnglish.CalibrationStarted, LogTextEnglish.Hand(side == "left")));
        SetBusy(true);
        SetCalibrationMessage(onDashboard, string.Format(UiText.Calibrating, sideName));
        UpdatePage();
        var result = await RunHelperAsync("--calibrate-" + side);
        SetBusy(false);
        AppendHelperResult(string.Format(LogTextEnglish.CalibrationFinished, LogTextEnglish.Hand(side == "left")), result);
        var failureMessage = result.Output.Contains("did not provide valid tracker and controller poses", StringComparison.Ordinal) ||
                             result.Output.Contains("independent controller tracking did not resume", StringComparison.Ordinal)
            ? UiText.TrackingDidNotResume
            : UiText.CalibrationFailed;
        if (result.ExitCode == 0)
        {
            if (side == "left") _leftCalibrated = true; else _rightCalibrated = true;
            SetCalibrationMessage(onDashboard, UiText.CalibrationCompleteSummary);
        }
        else
        {
            SetCalibrationMessage(onDashboard, failureMessage);
        }
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private void SetCalibrationMessage(bool onDashboard, string message)
    {
        if (onDashboard) DashboardMessage.Text = message;
        else CalibrationStatus.Text = message;
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 6) { _showDashboard = true; UpdatePage(); return; }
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
            await SaveSourcesAsync(_leftTracker, _rightTracker, _leftController, _rightController, _step == 1);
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
        AppendHelperResult(LogTextEnglish.SaveDeviceSelection, result);
        if (result.ExitCode == 0) _step = leftSide ? 2 : 5;
        else DetectionStatus.Text = UiText.DeviceSelectionSaveFailed;
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _step <= 0) return;
        _step--;
        UpdatePage();
    }

    private void SetStepProgress(bool animate = true)
    {
        var target = (_step + 1) / 7f;
        var visual = ElementCompositionPreview.GetElementVisual(StepProgressFill);
        visual.CenterPoint = Vector3.Zero;

        if (!animate || !_stepProgressInitialized)
        {
            visual.StopAnimation(nameof(visual.Scale));
            _stepProgressTarget = target;
            visual.Scale = new Vector3(target, 1f, 1f);
            _stepProgressInitialized = true;
            return;
        }

        if (Math.Abs(target - _stepProgressTarget) < 0.0001f) return;

        // Animate the rendered scale on the composition thread. A DispatcherTimer
        // updates at most once per UI frame and can look uneven under load.
        var current = visual.Scale.X;
        visual.StopAnimation(nameof(visual.Scale));
        _stepProgressTarget = target;
        var animation = visual.Compositor.CreateVector3KeyFrameAnimation();
        animation.Duration = TimeSpan.FromMilliseconds(240);
        animation.InsertKeyFrame(0f, new Vector3(current, 1f, 1f));
        animation.InsertKeyFrame(1f, new Vector3(target, 1f, 1f),
            visual.Compositor.CreateCubicBezierEasingFunction(new Vector2(0.25f, 0.1f), new Vector2(0.25f, 1f)));
        visual.StartAnimation(nameof(visual.Scale), animation);
    }

    private async void OverrideButton_Click(object sender, RoutedEventArgs e) =>
        await RunOverrideActionAsync(_overrideEnabled ? "--restore-overrides" : "--enable-overrides");

    private async Task RunOverrideActionAsync(string command)
    {
        SetBusy(true);
        var result = await RunHelperAsync(command);
        AppendHelperResult(command == "--enable-overrides" ? LogTextEnglish.OverrideEnabled : LogTextEnglish.OverrideDisabled, result);
        _overrideError = result.ExitCode != 0;
        try
        {
            if (!_overrideError && _showRestartPrompt) await ShowRestartPromptAsync();
        }
        finally { SetBusy(false); }
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        SettingsButton.IsEnabled = !busy;
        DetectButton.IsEnabled = CalibrateButton.IsEnabled = ControllerCombo.IsEnabled = TrackerCombo.IsEnabled = !busy;
        OverrideButton.IsEnabled = !busy && _steamVrConnected;
        DashboardOverrideButton.IsEnabled = !busy;
        LeftRecalibrateButton.IsEnabled = LeftOffsetButton.IsEnabled = RightRecalibrateButton.IsEnabled = RightOffsetButton.IsEnabled = !busy;
        DashboardSetupButton.IsEnabled = DashboardCloseButton.IsEnabled = !busy;
        DashboardReturnButton.IsEnabled = NextButton.IsEnabled = BackButton.IsEnabled = !busy;
    }

    private void DashboardSetupButton_Click(object sender, RoutedEventArgs e)
    {
        AppendLog(LogTextEnglish.SetupStarted);
        _setupReentry = true;
        _showDashboard = false;
        _step = 0;
        UpdatePage();
    }

    private void DashboardCloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void DashboardReturnButton_Click(object sender, RoutedEventArgs e)
    {
        _showDashboard = true;
        UpdatePage();
    }

    private void LogToggle_Click(object sender, RoutedEventArgs e)
    {
        var show = LogText.Visibility != Visibility.Visible;
        LogText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        LogToggle.Content = show ? UiText.HideLog : UiText.ShowLog;
    }

    private bool _showRestartPrompt = AppSettings.LoadRestartPrompt();

    private string _savedLanguage = UiText.Language;

    private async Task SaveSettingsAsync(bool enabled, string language)
    {
        if (enabled == _showRestartPrompt && language == _savedLanguage) return;
        try
        {
            AppSettings.Save(enabled, language);
            _showRestartPrompt = enabled;
            _savedLanguage = language;
        }
        catch (Exception ex)
        {
            ApplyLanguage(_savedLanguage);
            await new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot, Title = UiText.SettingsError,
                Content = ex.Message, CloseButtonText = UiText.Close
            }.ShowAsync();
            return;
        }
    }

    private void ApplyLanguage(string language)
    {
        if (language == UiText.Language) return;
        UiText.Language = language;
        Title = UiText.WindowTitle;
        Bindings.Update();
        LogToggle.Content = LogText.Visibility == Visibility.Visible ? UiText.HideLog : UiText.ShowLog;
        DashboardMessage.Text = "";
        UpdatePage();
    }

    private async Task ShowRestartPromptAsync()
    {
        var hide = new CheckBox { Content = UiText.HideRestart };
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = UiText.RestartMessage, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(hide);
        await new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = UiText.RestartTitle,
            Content = panel, CloseButtonText = UiText.Close
        }.ShowAsync();
        await SaveSettingsAsync(hide.IsChecked != true, UiText.Language);
    }

    private async void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        string[] codes = { "system", "ja", "en" };
        var system = new ComboBoxItem { Content = UiText.SystemDefault };
        var language = new ComboBox
        {
            Header = UiText.LanguageLabel,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Items = { system, new ComboBoxItem { Content = "日本語" }, new ComboBoxItem { Content = "English" } },
            SelectedIndex = Array.IndexOf(codes, UiText.Language)
        };
        var hide = new CheckBox
        {
            IsChecked = !_showRestartPrompt,
            Content = new TextBlock { Text = UiText.SuppressRestart, TextWrapping = TextWrapping.Wrap }
        };
        var panel = new StackPanel { Spacing = 16 };
        panel.Children.Add(language);
        panel.Children.Add(hide);
        var version = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(GetType().Assembly)?.InformationalVersion.Split('+')[0];
        panel.Children.Add(new TextBlock { Text = $"TeToraLink v{version}" });
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = UiText.Settings, Content = panel,
            PrimaryButtonText = UiText.SaveDiagnosticReport, CloseButtonText = UiText.Close
        };
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedIndex < 0) return;
            ApplyLanguage(codes[language.SelectedIndex]);
            system.Content = UiText.SystemDefault;
            language.Header = UiText.LanguageLabel;
            ((TextBlock)hide.Content).Text = UiText.SuppressRestart;
            dialog.Title = UiText.Settings;
            dialog.PrimaryButtonText = UiText.SaveDiagnosticReport;
            dialog.CloseButtonText = UiText.Close;
        };
        var choice = await dialog.ShowAsync();
        await SaveSettingsAsync(hide.IsChecked != true, UiText.Language);
        if (choice == ContentDialogResult.Primary) await SaveDiagnosticReportAsync();
    }

    private async Task SaveDiagnosticReportAsync()
    {
        var consent = new ContentDialog
        {
            Title = UiText.DiagnosticReportQuestion,
            Content = UiText.DiagnosticReportPrivacy,
            PrimaryButtonText = UiText.ChooseSaveLocation,
            CloseButtonText = UiText.Cancel,
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = RootGrid.XamlRoot
        };
        if (await consent.ShowAsync() != ContentDialogResult.Primary) return;

        var picker = new FileSavePicker
        {
            SuggestedFileName = $"TeToraLink-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}",
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeChoices.Add("ZIP archive", new List<string> { ".zip" });
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        var destination = await picker.PickSaveFileAsync();
        if (destination is null) return;

        SetBusy(true);
        try
        {
            AppendLog(LogTextEnglish.ReportCreated);
            var history = _sessionLog.ToString();
            var appVersion = GetType().Assembly.GetName().Version;
            await Task.Run(() => DiagnosticReportWriter.CreateArchive(destination.Path, history, appVersion));
            AppendLog(LogTextEnglish.ReportSaved, destination.Path);
            await new ContentDialog
            {
                Title = UiText.ReportSavedTitle,
                Content = UiText.ReportSavedMessage,
                CloseButtonText = UiText.Close,
                XamlRoot = RootGrid.XamlRoot
            }.ShowAsync();
        }
        catch (Exception ex)
        {
            AppendLog(LogTextEnglish.ReportSaveFailed, LogTextEnglish.Error(ex));
            await new ContentDialog
            {
                Title = UiText.ReportSaveFailedTitle,
                Content = string.Format(UiText.ReportSaveFailedMessage, ex.Message),
                CloseButtonText = UiText.Close,
                XamlRoot = RootGrid.XamlRoot
            }.ShowAsync();
        }
        finally { SetBusy(false); UpdatePage(); }
    }

    private async void LeftRecalibrateButton_Click(object sender, RoutedEventArgs e) => await CalibrateSideAsync("left");
    private async void RightRecalibrateButton_Click(object sender, RoutedEventArgs e) => await CalibrateSideAsync("right");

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
        var sideName = side == "left" ? UiText.LeftHand : UiText.RightHand;
        AppendHelperResult(string.Format(LogTextEnglish.OffsetSaved, LogTextEnglish.Hand(side == "left")), result);
        DashboardMessage.Text = result.ExitCode == 0 ? string.Format(UiText.AdjustmentSaved, sideName) : UiText.SaveFailedCheckLog;
        await RefreshFromSteamVrAsync();
        UpdatePage();
    }

    private async void DashboardOverrideButton_Click(object sender, RoutedEventArgs e) =>
        await RunOverrideActionAsync(_overrideEnabled ? "--restore-overrides" : "--enable-overrides");

    private void UpdatePage()
    {
        DashboardPage.Visibility = _showDashboard ? Visibility.Visible : Visibility.Collapsed;
        DashboardSetupButton.Visibility = _showDashboard ? Visibility.Visible : Visibility.Collapsed;
        ProgressArea.Visibility = _showDashboard ? Visibility.Collapsed : Visibility.Visible;
        NavigationArea.Visibility = _showDashboard ? Visibility.Collapsed : Visibility.Visible;
        ControllerPage.Visibility = !_showDashboard && _step is 0 or 3 ? Visibility.Visible : Visibility.Collapsed;
        TrackerPage.Visibility = !_showDashboard && _step is 1 or 4 ? Visibility.Visible : Visibility.Collapsed;
        CalibrationPage.Visibility = !_showDashboard && _step is 2 or 5 ? Visibility.Visible : Visibility.Collapsed;
        FinalPage.Visibility = !_showDashboard && _step == 6 ? Visibility.Visible : Visibility.Collapsed;
        StepCounter.Text = string.Format(UiText.StepCounter, _step + 1);
        SetStepProgress();
        ControllerTitle.Text = IsLeftStep ? UiText.ControllerTitleLeft : UiText.ControllerTitleRight;
        TrackerTitle.Text = IsLeftStep ? UiText.TrackerTitleLeft : UiText.TrackerTitleRight;
        var controllerChoice = CurrentControllerList.FirstOrDefault(d => d.Serial == CurrentController);
        DetectionController.Text = string.Format(UiText.ControllerWithDevice, controllerChoice?.Label ?? CurrentController);
        if (_step is 1 or 4 && (IsLeftStep ? _leftTracker : _rightTracker).Length == 0)
            DetectionStatus.Text = UiText.TrackerDetectionInstruction;
        else if (_step is 1 or 4 && !string.IsNullOrEmpty(CurrentTracker))
            DetectionStatus.Text = string.Format(UiText.Selected, CurrentTrackerList.FirstOrDefault(d => d.Serial == CurrentTracker)?.Label ?? CurrentTracker);
        CalibrationTitle.Text = IsLeftStep ? UiText.CalibrationTitleLeft : UiText.CalibrationTitleRight;
        CalibrationTracker.Text = string.Format(UiText.TrackerWithDevice, IsLeftStep ? _leftTracker : _rightTracker);
        CalibrationController.Text = string.Format(UiText.ControllerWithDevice, IsLeftStep ? _leftController : _rightController);
        var calibrated = IsLeftStep ? _leftCalibrated : _rightCalibrated;
        CalibrationStatus.Text = calibrated ? UiText.Calibrated : UiText.NotCalibrated;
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
        NextButton.Content = _step == 6 ? UiText.DashboardNavigation : UiText.Next;
        DashboardReturnButton.Visibility = _setupReentry && _step != 6 ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Visibility = Visibility.Visible;
        NextButton.IsEnabled = !_busy && (_step == 6 || _steamVrConnected && ((_step is 0 or 3) ? !string.IsNullOrEmpty(CurrentController)
            : (_step is 1 or 4) ? !string.IsNullOrEmpty(CurrentTracker)
            : (_step is 2 or 5) && calibrated));
        DetectButton.IsEnabled = !_busy && _steamVrConnected && !string.IsNullOrEmpty(CurrentController);
        CalibrateButton.IsEnabled = !_busy && _steamVrConnected && !string.IsNullOrEmpty(CurrentTracker) && !string.IsNullOrEmpty(CurrentController);
        OverrideButton.IsEnabled = !_busy && _steamVrConnected;
        FinalLeft.Text = UiText.LeftHand + "　" + _leftTracker;
        FinalRight.Text = UiText.RightHand + "　" + _rightTracker;
        OverrideButton.Content = _overrideEnabled ? UiText.DisableOverride : UiText.EnableOverride;
        DashboardOverrideButton.Content = OverrideButton.Content;
        DashboardLeftTracker.Text = UiText.TrackerLabel + "　" + DashboardDeviceLabel("T", _leftTracker) + " · " + StateLabel(_leftTrackerState);
        DashboardLeftController.Text = UiText.ControllerLabel + "　" + DashboardDeviceLabel("C", _leftController) + " · " + StateLabel(_leftControllerState);
        DashboardLeftCalibration.Text = _leftCalibrated ? UiText.Calibrated : UiText.NotCalibrated;
        DashboardRightTracker.Text = UiText.TrackerLabel + "　" + DashboardDeviceLabel("T", _rightTracker) + " · " + StateLabel(_rightTrackerState);
        DashboardRightController.Text = UiText.ControllerLabel + "　" + DashboardDeviceLabel("C", _rightController) + " · " + StateLabel(_rightControllerState);
        DashboardRightCalibration.Text = _rightCalibrated ? UiText.Calibrated : UiText.NotCalibrated;
        LeftRecalibrateButton.IsEnabled = !_busy && _steamVrConnected && !string.IsNullOrWhiteSpace(_leftTracker) && !string.IsNullOrWhiteSpace(_leftController);
        RightRecalibrateButton.IsEnabled = !_busy && _steamVrConnected && !string.IsNullOrWhiteSpace(_rightTracker) && !string.IsNullOrWhiteSpace(_rightController);
        LeftOffsetButton.IsEnabled = !_busy && _steamVrConnected && _leftCalibrated;
        RightOffsetButton.IsEnabled = !_busy && _steamVrConnected && _rightCalibrated;
        DashboardOverrideButton.IsEnabled = !_busy && _steamVrConnected;
        FinalInstruction.Text = _overrideError
            ? UiText.SwitchFailed
            : UiText.OverrideInstruction;
    }

    private string DashboardDeviceLabel(string type, string serial)
    {
        if (string.IsNullOrWhiteSpace(serial)) return UiText.Unselected;
        var device = (type == "T" ? CurrentTrackerList : CurrentControllerList).FirstOrDefault(d => d.Serial == serial);
        return device is null ? serial : $"{device.Model} ({serial})";
    }

    private static string StateLabel(string state) => state switch
    {
        "tracking" => UiText.Tracking, "disconnected" => UiText.Disconnected, "pose_invalid" => UiText.WaitingForTracking, _ => state
    };

    private List<DeviceChoice> CurrentControllerList { get; set; } = new();
    private List<DeviceChoice> CurrentTrackerList { get; set; } = new();
}
