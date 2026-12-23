using System.Numerics;
using Avalonia.Input;
using XuanYu.Editor.Preview;
using Transform = XuanYu.World.Transform;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    private EntityModalTransform? _modal;
    private IPointer? _lastModalPointer, _modalPointer;
    private Vector2 _modalPixel;
    private (uint Width, uint Height) _modalSize;
    private Guid _modalId;
    private GeoGizmoHandle _modalConstraint;
    private string _modalNumber = "";
    private bool _modalInvalid;

    private void RememberModalPointer(PointerEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Mouse) return;
        var point = e.GetPosition(this);
        _modalPixel = new((float)point.X, (float)point.Y);
        _lastModalPointer = e.Pointer;
    }

    private void BeginModalTransform(GeoGizmoMode mode)
    {
        if (_dragging || _lastModalPointer is not { } pointer || !CanUseEntityGizmo) return;
        var item = _wb.Scene.Selected!;
        if (item.IsGeographic && _g07EntityFrame is null) return;
        var original = _wb.World.Find(item.Id)!.Transform;
        var size = ((uint)Math.Max(0, Math.Round(Bounds.Width)), (uint)Math.Max(0, Math.Round(Bounds.Height)));
        var neutral = Transform.FromSpatial(original.Spatial, Quaternion.Identity, Vector3.One);
        var matrix = item.IsGeographic ? _g07EntityFrame!.ModelToClip(neutral) :
            neutral.ToMatrix() * _wb.Scene.ViewProjection(size.Item1, size.Item2);
        var modal = EntityModalTransform.Begin(original, matrix, size.Item1, size.Item2, _modalPixel, mode);
        if (modal is null) { _wb.Log.Warn("[XYS/GRS] 请将实体及鼠标置于可见视口内。"); return; }
        _wb.SetG07GizmoMode(mode);
        _wb.Scene.BeginTransformEdit(item.Id);
        _modal = modal; _modalPointer = pointer; _modalId = item.Id;
        _modalSize = size; _modalConstraint = GeoGizmoHandle.All; _modalNumber = ""; _modalInvalid = false;
        pointer.Capture(this);
        UpdateModalStatus();
    }

    private bool TryModalMove(PointerEventArgs e)
    {
        RememberModalPointer(e);
        if (_modal is null) return false;
        if (ReferenceEquals(e.Pointer, _modalPointer)) ApplyModalTransform();
        return true;
    }

    private bool TryModalPress(PointerPressedEventArgs e)
    {
        RememberModalPointer(e);
        if (_modal is null) return false;
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsRightButtonPressed) FinishModalTransform(false);
        else if (properties.IsLeftButtonPressed) CommitModalTransform();
        return true;
    }

    private void FinishModalTransform(bool commit)
    {
        if (_modal is null) return;
        var pointer = _modalPointer;
        _modal = null; _modalPointer = null;
        _wb.Scene.EndTransformEdit(commit);
        if (ReferenceEquals(pointer?.Captured, this)) pointer!.Capture(null);
        G07PositionChanged?.Invoke(); G07TransformCommitted?.Invoke();
        RefreshG07GizmoPaint();
        _wb.Log.Write($"[XYS/GRS] 即时变换{(commit ? "确认" : "取消")}");
    }

    private void CheckModalTransform()
    {
        if (_modal is not null && (!CanUseEntityGizmo || _wb.Scene.SelectedId != _modalId ||
            _wb.G07GizmoMode != _modal.Mode || _modalSize.Width != (uint)Math.Round(Bounds.Width) ||
            _modalSize.Height != (uint)Math.Round(Bounds.Height))) FinishModalTransform(false);
    }
}