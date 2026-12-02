using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Grid _centerLayout = null!, _rightLayout = null!;
    private Control _detailSection = null!, _centerSplit = null!, _rightSplit = null!;
    private bool _assemblyLayout;

    private void BuildEditorColumns(Grid columns)
    {
        _centerLayout = new Grid { RowDefinitions = new("Auto,*"), ColumnDefinitions = new("*,0,0") };
        Grid.SetColumnSpan(_heading, 3); Place(_centerLayout, _heading, 0);
        Place(_centerLayout, Scroll(_rows), 1);
        _centerSplit = Split(GridResizeDirection.Columns); _centerSplit.IsVisible = false;
        Place(_centerLayout, _centerSplit, 1, 1);
        _detailSection = Section("属性检查器", EditorInspectorStyles.Scroll(_inspector));
        _rightLayout = new Grid { RowDefinitions = new("2*,6,3*") };
        _rightSplit = Split(GridResizeDirection.Rows);
        Place(_rightLayout, _detailSection, 0); Place(_rightLayout, _rightSplit, 1);
        Place(_rightLayout, Section("JSON 源码 · 完整资源包", BuildSource()), 2);
        Place(columns, Section("结构 / 数据编辑", _centerLayout), 0, 2);
        Place(columns, Split(GridResizeDirection.Columns), 0, 3);
        Place(columns, _rightLayout, 0, 4);
    }
    private void UpdateAssemblyLayout()
    {
        bool assembly = _section == "templates";
        if (assembly == _assemblyLayout) return;
        _assemblyLayout = assembly;
        if (assembly)
        {
            _rightLayout.Children.Remove(_detailSection);
            Place(_centerLayout, _detailSection, 1, 2);
        }
        else
        {
            _centerLayout.Children.Remove(_detailSection);
            Place(_rightLayout, _detailSection, 0);
        }
        _centerLayout.ColumnDefinitions[0].Width = new GridLength(assembly ? 2 : 1, GridUnitType.Star);
        _centerLayout.ColumnDefinitions[1].Width = new GridLength(assembly ? 6 : 0);
        _centerLayout.ColumnDefinitions[2].Width = assembly ? new GridLength(3, GridUnitType.Star) : new GridLength(0);
        _rightLayout.RowDefinitions[0].Height = assembly ? new GridLength(0) : new GridLength(2, GridUnitType.Star);
        _rightLayout.RowDefinitions[1].Height = new GridLength(assembly ? 0 : 6);
        _centerSplit.IsVisible = assembly; _rightSplit.IsVisible = !assembly;
    }
}