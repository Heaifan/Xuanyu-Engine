using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylEditRow
{
    private Control BuildValueCell()
    {
        if (_output) return WithButton(_value, _formulaButton, true);
        var body = new Grid(); body.Children.Add(_value); body.Children.Add(_booleanValue);
        UpdateValueVisibility(); return body;
    }
    private static Control WithButton(Control input, Button button, bool leading)
    {
        var grid = new Grid { ColumnDefinitions = new(leading ? "28,*" : "*,28"), ColumnSpacing = EditorSpacing.Micro };
        button.Width = button.MinWidth = 28;
        Add(grid, input, leading ? 1 : 0); Add(grid, button, leading ? 0 : 1); return grid;
    }
    private void UpdateValueVisibility()
    { _value.IsVisible = _output || !IsBoolean; _booleanValue.IsVisible = !_output && IsBoolean; }
    private void WireType(Action changed)
    {
        _type.SelectionChanged += (_, _) =>
        {
            if (_output) { changed(); return; }
            _changingType = true;
            try
            {
                _value.Text = IsBoolean ? "false" : "0";
                _booleanValue.SelectedIndex = 0; UpdateValueVisibility();
            }
            finally { _changingType = false; }
            changed();
        };
        _booleanValue.SelectionChanged += (_, _) =>
        {
            if (_changingType || _output || !IsBoolean) return;
            _value.Text = _booleanValue.SelectedIndex == 1 ? "true" : "false";
            if (_confirmFields) changed();
        };
    }
}