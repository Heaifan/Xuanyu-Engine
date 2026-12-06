using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed class XylEditRow : Border
{
    private readonly TextBox _name, _value, _unit, _description;
    private readonly ComboBox? _type;
    private readonly Action _changed;
    public XylEditRow(string name, string value, string unit, string description,
        bool? booleanOutput, Action changed, Action<XylEditRow> remove)
    {
        _changed = changed;
        var body = new StackPanel { Spacing = 4, Margin = new Thickness(6) };
        _name = Field(body, "标识符", name);
        if (booleanOutput is { } boolean)
        {
            _type = new ComboBox { ItemsSource = new[] { "float64", "boolean" }, SelectedIndex = boolean ? 1 : 0 };
            _type.SelectionChanged += (_, _) => { if (_type.SelectedIndex != (boolean ? 1 : 0)) _changed(); };
            body.Children.Add(_type);
        }
        _value = Field(body, booleanOutput.HasValue ? "表达式" : "默认值", value);
        _unit = Field(body, "单位", unit); _description = Field(body, "描述", description);
        var button = new Button { Content = "删除" }; TopToolRow.StyleButton(button);
        button.Click += (_, _) => remove(this); body.Children.Add(button);
        Child = body; BorderBrush = EditorTheme.Border; BorderThickness = new Thickness(1);
    }
    public XylModelParameter Parameter() => new(_name.Text ?? "", ParseValue(_value.Text ?? ""),
        _unit.Text ?? "", _description.Text ?? "");
    public XylModelOutput Output() => new(_name.Text ?? "", _value.Text ?? "", _type!.SelectedIndex == 1,
        _unit.Text ?? "", _description.Text ?? "");
    public void SetReadOnly(bool value)
    {
        _name.IsReadOnly = _value.IsReadOnly = _unit.IsReadOnly = _description.IsReadOnly = value;
        if (_type is not null) _type.IsEnabled = !value;
    }
    private TextBox Field(StackPanel body, string label, string value)
    {
        body.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = EditorTheme.TextSub });
        var box = new TextBox { Text = value };
        box.TextChanged += (_, _) => { if (box.Text != value) _changed(); };
        body.Children.Add(box); return box;
    }
    private static XylValue ParseValue(string text)
    {
        if (bool.TryParse(text, out bool boolean)) return XylValue.FromBoolean(boolean);
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            return XylValue.FromNumber(number);
        throw new FormatException("默认值必须为有限数值或 true / false。");
    }
    public static string FormatValue(XylValue value) => value.IsBoolean
        ? (value.AsBoolean() ? "true" : "false") : value.AsNumber().ToString("R", CultureInfo.InvariantCulture);
}