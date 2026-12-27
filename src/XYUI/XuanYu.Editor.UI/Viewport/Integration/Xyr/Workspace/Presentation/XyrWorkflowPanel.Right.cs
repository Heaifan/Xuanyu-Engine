using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly ContentControl _rightContent = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly Button[] _rightButtons = [new(), new(), new()];
    private Control[] _rightViews = [];
    private int _rightMode;

    private Control BuildRight(Control palette)
    {
        _rightViews = [palette, BuildSource(), EditorInspectorStyles.Scroll(_inspector)];
        var grid = new Grid { RowDefinitions = new("Auto,*"), Background = EditorTheme.PanelBg };
        var bar = new Grid { ColumnDefinitions = new("*,*,*"), ColumnSpacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Xs) };
        string[] names = ["积木库", "JSON", "检查器"];
        string[] icons = ["M1 2H7V7H1Z M9 2H15V7H9Z M1 9H7V14H1Z M9 9H15V14H9Z",
            "M5 2L2 5V7L1 8L2 9V11L5 14 M11 2L14 5V7L15 8L14 9V11L11 14",
            "M2 3H14 M2 8H14 M2 13H14 M5 1V5 M11 6V10 M7 11V15"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i; var button = _rightButtons[i];
            EditorToolStyles.Configure(button, names[i], icons[i]);
            button.HorizontalAlignment = HorizontalAlignment.Stretch; button.Padding = new Thickness(2, 0);
            button.Click += (_, _) => Run(() => SwitchRight(index)); Place(bar, button, i);
        }
        grid.Children.Add(new Border { Child = bar, Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });
        Grid.SetRow(_rightContent, 1); grid.Children.Add(_rightContent);
        ShowRight(0); return grid;
    }
    private void SwitchRight(int mode)
    {
        FlushInline();
        if (_rightMode == 1 && mode != 1) RequireSourceClean();
        ShowRight(mode);
        if (mode == 1) LocateSource();
    }
    private void ShowRight(int mode)
    {
        _rightMode = mode; _rightContent.Content = _rightViews[mode];
        for (int i = 0; i < _rightButtons.Length; i++) EditorToolStyles.Paint(_rightButtons[i], i == mode);
    }
}