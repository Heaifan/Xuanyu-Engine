using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private readonly ContentControl _emptyWorkspace = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch };
    private Action? _updateEditorLayout;
    private void BuildEditorColumns(Grid columns)
    {
        var center = new Grid { RowDefinitions = new("Auto,*") };
        Place(center, _heading, 0);
        var rows = Scroll(_rows); Place(center, rows, 1);
        Place(center, _emptyWorkspace, 1);
        var main = Section("结构 / 数据编辑", center);
        var inspector = Section("属性检查器", EditorInspectorStyles.Scroll(_inspector));
        var inspectorSplit = Split(GridResizeDirection.Columns);
        Place(columns, main, 0, 2);
        Place(columns, inspectorSplit, 0, 5); Place(columns, inspector, 0, 6);
        var sourceSplit = Split(GridResizeDirection.Columns);
        var source = Section("JSON 源码 · 当前文档", BuildSource());
        Place(columns, sourceSplit, 0, 3); Place(columns, source, 0, 4);
        var left = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 0);
        var leftSplit = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 1);
        Control[] panels = [left, leftSplit, main, sourceSplit, source];
        var widths = columns.ColumnDefinitions.Select(c => c.Width).ToArray();
        var minimums = columns.ColumnDefinitions.Select(c => c.MinWidth).ToArray();
        var buttons = new Button[3]; int mode = 1;
        bool inspectorVisible = true;
        GridLength inspectorWidth = columns.ColumnDefinitions[6].Width;
        void UpdateInspector()
        {
            bool selected = _resource.Length > 0;
            bool visible = selected && mode != 2;
            if (visible != inspectorVisible)
            {
                var c = columns.ColumnDefinitions;
                if (!visible) inspectorWidth = c[6].Width;
                c[5].Width = new GridLength(visible ? 6 : 0);
                c[6].MinWidth = visible ? 220 : 0;
                c[6].Width = visible ? inspectorWidth : new GridLength(0);
                inspectorVisible = visible;
            }
            inspector.IsVisible = inspectorSplit.IsVisible = visible;
            rows.IsVisible = selected; _emptyWorkspace.IsVisible = !selected;
        }
        void SetMode(int value)
        {
            if (value == mode) return;
            if (mode == 1) for (int i = 0; i < panels.Length; i++) widths[i] = columns.ColumnDefinitions[i].Width;
            mode = value;
            for (int i = 0; i < panels.Length; i++)
            {
                bool visible = mode == 1 || (mode == 0 ? i <= 2 : i == 4);
                var col = columns.ColumnDefinitions[i]; col.MinWidth = visible ? minimums[i] : 0;
                col.Width = !visible ? new GridLength(0) : mode == 2 || mode == 0 && i == 2
                    ? new GridLength(1, GridUnitType.Star) : widths[i];
                panels[i].IsVisible = visible;
            }
            for (int i = 0; i < buttons.Length; i++) TopToolRow.Paint(buttons[i], i == mode);
            UpdateInspector();
        }
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Micro };
        string[] labels = ["GUI", "双栏", "源码"];
        for (int i = 0; i < labels.Length; i++)
        { int index = i; buttons[i] = Command(labels[i], () => SetMode(index)); bar.Children.Add(buttons[i]); TopToolRow.Paint(buttons[i], i == mode); }
        Place((Grid)((ContentControl)Toolbar).Content!, bar, 0, 2);
        _updateEditorLayout = UpdateInspector; UpdateInspector();
    }
    private void UpdateAssemblyLayout() => _updateEditorLayout?.Invoke();
}