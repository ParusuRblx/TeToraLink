using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace HandTrackerOverrideBridge;

internal sealed record SavedHand(string Tracker, string Controller, bool Calibrated, PoseAdjustment Adjustment);

internal sealed record SavedSteamVrSettings(SavedHand Left, SavedHand Right, bool OverrideEnabled)
{
    private static string ConfigDirectory()
    {
        var paths = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "openvr", "openvrpaths.vrpath");
        if (File.Exists(paths))
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(paths));
            if (doc.RootElement.TryGetProperty("config", out var dirs) && dirs.GetArrayLength() > 0 &&
                dirs[0].GetString() is string dir && Path.IsPathFullyQualified(dir)) return dir;
        }
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        var steam = key?.GetValue("SteamPath") as string ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        return Path.Combine(steam, "config");
    }

    public static SavedSteamVrSettings? Load()
    {
        var path = Path.Combine(ConfigDirectory(), "steamvr.vrsettings");
        if (!File.Exists(path)) return null;
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path), new JsonDocumentOptions
        {
            AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip
        });
        var root = doc.RootElement;
        if (!root.TryGetProperty("driver_tetoralink", out var driver)) return null;
        var enabled = root.TryGetProperty("driver_tetoralink_setup", out var setup) &&
            setup.TryGetProperty("override_managed", out var managed) && managed.ValueKind == JsonValueKind.True;
        return new(ReadHand(driver, "left_"), ReadHand(driver, "right_"), enabled);
    }

    private static SavedHand ReadHand(JsonElement driver, string prefix)
    {
        string Serial(string key) => driver.TryGetProperty(prefix + key + "_serial", out var field)
            ? field.GetString() ?? "" : "";
        double Number(string key, double fallback = 0) => driver.TryGetProperty(prefix + key, out var field)
            && field.TryGetDouble(out var value) && double.IsFinite(value) ? value : fallback;
        var tracker = Serial("source");
        var controller = Serial("controller");
        var calibrated = tracker.Length > 0 && controller.Length > 0 && Number("calibration_version") > 0 &&
            tracker == Serial("calibration_source") && controller == Serial("calibration_controller");
        return new(tracker, controller, calibrated, new PoseAdjustment(
            Number("adjustment_x"), Number("adjustment_y"), Number("adjustment_z"),
            Number("adjustment_qw", 1), Number("adjustment_qx"), Number("adjustment_qy"), Number("adjustment_qz")));
    }
}
