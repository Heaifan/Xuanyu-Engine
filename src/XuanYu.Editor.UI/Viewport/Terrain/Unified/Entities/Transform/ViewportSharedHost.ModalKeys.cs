using System.Globalization;
using Avalonia.Input;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    private bool HandleModalKey(KeyEventArgs e)
    {
        if (_modal is null) return false;
        if (e.Key == Key.Escape) { FinishModalTransform(false); return true; }
        if (e.Key == Key.Enter) { CommitModalTransform(); return true; }
        var axis = e.Key switch
        {
            Key.X => GeoGizmoHandle.E, Key.Y => GeoGizmoHandle.N,
            Key.Z => GeoGizmoHandle.U, _ => GeoGizmoHandle.None
        };
        if (axis != GeoGizmoHandle.None)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && _modal.Mode != GeoGizmoMode.Rotate)
                axis = GeoGizmoHandle.All ^ axis;
            _modalConstraint = _modalConstraint == axis ? GeoGizmoHandle.All : axis;
        }
        else if (e.Key == Key.Back)
        {
            if (_modalNumber.Length > 0) _modalNumber = _modalNumber[..^1];
        }
        else if (e.Key is Key.OemMinus or Key.Subtract)
            _modalNumber = _modalNumber.StartsWith('-') ? _modalNumber[1..] : "-" + _modalNumber;
        else if (e.Key is Key.OemPeriod or Key.Decimal)
        {
            if (!_modalNumber.Contains('.')) _modalNumber += ".";
        }
        else
        {
            string key = e.Key.ToString();
            if (key.Length == 2 && key[0] == 'D' && char.IsAsciiDigit(key[1])) _modalNumber += key[1];
            else if (key.Length == 7 && key.StartsWith("NumPad", StringComparison.Ordinal) && char.IsAsciiDigit(key[6]))
                _modalNumber += key[6];
            else return true;
        }
        ApplyModalTransform();
        return true;
    }

    private void CommitModalTransform()
    {
        if (ApplyModalTransform()) FinishModalTransform(true);
    }

    private bool ApplyModalTransform()
    {
        CheckModalTransform();
        if (_modal is not { } modal) return false;
        float? number = null;
        if (_modalNumber.Length != 0)
        {
            if (!float.TryParse(_modalNumber, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ||
                !float.IsFinite(parsed)) { _modalInvalid = true; UpdateModalStatus(); return false; }
            number = parsed;
        }
        bool valid = modal.TryEvaluate(_modalPixel, _modalConstraint, number, out var next);
        _modalInvalid = !valid;
        if (valid)
        {
            _wb.Scene.SetTransform(_modalId, next);
            G07PositionChanged?.Invoke();
        }
        UpdateModalStatus();
        return valid;
    }

    private void UpdateModalStatus()
    {
        if (_modal is not { } modal) return;
        string mode = modal.Mode switch { GeoGizmoMode.Translate => "G 平移", GeoGizmoMode.Rotate => "R 旋转", _ => "S 缩放" };
        string axis = _modalConstraint == GeoGizmoHandle.All ? "自由" :
            _modalConstraint.ToString().Replace('E', 'X').Replace('N', 'Y').Replace('U', 'Z');
        _gizmoStatus.IsVisible = true;
        _gizmoText.Text = $"{mode} · {axis} · {_modalNumber}{(_modalInvalid ? "（当前输入无效）" : "")} · 左键/Enter 确认 · 右键/Esc 取消";
    }
}