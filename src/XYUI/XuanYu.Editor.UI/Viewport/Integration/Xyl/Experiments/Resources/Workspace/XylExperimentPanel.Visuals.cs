using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static Button ExperimentTool(string title, string path, Action action, bool iconOnly = false, IBrush? accent = null, bool toolbar = false)
    {
        var button = new Button();
        if (toolbar) TopToolRow.ConfigureCompactTool(button, title, path, toolbar: true);
        else
        {
            TopToolRow.ConfigureCompactTool(button, title, path);
            var content = (StackPanel)button.Content!;
            content.Orientation = Orientation.Horizontal; content.Spacing = EditorSpacing.Xs;
            content.Children[1].IsVisible = !iconOnly;
            button.Height = button.MinHeight = 28; button.MinWidth = 0;
            button.Width = iconOnly ? 28 : double.NaN;
            button.Padding = iconOnly ? new Thickness(0) : new Thickness(7, 2);
        }
        if (accent is not null) { button.Foreground = accent; button.BorderBrush = accent; }
        ToolTip.SetTip(button, title); button.Click += (_, _) => action(); return button;
    }
    private static Control EmptyMaterial(bool model)
    {
        var colors = model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
        var icon = new Border { Width = 34, Height = 34, Background = colors.Header,
            CornerRadius = EditorControlStyles.Radius, Child = LeftSvgIcon.Create(model ? "Types/xyl-model" : "Types/xyl-object", 20) };
        var title = Label(model ? "尚未添加模型" : "尚未添加对象");
        title.Foreground = colors.Accent; title.FontWeight = FontWeight.SemiBold;
        var detail = Label(model ? "从 LEFT 拖入模型，或使用添加按钮。" : "从 LEFT 拖入对象，也可直接运行模型。");
        detail.FontSize = 11;
        var row = new Grid { ColumnDefinitions = new("42,*"), ColumnSpacing = EditorSpacing.Md };
        Place(row, icon, 0, 0); Place(row, new StackPanel { Spacing = EditorSpacing.Xs, Children = { title, detail } }, 0, 1);
        return new Border { Margin = new Thickness(EditorSpacing.Xs), Padding = new Thickness(EditorSpacing.Sm), Background = XylExperimentPalette.Zebra,
            BorderBrush = colors.Border, BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, Child = row };
    }
    private static Control PortColumn(string title, IEnumerable<string> ports, IBrush accent, IBrush background)
    {
        var caption = Label(title); caption.Foreground = accent; caption.FontWeight = FontWeight.SemiBold; caption.FontSize = 11;
        var body = new StackPanel { Spacing = EditorSpacing.Micro, Children = { caption } };
        foreach (string port in ports)
        {
            var text = Label(port); text.Foreground = EditorTheme.TextMain; text.FontSize = 12;
            var row = new Grid { ColumnDefinitions = new("9,*"), ColumnSpacing = EditorSpacing.Xs };
            Place(row, new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = accent,
                VerticalAlignment = VerticalAlignment.Center }, 0, 0);
            Place(row, text, 0, 1); body.Children.Add(row);
        }
        return new Border { Background = background, Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs),
            CornerRadius = EditorControlStyles.Radius, Child = body };
    }
    private string AssetPath(Guid id)
    {
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        return resources.XylObjectFiles().Concat(resources.XylModelFiles()).FirstOrDefault(path => resources.ReadIdentity(path) == id) ?? throw new InvalidOperationException("原资产已不存在。");
    }
    private TextBox Field(string value, Action<string> commit)
    {
        var field = new TextBox { Text = value, MinWidth = 0, Height = 28, MinHeight = 0, Padding = new Thickness(5, 2) };
        void Save() { if (field.Text != value) Run(() => Edit(() => commit(field.Text ?? ""))); }
        field.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Save(); e.Handled = true; } };
        return field;
    }
}