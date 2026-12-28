using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildVariables()
    {
        var categoryButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        var search = new TextBox { PlaceholderText = "搜索变量名称" };
        var rows = new StackPanel { Spacing = EditorSpacing.Xs };
        var count = new TextBlock { Foreground = EditorTheme.TextSub, FontSize = EditorFontStyles.Caption };
        var selectedCategory = "全部";
        string? selectedName = null;
        var painters = new List<Action>();

        var headings = new Grid { ColumnDefinitions = new("*,64,Auto"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "变量名", Foreground = EditorTheme.TextSub }, 0);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "类型", Foreground = EditorTheme.TextSub }, 1);
        EditorPropertyChoices.Place(headings, new TextBlock { Text = "当前值", Foreground = EditorTheme.TextSub }, 2);

        string TypeOf(string name)
        {
            if (!_variables.TryGetValue(name, out var value)) return "待运行";
            return value.IsBoolean ? "布尔" : "数值";
        }

        string ValueOf(string name)
        {
            if (!_variables.TryGetValue(name, out var value)) return "待计算";
            return value.IsBoolean
                ? (value.AsBoolean() ? "true" : "false")
                : value.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        string[] Categories()
        {
            var categories = new List<string> { "全部" };
            if (_variableNames.Any(name => TypeOf(name) == "数值")) categories.Add("数值");
            if (_variableNames.Any(name => TypeOf(name) == "布尔")) categories.Add("布尔");
            if (_variableNames.Any(name => _variables.ContainsKey(name))) categories.Add("当前可用");
            if (_variableNames.Any(name => !_variables.ContainsKey(name))) categories.Add("待运行");
            return categories.ToArray();
        }

        void PaintCategories()
        {
            foreach (var button in categoryButtons.Children.OfType<Button>())
            {
                bool selected = Equals(button.Content?.ToString(), selectedCategory);
                button.Background = selected ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
                button.Foreground = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
                button.BorderBrush = selected ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
                button.FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal;
                button.Height = 26;
            }
        }

        void Refresh()
        {
            rows.Children.Clear();
            painters.Clear();
            string query = search.Text?.Trim() ?? "";
            var names = _variableNames.Where(name =>
            {
                bool categoryMatch = selectedCategory switch
                {
                    "数值" => TypeOf(name) == "数值",
                    "布尔" => TypeOf(name) == "布尔",
                    "当前可用" => _variables.ContainsKey(name),
                    "待运行" => !_variables.ContainsKey(name),
                    _ => true
                };
                return categoryMatch && name.Contains(query, StringComparison.OrdinalIgnoreCase);
            }).ToArray();
            count.Text = $"{names.Length} / {_variableNames.Count} 个变量";

            if (names.Length == 0)
            {
                rows.Children.Add(new Border
                {
                    Background = EditorTheme.PanelBg,
                    BorderBrush = EditorTheme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = EditorControlStyles.Radius,
                    Padding = new Thickness(EditorSpacing.Md),
                    Child = new TextBlock
                    {
                        Text = _variableNames.Count == 0 ? "暂无变量" : "没有匹配的变量，请调整搜索或分类",
                        Foreground = EditorTheme.TextSub,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.Wrap
                    }
                });
                return;
            }

            foreach (string name in names)
            {
                var frame = new Border
                {
                    Background = EditorTheme.PanelBg,
                    BorderBrush = EditorTheme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = EditorControlStyles.RadiusCompact,
                    Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs)
                };
                var columns = new Grid { ColumnDefinitions = new("*,64,Auto"), ColumnSpacing = EditorSpacing.Sm };
                EditorPropertyChoices.Place(columns, new TextBlock
                {
                    Text = name,
                    Foreground = EditorTheme.TextMain,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }, 0);
                EditorPropertyChoices.Place(columns, new TextBlock
                {
                    Text = TypeOf(name),
                    Foreground = EditorTheme.TextSub,
                    VerticalAlignment = VerticalAlignment.Center
                }, 1);
                EditorPropertyChoices.Place(columns, new TextBlock
                {
                    Text = ValueOf(name),
                    Foreground = EditorTheme.TextSub,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Right
                }, 2);

                frame.Child = columns;
                var button = new Button
                {
                    Content = frame,
                    Padding = new Thickness(0),
                    MinHeight = 48,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Focusable = true,
                    IsTabStop = true,
                    Background = Brushes.Transparent,
                    BorderBrush = Brushes.Transparent
                };
                int clickCount = 0;
                IPointer? pointer = null;
                Point start = default;
                bool dragged = false;

                void Paint()
                {
                    bool active = selectedName == name || button.IsPointerOver || button.IsFocused;
                    frame.Background = active ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
                    frame.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
                    frame.BorderThickness = new Thickness(active ? 1.5 : 1);
                }

                button.PointerPressed += (_, e) =>
                {
                    if (!e.GetCurrentPoint(button).Properties.IsLeftButtonPressed) return;
                    button.Focus();
                    selectedName = name;
                    clickCount = e.ClickCount;
                    foreach (var paint in painters) paint();
                    pointer = e.Pointer;
                    start = e.GetPosition(button);
                    dragged = false;
                    pointer.Capture(button);
                    Paint();
                    e.Handled = true;
                };
                button.PointerMoved += (_, e) =>
                {
                    if (pointer != e.Pointer) return;
                    var delta = e.GetPosition(button) - start;
                    if (!dragged && delta.X * delta.X + delta.Y * delta.Y >= 25) dragged = true;
                    e.Handled = true;
                };
                button.PointerReleased += (_, e) =>
                {
                    if (pointer != e.Pointer) return;
                    bool wasDragged = dragged;
                    bool doubleClick = clickCount >= 2;
                    Point expressionPoint = e.GetPosition(_expression);
                    pointer.Capture(null);
                    pointer = null;
                    dragged = false;
                    if (wasDragged)
                    {
                        if (new Rect(_expression.Bounds.Size).Contains(expressionPoint))
                        {
                            _expression.Focus();
                            Insert(name);
                        }
                    }
                    else if (doubleClick)
                    {
                        Insert(name);
                    }
                    Paint();
                    e.Handled = true;
                };
                button.KeyDown += (_, e) =>
                {
                    if (e.Key == Key.Enter)
                    {
                        Insert(name);
                        e.Handled = true;
                    }
                };
                button.PointerCaptureLost += (_, _) =>
                {
                    pointer = null;
                    dragged = false;
                    Paint();
                };
                button.PointerEntered += (_, _) => Paint();
                button.PointerExited += (_, _) => Paint();
                button.GotFocus += (_, _) => Paint();
                button.LostFocus += (_, _) => Paint();

                painters.Add(Paint);
                rows.Children.Add(button);
            }
            PaintCategories();
        }

        foreach (string category in Categories())
        {
            var button = EditorPropertyChoices.Button(category, "筛选 " + category + " 变量", () =>
            {
                selectedCategory = category;
                PaintCategories();
                Refresh();
            });
            button.Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro);
            categoryButtons.Children.Add(button);
        }

        search.TextChanged += (_, _) => Refresh();
        var panel = new Grid { RowDefinitions = new("Auto,Auto,Auto,Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(panel, search, 0);
        EditorPropertyChoices.Place(panel, categoryButtons, 0, 1);
        EditorPropertyChoices.Place(panel, count, 0, 2);
        EditorPropertyChoices.Place(panel, headings, 0, 3);
        EditorPropertyChoices.Place(panel, new ScrollViewer
        {
            Content = rows,
            MinHeight = 0,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        }, 0, 4);
        Refresh();
        return panel;
    }
}