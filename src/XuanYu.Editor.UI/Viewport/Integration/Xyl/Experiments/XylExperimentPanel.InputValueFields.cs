using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static StackPanel FieldSection(string title, string description, Control field)
    {
        var label = Label(title); label.FontWeight = FontWeight.SemiBold; label.Foreground = EditorTheme.TextMain;
        var body = new StackPanel { Spacing = 3 };
        if (title.Length > 0) body.Children.Add(label);
        if (description.Length > 0) body.Children.Add(Label(description));
        body.Children.Add(field); return body;
    }

    private static (Control View, Func<double> Read) NumericValueField(string title, string description, double initial)
    {
        var field = new TextBox { Text = NumberText(initial), AcceptsReturn = false, MinWidth = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch, PlaceholderText = "输入一个数值" };
        double Read()
        {
            if (!double.TryParse(field.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || !double.IsFinite(value))
                throw new FormatException(title + "：请输入一个有限数值，例如 1、-2.5 或 1e-3；不可输入范围或多个值。");
            return value;
        }
        return (FieldSection(title, description, field), Read);
    }

    private static (Control View, Func<XylValue> Read) SingleValueField(string title, string description, XylValue initial)
    {
        if (!initial.IsBoolean)
        {
            var field = NumericValueField(title, description, initial.AsNumber());
            return (field.View, () => XylValue.FromNumber(field.Read()));
        }
        var choice = new ComboBox { ItemsSource = new[] { "true · 真", "false · 假" }, SelectedIndex = initial.AsBoolean() ? 0 : 1,
            HorizontalAlignment = HorizontalAlignment.Stretch };
        EditorSelectionStyles.ApplyCombo(choice);
        return (FieldSection(title, description, choice), () => XylValue.FromBoolean(choice.SelectedIndex == 0));
    }
}