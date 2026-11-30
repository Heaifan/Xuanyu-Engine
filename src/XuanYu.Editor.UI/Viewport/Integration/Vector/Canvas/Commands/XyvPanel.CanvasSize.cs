using System.Globalization;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void OpenCanvasSize()
    {
        PrepareSourceEdit();
        if (_animationMode) PauseAnimation();
        var box = _document.ViewBox;
        var panel = new StackPanel { Spacing = 4, Width = 220 };
        var values = new double[] { box.X, box.Y, box.Width, box.Height };
        var names = new[] { "原点 X", "原点 Y", "宽度", "高度" };
        var inputs = new TextBox[4];
        for (int i = 0; i < inputs.Length; i++)
        {
            inputs[i] = new TextBox { Text = values[i].ToString("R", CultureInfo.InvariantCulture) };
            var row = new Grid { ColumnDefinitions = new("76,*") };
            Place(row, Hint(names[i]), 0); Place(row, inputs[i], 0, 1); panel.Children.Add(row);
        }
        var note = Hint("工作画布自动扩展；此处设置实际 SVG 导出页面。"); panel.Children.Add(note);
        var apply = new Button { Content = "应用尺寸" }; StyleButton(apply); panel.Children.Add(apply);
        var fit = new Button { Content = "采用当前工作画布范围" }; StyleButton(fit); panel.Children.Add(fit);
        var flyout = new Flyout { Content = panel };
        void Commit(float[] size)
        {
            PrepareSourceEdit(); var layer = _layers.SelectedId;
            if (_document.SetCanvasSize(size[0], size[1], size[2], size[3]))
            {
                Refresh(_document.IndexOf(layer));
                if (_animationMode) EnterAnimation(false);
                _canvas.FitAll();
            }
            flyout.Hide();
        }
        apply.Click += (_, _) => Run(() =>
        {
            var size = new float[4];
            for (int i = 0; i < size.Length; i++)
                if (!float.TryParse(inputs[i].Text, NumberStyles.Float, CultureInfo.InvariantCulture, out size[i]))
                { note.Text = "请输入有效数字（小数点 .）"; return; }
            Commit(size);
        });
        fit.Click += (_, _) => Run(() =>
        {
            var area = _canvas.WorkspaceBounds;
            Commit([(float)area.X, (float)area.Y, (float)area.Width, (float)area.Height]);
        });
        flyout.ShowAt(_viewCommands.Children.OfType<Button>().First(b => object.Equals(b.Content, "尺寸")));
    }
}