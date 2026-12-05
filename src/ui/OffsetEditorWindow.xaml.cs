using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HandTrackerOverrideBridge;

public sealed record PoseAdjustment(double X, double Y, double Z, double Qw, double Qx, double Qy, double Qz);

public partial class OffsetEditorWindow : ContentDialog
{
    public PoseAdjustment? Result { get; private set; }

    public OffsetEditorWindow(string side, PoseAdjustment offset)
    {
        InitializeComponent();
        TitleText.Text = side == "left" ? "左手のオフセット" : "右手のオフセット";
        PositionX.Value = Math.Round(offset.X * 100.0, 3);
        PositionY.Value = Math.Round(offset.Y * 100.0, 3);
        PositionZ.Value = Math.Round(offset.Z * 100.0, 3);
        var euler = ToEuler(offset);
        RotationX.Value = Math.Round(euler.x, 3);
        RotationY.Value = Math.Round(euler.y, 3);
        RotationZ.Value = Math.Round(euler.z, 3);
        var formatter = new Windows.Globalization.NumberFormatting.DecimalFormatter
        {
            FractionDigits = 3,
            IsGrouped = false
        };
        PositionX.NumberFormatter = formatter;
        PositionY.NumberFormatter = formatter;
        PositionZ.NumberFormatter = formatter;
        RotationX.NumberFormatter = formatter;
        RotationY.NumberFormatter = formatter;
        RotationZ.NumberFormatter = formatter;
    }

    private void Dialog_Loaded(object sender, RoutedEventArgs e) => ResetButton.Focus(FocusState.Programmatic);

    private void OffsetValue_Changed(NumberBox sender, NumberBoxValueChangedEventArgs e)
    {
        if (!double.IsFinite(e.NewValue)) return;
        var rounded = Math.Round(e.NewValue, 3, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded - e.NewValue) > 1e-12) sender.Value = rounded;
    }

    private static (double x, double y, double z) ToEuler(PoseAdjustment q)
    {
        var norm = Math.Sqrt(q.Qw*q.Qw + q.Qx*q.Qx + q.Qy*q.Qy + q.Qz*q.Qz);
        if (norm < 1e-12) return (0, 0, 0);
        var w = q.Qw/norm; var x = q.Qx/norm; var y = q.Qy/norm; var z = q.Qz/norm;
        var sinr = 2 * (w*x + y*z); var cosr = 1 - 2 * (x*x + y*y);
        var sinp = Math.Clamp(2 * (w*y - z*x), -1.0, 1.0);
        var siny = 2 * (w*z + x*y); var cosy = 1 - 2 * (y*y + z*z);
        const double degrees = 180.0 / Math.PI;
        return (Math.Atan2(sinr, cosr)*degrees, Math.Asin(sinp)*degrees, Math.Atan2(siny, cosy)*degrees);
    }

    private static bool TryRead(NumberBox box, out double value)
    {
        value = box.Value;
        return double.IsFinite(value);
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        PositionX.Value = PositionY.Value = PositionZ.Value = 0;
        RotationX.Value = RotationY.Value = RotationZ.Value = 0;
        ValidationText.Text = "";
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Hide();

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryRead(PositionX, out var px) || !TryRead(PositionY, out var py) || !TryRead(PositionZ, out var pz) ||
            !TryRead(RotationX, out var rx) || !TryRead(RotationY, out var ry) || !TryRead(RotationZ, out var rz))
        {
            ValidationText.Text = "6項目すべてに数値を入力してください。";
            return;
        }
        if (Math.Abs(px) > 100 || Math.Abs(py) > 100 || Math.Abs(pz) > 100 ||
            Math.Abs(rx) > 3600 || Math.Abs(ry) > 3600 || Math.Abs(rz) > 3600)
        {
            ValidationText.Text = "位置は±100 cm、回転は±3600度以内で入力してください。";
            return;
        }

        const double radians = Math.PI / 180.0;
        var hx = rx * radians / 2; var hy = ry * radians / 2; var hz = rz * radians / 2;
        var cx = Math.Cos(hx); var sx = Math.Sin(hx);
        var cy = Math.Cos(hy); var sy = Math.Sin(hy);
        var cz = Math.Cos(hz); var sz = Math.Sin(hz);
        // Compose Z * Y * X to match the editor's X/Y/Z rotation convention.
        var qw = cz*cy*cx + sz*sy*sx;
        var qx = cz*cy*sx - sz*sy*cx;
        var qy = cz*sy*cx + sz*cy*sx;
        var qz = sz*cy*cx - cz*sy*sx;
        Result = new PoseAdjustment(px/100.0, py/100.0, pz/100.0, qw, qx, qy, qz);
        Hide();
    }
}
