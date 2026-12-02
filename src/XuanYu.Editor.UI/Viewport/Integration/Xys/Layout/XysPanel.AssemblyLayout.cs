using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void BuildEditorColumns(Grid columns)
    {
        var center = new Grid { RowDefinitions = new("Auto,*") };
        Place(center, _heading, 0); Place(center, Scroll(_rows), 1);
        Place(columns, Section("结构 / 数据编辑", center), 0, 2);
        Place(columns, Split(GridResizeDirection.Columns), 0, 3);
        columns.ColumnDefinitions[4].MinWidth = 220;
        columns.ColumnDefinitions[4].Width = new GridLength(280);
        Place(columns, Section("属性检查器", EditorInspectorStyles.Scroll(_inspector)), 0, 4);

        var sourceSplitColumn = new ColumnDefinition { Width = new GridLength(6) };
        var sourceColumn = new ColumnDefinition { Width = new GridLength(350), MinWidth = 240 };
        columns.ColumnDefinitions.Add(sourceSplitColumn);
        columns.ColumnDefinitions.Add(sourceColumn);
        var split = Split(GridResizeDirection.Columns);
        var source = Section("JSON 源码 · 完整资源包", BuildSource());
        Place(columns, split, 0, 5); Place(columns, source, 0, 6);
        GridLength lastWidth = sourceColumn.Width;
        var toggle = new Button { Content = "JSON 源码" };
        TopToolRow.StyleButton(toggle);
        ToolTip.SetTip(toggle, "展开 / 收起右侧源码编辑器");
        Avalonia.Automation.AutomationProperties.SetName(toggle, "展开 / 收起右侧源码编辑器");
        toggle.Click += (_, _) =>
        {
            bool open = !source.IsVisible;
            if (!open) lastWidth = sourceColumn.Width;
            source.IsVisible = split.IsVisible = open;
            sourceSplitColumn.Width = new GridLength(open ? 6 : 0);
            sourceColumn.MinWidth = open ? 240 : 0;
            sourceColumn.Width = open ? lastWidth : new GridLength(0);
            TopToolRow.Paint(toggle, open);
        };
        ((Panel)Toolbar).Children.Add(toggle);
        TopToolRow.Paint(toggle, true);
    }

    private void UpdateAssemblyLayout() { }
}