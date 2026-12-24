namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private void OnNumericGesture(EditorNumericGestureEvent gesture)
    {
        if (gesture.Phase == EditorNumericGesturePhase.Pressed)
        {
            _startValue = _editing && TransformNumber.TryParse(_edit.Text, out float typed)
                ? typed : _value;
            _dragSteps = 0;
        }
        else if (gesture.Phase == EditorNumericGesturePhase.Moved)
        {
            if (!_dragging)
            {
                _dragging = true;
                _scrub?.Invoke(true);
            }
            _dragSteps += (float)(gesture.DeltaSteps * gesture.Multiplier);
            Apply(TransformNumber.Step(_startValue, _step, _dragSteps));
        }
        else if (gesture.Phase == EditorNumericGesturePhase.Finished)
        {
            if (gesture.WasDragging) _scrub?.Invoke(false);
            _dragging = false;
            if (!gesture.WasDragging && !_editing) BeginEdit();
            else if (!gesture.WasDragging) _edit.SelectAll();
        }
    }
}
