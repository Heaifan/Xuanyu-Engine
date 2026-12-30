using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildEditorLayout()
    {
        var root = new Grid { RowDefinitions = new("*,104"), RowSpacing = EditorSpacing.Md, MinHeight = 0 };
        var workspace = new Grid { ColumnDefinitions = new("276,*"), ColumnSpacing = EditorSpacing.Md, MinWidth = 0 };
        workspace.SizeChanged += (_, _) =>
            workspace.ColumnDefinitions[0].Width = new GridLength(Math.Clamp(workspace.Bounds.Width * 0.34, 230, 340));
        EditorPropertyChoices.Place(workspace, BuildLibrary(), 0);
        EditorPropertyChoices.Place(workspace, BuildExpressionPane(), 1);
        root.SizeChanged += (_, _) =>
            root.RowDefinitions[1].Height = new GridLength(Math.Clamp(104 + (root.Bounds.Height - 550) * 0.18, 104, 180));
        root.Children.Add(workspace);
        EditorPropertyChoices.Place(root, BuildPreviewPanel(), 0, 1);
        return root;
    }

    private Control BuildExpressionPane()
    {
        var editor = new Grid { RowDefinitions = new("Auto,*,Auto,Auto"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        var header = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = EditorSpacing.Md };
        EditorPropertyChoices.Place(header, SectionLabel("表达式编辑"), 0);
        var output = new Border
        {
            Background = EditorTheme.AccentSoft,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro),
            Child = new TextBlock
            {
                Text = _boolean switch { true => "布尔输出", false => "数值输出", _ => "自动判断" },
                Foreground = EditorButtonPalette.SelectedForeground,
                FontFamily = EditorFontStyles.Ui,
                FontSize = EditorFontStyles.Caption,
                FontWeight = FontWeight.SemiBold
            }
        };
        EditorPropertyChoices.Place(header, output, 1);
        _windowActions.VerticalAlignment = VerticalAlignment.Center;
        EditorPropertyChoices.Place(header, _windowActions, 2);
        EditorPropertyChoices.Place(editor, header, 0);
        _expression.VerticalAlignment = VerticalAlignment.Stretch;
        _expression.TextArea.TextView.Margin = new Thickness(10, 0);
        var sourceView = _expression.BuildView(_editorStatus, _editorPosition, message =>
        {
            _editorStatus.Text = message;
            _editorStatus.Foreground = EditorTheme.Error;
        });
        sourceView.MinHeight = 0;
        sourceView.HorizontalAlignment = HorizontalAlignment.Stretch;
        sourceView.VerticalAlignment = VerticalAlignment.Stretch;
        EditorPropertyChoices.Place(editor, sourceView, 0, 1);
        EditorPropertyChoices.Place(editor, new ScrollViewer
        {
            Content = _suggestions,
            Height = 34,
            MinHeight = 34,
            MaxHeight = 34,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        }, 0, 2);
        var tools = BuildTools();
        editor.SizeChanged += (_, _) => tools.MaxHeight = Math.Max(48, editor.Bounds.Height * 0.42);
        EditorPropertyChoices.Place(editor, tools, 0, 3);
        return editor;
    }

}
