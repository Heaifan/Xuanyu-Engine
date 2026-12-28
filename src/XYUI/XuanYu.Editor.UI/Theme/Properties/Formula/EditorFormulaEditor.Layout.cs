using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildEditorLayout()
    {
        var root = new Grid { RowDefinitions = new("*,Auto"), RowSpacing = EditorSpacing.Md, ClipToBounds = true };
        var workspace = new Grid { ColumnDefinitions = new("300,*"), ColumnSpacing = EditorSpacing.Md, MinHeight = 0, ClipToBounds = true };
        workspace.ColumnDefinitions[0].MinWidth = 280;
        workspace.ColumnDefinitions[1].MinWidth = 360;
        EditorPropertyChoices.Place(workspace, BuildLibrary(), 0);

        var editor = new Grid { RowDefinitions = new("Auto,*,Auto,Auto,Auto"), RowSpacing = EditorSpacing.Sm, MinHeight = 0, ClipToBounds = true };
        EditorPropertyChoices.Place(editor, SectionLabel("表达式编辑"), 0);
        _expression.MinHeight = 140;
        _expression.MaxHeight = 260;
        _expression.HorizontalAlignment = HorizontalAlignment.Stretch;
        _expression.VerticalAlignment = VerticalAlignment.Stretch;
        EditorPropertyChoices.Place(editor, _expression, 0, 1);
        EditorPropertyChoices.Place(editor, new ScrollViewer { Content = _suggestions, MaxHeight = 64 }, 0, 2);
        var insert = new Expander { Header = "插入运算符与变量", IsExpanded = false, Content = BuildInsertBar() };
        Grid.SetRow(insert, 3);
        editor.Children.Add(insert);
        EditorPropertyChoices.Place(editor, BuildAdvancedPanel(), 0, 4);
        EditorPropertyChoices.Place(workspace, editor, 1);
        root.Children.Add(workspace);
        var preview = BuildPreviewPanel();
        Grid.SetRow(preview, 1);
        root.Children.Add(preview);
        return root;
    }

    private Control BuildPreviewPanel()
    {
        _preview.HorizontalContentAlignment = HorizontalAlignment.Center;
        _preview.VerticalContentAlignment = VerticalAlignment.Center;
        var preview = new StackPanel { Spacing = EditorSpacing.Xs };
        preview.Children.Add(SectionLabel("数学预览"));
        preview.Children.Add(new Border
        {
            Background = EditorTheme.PanelHeaderBg,
            Padding = new Thickness(EditorSpacing.Sm),
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius,
            Child = new ScrollViewer { Content = _preview, MinHeight = 64, MaxHeight = 100,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }
        });
        var status = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Sm };
        _feedback.VerticalAlignment = VerticalAlignment.Center;
        EditorPropertyChoices.Place(status, _feedback, 0);
        EditorPropertyChoices.Place(status, EditorPropertyChoices.Button("检查 / 试算",
            _deferMissingValues ? "检查变量引用，已有值时试算" : "使用当前模型试算", Preview), 1);
        preview.Children.Add(status);
        return new Border { Child = preview, Background = EditorTheme.PanelBg,
            Padding = new Thickness(EditorSpacing.Md), BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius };
    }

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text, FontFamily = EditorFontStyles.Ui, FontWeight = FontWeight.SemiBold,
        Foreground = EditorTheme.TextMain, FontSize = EditorFontStyles.Secondary
    };
}
