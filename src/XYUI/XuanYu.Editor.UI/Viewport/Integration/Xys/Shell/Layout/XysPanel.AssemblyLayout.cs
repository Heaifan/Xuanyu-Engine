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
        var editing = new Grid { ColumnDefinitions = new("*,6,240") };
        editing.ColumnDefinitions[2].MinWidth = 220;
        Place(editing, main, 0); Place(editing, inspectorSplit, 0, 1); Place(editing, inspector, 0, 2);
        Place(columns, editing, 0, 2);
        var sourceSplit = Split(GridResizeDirection.Columns);
        var source = Section("JSON 源码 · 当前文档", BuildSource());
        Place(columns, sourceSplit, 0, 3); Place(columns, source, 0, 4);
        var left = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 0);
        var leftSplit = columns.Children.OfType<Control>().Single(c => Grid.GetColumn(c) == 1);
        Control[] panels = [left, leftSplit, editing, sourceSplit, source];
        var widths = columns.ColumnDefinitions.Select(c => c.Width).ToArray();
        var minimums = columns.ColumnDefinitions.Select(c => c.MinWidth).ToArray();
        var buttons = new Button[3]; int mode = 1;
        bool inspectorVisible = true;
        GridLength inspectorWidth = editing.ColumnDefinitions[2].Width;
        GridLength mainWidth = editing.ColumnDefinitions[0].Width;
        void UpdateInspector()
        {
            bool selected = _resource.Length > 0;
            if (selected != inspectorVisible)
            {
                var c = editing.ColumnDefinitions;
                if (!selected) { inspectorWidth = c[2].Width; mainWidth = c[0].Width; }
                c[0].Width = selected ? mainWidth : new GridLength(1, GridUnitType.Star);
                c[1].Width = new GridLength(selected ? 6 : 0);
                c[2].MinWidth = selected ? 220 : 0;
                c[2].Width = selected ? inspectorWidth : new GridLength(0);
                inspectorVisible = selected;
            }
            inspector.IsVisible = inspectorSplit.IsVisible = selected;
            rows.IsVisible = selected; _emptyWorkspace.IsVisible = !selected;
        }
        void SetMode(int value)
        {
            if (value == mode) return;
            if (mode == 1) for (int i = 0; i < widths.Length; i++) widths[i] = columns.ColumnDefinitions[i].Width;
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