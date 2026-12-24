using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed class EditorUnitPicker : StackPanel
{
    private static readonly (string Category, string Symbol, string Name)[] Units =
    [
        ("通用", "", "无单位"), ("通用", "%", "百分比"), ("通用", "ratio", "比率"),
        ("长度", "mm", "毫米"), ("长度", "cm", "厘米"), ("长度", "m", "米"), ("长度", "km", "千米"),
        ("时间", "ms", "毫秒"), ("时间", "s", "秒"), ("时间", "min", "分钟"), ("时间", "h", "小时"),
        ("质量", "g", "克"), ("质量", "kg", "千克"), ("质量", "t", "吨"),
        ("速度", "m/s", "米每秒"), ("速度", "km/h", "千米每小时"), ("加速度", "m/s²", "米每二次方秒"),
        ("面积", "m²", "平方米"), ("体积", "m³", "立方米"), ("密度", "kg/m³", "千克每立方米"),
        ("力", "N", "牛顿"), ("能量", "J", "焦耳"), ("能量", "kJ", "千焦"), ("功率", "W", "瓦特"),
        ("压强", "Pa", "帕斯卡"), ("温度", "°C", "摄氏度"), ("温度", "K", "开尔文"),
        ("角度", "°", "度"), ("角度", "rad", "弧度"), ("频率", "Hz", "赫兹")
    ];
    private readonly TextBox _value;
    public string Value => _value.Text ?? "";
    internal event Action? ConfirmRequested;
    public EditorUnitPicker(string current, IEnumerable<string>? modelUnits = null)
    {
        Width = 520; Spacing = 8;
        _value = new TextBox { Text = current, PlaceholderText = "空白表示无单位" };
        var custom = (modelUnits ?? []).Append(current).Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct(StringComparer.Ordinal).Where(u => !Units.Any(b => b.Symbol == u))
            .Select(u => (Category: "当前模型", Symbol: u, Name: u));
        var available = custom.Concat(Units).ToArray();
        var categories = new[] { "全部" }.Concat(available.Select(u => u.Category).Distinct()).ToArray();
        var category = new ListBox { ItemsSource = categories, SelectedIndex = 0, Height = 234 };
        var search = new TextBox { PlaceholderText = "搜索单位名称或符号" };
        var rows = new ListBox { Height = 234 };
        var table = new StackPanel { Spacing = 3, Children = { UnitLine("单位名称", "符号", "分类", true), rows } };
        var categoryPanel = new StackPanel { Spacing = 3, Children = { new TextBlock { Text = "分类", FontSize = EditorFontStyles.Secondary, FontFamily = EditorFontStyles.Ui }, category } };
        var body = new Grid { ColumnDefinitions = new("104,*"), ColumnSpacing = 8 };
        EditorPropertyChoices.Place(body, categoryPanel, 0); EditorPropertyChoices.Place(body, table, 1);
        void SelectCurrent()
        {
            rows.SelectedItem = rows.Items.OfType<ListBoxItem>().FirstOrDefault(item => (string?)item.Tag == Value);
        }
        void Refresh()
        {
            rows.Items.Clear(); string query = (search.Text ?? "").Trim();
            foreach (var unit in available.Where(u => (category.SelectedIndex <= 0 || u.Category == categories[category.SelectedIndex]) &&
                (u.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || u.Symbol.Contains(query, StringComparison.OrdinalIgnoreCase))))
            {
                var item = new ListBoxItem { Tag = unit.Symbol, Content = UnitLine(unit.Name,
                    unit.Symbol.Length == 0 ? "—" : unit.Symbol, unit.Category, false), Padding = new Thickness(4, 2),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, MinHeight = 26 };
                item.DoubleTapped += (_, e) =>
                {
                    _value.Text = unit.Symbol;
                    e.Handled = true; ConfirmRequested?.Invoke();
                };
                rows.Items.Add(item);
            }
            SelectCurrent();
        }
        rows.SelectionChanged += (_, _) =>
        { if (rows.SelectedItem is ListBoxItem { Tag: string symbol } && Value != symbol) _value.Text = symbol; };
        _value.TextChanged += (_, _) => SelectCurrent();
        category.SelectionChanged += (_, _) => Refresh(); search.TextChanged += (_, _) => Refresh();
        Children.Add(search); Children.Add(body);
        Children.Add(new TextBlock { Text = "当前选择 / 自定义单位", FontFamily = EditorFontStyles.Ui,
            FontSize = EditorFontStyles.Secondary }); Children.Add(_value);
        Refresh();
    }
    private static Control UnitLine(string name, string symbol, string category, bool header)
    {
        var grid = new Grid { ColumnDefinitions = new("2*,*,72"), ColumnSpacing = 5, MinHeight = 24 };
        string[] values = [name, symbol, category];
        for (int i = 0; i < values.Length; i++)
            EditorPropertyChoices.Place(grid, new TextBlock { Text = values[i], FontFamily = EditorFontStyles.Ui,
                FontSize = header ? EditorFontStyles.Caption : EditorFontStyles.Body,
                Foreground = header ? EditorTheme.TextSub : EditorTheme.TextMain, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis }, i);
        return new Border { Child = grid, Padding = header ? new Thickness(5, 0) : new Thickness(0),
            Background = header ? EditorTheme.PanelHeaderBg : null };
    }
}
