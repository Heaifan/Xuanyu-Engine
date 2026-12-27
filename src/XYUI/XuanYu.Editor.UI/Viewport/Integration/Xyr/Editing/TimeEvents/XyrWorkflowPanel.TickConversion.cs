using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildTickConversion(TextBox box, Control value, Action commit)
    {
        var convert = new Button { Content = "换算", Padding = new Thickness(EditorSpacing.Xs, 0), MinHeight = 24 };
        TopToolRow.StyleButton(convert);
        convert.Click += async (_, _) =>
        {
            var amount = new TextBox { Text = "1" };
            var units = EditorPropertyChoices.Choice(new[] { "Tick", "秒", "分钟" }, 1);
            var tip = Hint($"模拟频率：{SimulationSession.TicksPerSecond} Tick/秒；仅接受精确整数 Tick。");
            var ok = new Button { Content = "应用" };
            var dialog = new Window { Title = "时间换算", Width = 340, Height = 220,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new StackPanel { Margin = new Thickness(EditorSpacing.Lg), Spacing = EditorSpacing.Md, Children = { amount, units, tip, ok } } };
            ok.Click += (_, _) =>
            {
                if (!decimal.TryParse(amount.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal input))
                { tip.Text = "请输入有效数值。"; return; }
                decimal factor = units.SelectedIndex == 0 ? 1 : units.SelectedIndex == 1 ?
                    SimulationSession.TicksPerSecond : 60 * SimulationSession.TicksPerSecond;
                if (input < 0 || input > int.MaxValue / factor || input * factor != decimal.Truncate(input * factor))
                { tip.Text = "无法精确换算为有效整数 Tick。"; return; }
                dialog.Close((input * factor).ToString("0", CultureInfo.InvariantCulture));
            };
            if (TopLevel.GetTopLevel(this) is not Window owner) return;
            string? result = await dialog.ShowDialog<string?>(owner);
            if (result is not null) { box.Text = result; Run(commit); }
        };
        var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Xs };
        row.Children.Add(value); Place(row, convert, 1); return row;
    }
}