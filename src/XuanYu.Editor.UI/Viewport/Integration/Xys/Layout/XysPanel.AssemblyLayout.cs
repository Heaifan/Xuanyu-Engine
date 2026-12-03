using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void BuildEditorColumns(Grid columns)
    {
        var center = new Grid { RowDefinitions = new("Auto,*") };
        Place(center, _heading, 0); Place(center, Scroll(_rows), 1);
        var main = Section("结构 / 数据编辑", center);
        var inspector = Section("属性检查器", EditorInspectorStyles.Scroll(_inspector));
        var splitter2 = Split(GridResizeDirection.Columns);
        Place(columns, main, 0, 2); Place(columns, splitter2, 0, 3); Place(columns, inspector, 0, 4);
        var sourceSplitColumn = new ColumnDefinition { Width = new GridLength(6) };
        var sourceColumn = new ColumnDefinition { Width = new GridLength(0.84, GridUnitType.Star), MinWidth = 240 };
        columns.ColumnDefinitions.Add(sourceSplitColumn); columns.ColumnDefinitions.Add(sourceColumn);
        var split = Split(GridResizeDirection.Columns);
        var source = Section("JSON 源码 · 完整资源包", BuildSource());
        Place(columns, split, 0, 5); Place(columns, source, 0, 6);
        var left = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 0);
        var leftSplit = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 1);
        var initialWidths = columns.ColumnDefinitions.Select(c => c.Width).ToArray();
        var initialMin = columns.ColumnDefinitions.Select(c => c.MinWidth).ToArray();
        var buttons = new Button[3]; int mode = 1;
        void SetMode(int value)
        {
            if (value == mode) return;
            if (mode == 1) for (int i = 0; i < initialWidths.Length; i++) initialWidths[i] = columns.ColumnDefinitions[i].Width;
            mode = value;
            for (int i = 0; i < columns.ColumnDefinitions.Count; i++)
            {
                bool visible = value == 1 || (value == 0 ? i <= 4 : i == 6);
                var col = columns.ColumnDefinitions[i]; col.MinWidth = visible ? initialMin[i] : 0;
                col.Width = !visible ? new GridLength(0) : value == 2 ? new GridLength(1, GridUnitType.Star) : initialWidths[i];
            }
            left.IsVisible = leftSplit.IsVisible = main.IsVisible = splitter2.IsVisible = inspector.IsVisible = value != 2;
            source.IsVisible = value != 0; split.IsVisible = value == 1;
            for (int i = 0; i < buttons.Length; i++) TopToolRow.Paint(buttons[i], i == value);
        }
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        string[] labels = ["GUI", "双栏", "源码"];
        for (int i = 0; i < labels.Length; i++)
        { int index = i; buttons[i] = Command(labels[i], () => SetMode(index)); bar.Children.Add(buttons[i]); TopToolRow.Paint(buttons[i], i == mode); }
        Place((Grid)Toolbar, bar, 0, 2);
    }
    private void UpdateAssemblyLayout() { }
}