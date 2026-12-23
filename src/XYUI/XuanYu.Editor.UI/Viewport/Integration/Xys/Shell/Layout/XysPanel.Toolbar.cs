using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static Path ToolGlyph(string geometry) => new()
    {
        Data = StreamGeometry.Parse(geometry), Width = 16, Height = 16, Stretch = Stretch.Uniform,
        Stroke = EditorTheme.TextSub, StrokeThickness = 1.3, Fill = Brushes.Transparent,
        VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
    };
    private static Control CommandGlyph(string geometry, bool compact, IBrush? foreground)
    {
        double size = compact ? 18 : 16;
        // A fixed icon slot keeps the thin minus centered instead of stretching its path bounds.
        if (geometry == "M3 7 H13 V9 H3 Z")
            return new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false, Children = { new Border { Width = size - 4, Height = 2,
                    CornerRadius = new CornerRadius(1), Background = foreground,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } };
        var icon = ToolGlyph(geometry); icon.Stroke = foreground; icon.Width = icon.Height = size; return icon;
    }
    private static void CompactCommand(Button button, double horizontalPadding)
    {
        button.Height = button.MinHeight = 28; button.MinWidth = 0;
        button.Padding = new Thickness(horizontalPadding,0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
    }
    private static Button IconCommand(string tip, string geometry, Action action, bool compact = false)
    {
        var button = Command("", action, tip); button.Width = 28; button.Padding = new Thickness(4,0);
        if (compact) CompactCommand(button, 4);
        button.Content = CommandGlyph(geometry, compact, button.Foreground);
        EditorToolStyles.TrackGlyph(button);
        return button;
    }
    private static Button LabeledCommand(string label, string geometry, Action action, bool compact = false)
    {
        var button = Command(label, action); var icon = CommandGlyph(geometry, compact, button.Foreground);
        if (compact) CompactCommand(button, 6);
        var text = new TextBlock { Text = label, Foreground = button.Foreground, VerticalAlignment = VerticalAlignment.Center, FontSize = compact ? 12 : 13 };
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = compact ? 4 : 6,
            Children = { icon, text } };
        EditorToolStyles.TrackGlyph(button);
        return button;
    }
    private Control BuildFileCommands()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        void Add(string tip, string geometry, Action action) => bar.Children.Add(IconCommand(tip, geometry, action));
        Add("打开 JSON", "M1 4 H6 L8 6 H15 L12 14 H1 Z M1 4 V2 H7 L9 4 H14 V6", () => _ = OpenAsync());
        Add("保存 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", () => _ = SaveAsync(false));
        Add("另存为", "M2 2 H11 L14 5 V14 H2 Z M5 5 H10 M5 8 H9 M9 14 L14 9", () => _ = SaveAsync(true));
        Add("批量导入", "M2 7 V14 H14 V7 M8 1 V10 M4 6 L8 10 12 6", ShowImport);
        Add("撤销 Ctrl+Z", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => History(false));
        Add("重做 Ctrl+Y", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => History(true));
        return bar;
    }
    private Control BuildSource() => new EditorJsonSourceView(_source, _sourceFeedback, _sourcePosition,
        "当前 XYS 文档", () => Run(() => { if (FlushSource()) SyncSource(); }),
        () => { SyncSource(); Refresh(false); }, Status);
}