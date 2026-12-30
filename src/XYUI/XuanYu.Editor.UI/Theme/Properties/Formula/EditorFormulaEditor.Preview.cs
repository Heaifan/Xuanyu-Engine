using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildPreviewPanel()
    {
        var bottom = new Grid { ColumnDefinitions = new("3*,2*"), ColumnSpacing = EditorSpacing.Md, MinWidth = 0 };
        _preview.HorizontalContentAlignment = HorizontalAlignment.Center;
        _preview.VerticalContentAlignment = VerticalAlignment.Center;
        var math = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(math, SectionLabel("数学预览"), 0);
        EditorPropertyChoices.Place(math, new ScrollViewer
        {
            Content = _preview, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        }, 0, 1);
        var trial = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        var header = new Grid { ColumnDefinitions = new("*,Auto") };
        EditorPropertyChoices.Place(header, SectionLabel("实时试算"), 0);
        EditorPropertyChoices.Place(header, EditorPropertyChoices.Button("检查 / 试算",
            _deferMissingValues ? "检查变量引用，已有值时试算" : "使用当前模型试算", Preview), 1);
        var result = new Border
        {
            Background = EditorTheme.PanelHeaderBg,
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm),
            Child = _feedback
        };
        _feedback.FontSize = EditorFontStyles.Body;
        _feedback.FontWeight = FontWeight.SemiBold;
        EditorPropertyChoices.Place(trial, header, 0);
        EditorPropertyChoices.Place(trial, new ScrollViewer { Content = result }, 0, 1);
        EditorPropertyChoices.Place(bottom, PanelFrame(math), 0);
        EditorPropertyChoices.Place(bottom, PanelFrame(trial), 1);
        return bottom;
    }

    private static Border PanelFrame(Control child) => new()
    {
        Child = child,
        Background = EditorTheme.PanelBg,
        Padding = new Thickness(EditorSpacing.Md),
        BorderBrush = EditorTheme.Border,
        BorderThickness = new Thickness(1),
        CornerRadius = EditorControlStyles.Radius
    };
}
