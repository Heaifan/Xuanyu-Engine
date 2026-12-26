using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;

namespace XuanYu.Editor.UI.Right;

public sealed partial class RightPropertyGroup : StackPanel
{
    private readonly StackPanel _rows = new() { Spacing = 0 };
    private readonly ContentControl _arrow = EditorInspectorStyles.Arrow();
    private readonly Func<string, int, Control>? _iconFactory;
    private readonly Button _toggle;
    private readonly DispatcherTimer _highlightTimer = new() { Interval = TimeSpan.FromMilliseconds(900) };
    public event Action<bool>? ExpandedChanged;
    internal StackPanel Rows => _rows;

    public RightPropertyGroup(string title, Func<string, int, Control>? iconFactory = null)
    {
        _iconFactory = iconFactory;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        _toggle = EditorInspectorStyles.Heading(title, _arrow);
        _toggle.Click += (_, _) => SetExpanded(!_rows.IsVisible);
        Margin = new Thickness(EditorSpacing.InspectorPadding, 4);
        var content = new StackPanel { Children = { _toggle, _rows } };
        Children.Add(new Border
        {
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4), ClipToBounds = true, Child = content
        });
        _highlightTimer.Tick += (_, _) =>
        {
            _highlightTimer.Stop();
            _toggle.Background = EditorTheme.PanelHeaderBg;
        };
        SetExpanded(true);
    }

    public void SetExpanded(bool expanded)
    {
        _rows.IsVisible = expanded;
        EditorInspectorStyles.SetArrow(_arrow, expanded, _iconFactory);
        ExpandedChanged?.Invoke(expanded);
    }

    internal void Reveal()
    {
        SetExpanded(true);
        _toggle.Background = EditorTheme.AccentSoft;
        _highlightTimer.Stop();
        _highlightTimer.Start();
        Dispatcher.UIThread.Post(() => this.BringIntoView(), DispatcherPriority.Loaded);
    }
}