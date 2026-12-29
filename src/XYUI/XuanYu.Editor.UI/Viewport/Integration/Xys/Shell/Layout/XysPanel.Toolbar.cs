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
        Data = EditorSvgGeometry.Parse(geometry), Width = 16, Height = 16, Stretch = Stretch.Uniform,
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
        return EditorIconGlyphs.Create(geometry, size, foreground);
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
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            Children = { icon, text } };
        EditorToolStyles.TrackGlyph(button);
        return button;
    }
    private Control BuildFileCommands()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        void Add(string tip, string label, string geometry, Action action)
        {
            var button = Command("", action, tip);
            EditorToolStyles.Configure(button, tip, geometry, label, toolbar: true);
            bar.Children.Add(button);
        }
        Add("打开 JSON", "打开", EditorIconPaths.Open, () => _ = OpenAsync());
        Add("保存 Ctrl+S", "保存", EditorIconPaths.Save, () => _ = SaveAsync(false));
        Add("另存为", "另存为", EditorIconPaths.SaveAs, () => _ = SaveAsync(true));
        Add("批量导入", "导入", EditorIconPaths.Import, ShowImport);
        Add("撤销 Ctrl+Z", "撤销", EditorIconPaths.Undo, () => History(false));
        Add("重做 Ctrl+Y", "重做", EditorIconPaths.Redo, () => History(true));
        return bar;
    }
    private Control BuildSource() => _source.BuildView(_sourceFeedback, _sourcePosition, () => Run(() => { if (FlushSource()) SyncSource(); }),
        () => { SyncSource(); Refresh(false); }, Status);
}