using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class XylEditRow
{
    private string _acceptedValue = "", _acceptedUnit = "", _acceptedDescription = "";
    internal bool HasPendingFields => Identifier != _committedName || Expression != _acceptedValue ||
        Unit != _acceptedUnit || (_description.Text ?? "") != _acceptedDescription;

    private void AcceptFields()
    { _acceptedValue = Expression; _acceptedUnit = Unit; _acceptedDescription = _description.Text ?? ""; }

    private void WireFieldCommit(TextBox box, Action changed)
    {
        box.LostFocus += (_, _) => { if (!_changingType && HasPendingFields) changed(); };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { changed(); e.Handled = true; }
            else if (e.Key == Key.Escape)
            {
                box.Text = ReferenceEquals(box, _value) ? _acceptedValue : ReferenceEquals(box, _unit) ? _acceptedUnit :
                    ReferenceEquals(box, _description) ? _acceptedDescription : _committedName;
                e.Handled = true;
            }
        };
    }

    internal void EditInspector(string value, string unit, string description)
    {
        if (!_output && IsBoolean && !bool.TryParse(value, out _))
            throw new FormatException("请输入 true 或 false。");
        _changingType = true;
        try
        {
            _value.Text = value; _unit.Text = unit; _description.Text = description;
            if (!_output && IsBoolean) _booleanValue.SelectedIndex = bool.Parse(value) ? 1 : 0;
        }
        finally { _changingType = false; }
        _changed();
    }
}