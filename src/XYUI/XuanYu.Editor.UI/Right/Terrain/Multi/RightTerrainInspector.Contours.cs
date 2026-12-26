using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightTerrainInspector
{
    private void AddContourControls()
    {
        if (!_wb.IsGeoTerrainPreview && !_wb.HasLocalTerrainContours) return;
        AddGroup("地形显示", _showContours, () => _showContours = !_showContours);
        if (!_showContours) return;
        var options = new Grid
        {
            ColumnDefinitions = new("*,*"), RowDefinitions = new("Auto,Auto"),
            Margin = new Thickness(8, 0)
        };
        AddCheck("启用等高线", _wb.TerrainContoursEnabled, s => _wb.SetTerrainContoursEnabled(s), 0, 0);
        AddCheck("显示高程数值", _wb.TerrainContourLabelsEnabled, s => _wb.SetTerrainContourLabelsEnabled(s), 0, 1);
        AddCheck("地形晕渲", _wb.TerrainHillshadeEnabled, s => _wb.SetTerrainHillshadeEnabled(s), 1, 0);
        _groupRows.Children.Add(options);
        AddPair("当前间距", $"{_wb.TerrainContourInterval} m");
        AddPair("显示规则", _wb.IsGeoTerrainPreview
            ? "六档自适应 · 远景淡化" : "1m 起 · 自适应等高距");

        void AddCheck(string name, bool value, Action<bool> action, int row, int column)
        {
            var check = new CheckBox
            {
                Content = name, IsChecked = value, FontSize = 11,
                Foreground = EditorTheme.TextMain
            };
            check.PropertyChanged += (_, e) =>
            {
                if (e.Property == ToggleButton.IsCheckedProperty)
                    action(check.IsChecked == true);
            };
            Grid.SetRow(check, row);
            Grid.SetColumn(check, column);
            options.Children.Add(check);
        }
    }
}