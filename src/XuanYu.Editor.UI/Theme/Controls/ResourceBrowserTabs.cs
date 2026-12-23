using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed class ResourceBrowserTabs : Grid
{
    private readonly Button[] _buttons;
    private readonly Action<int> _select;

    internal ResourceBrowserTabs(IReadOnlyList<string> labels, Action<int> select)
    {
        if (labels.Count == 0) throw new ArgumentException("至少需要一个资源页签。", nameof(labels));
        _select = select;
        _buttons = new Button[labels.Count];
        for (int i = 0; i < labels.Count; i++) ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnSpacing = 0;
        for (int i = 0; i < labels.Count; i++)
        {
            int index = i;
            var button = new Button { Content = labels[i] };
            EditorControlStyles.ApplyButton(button);
            button.Height = button.MinHeight = 28; button.MinWidth = 0; button.Padding = new Thickness(6, 0);
            button.CornerRadius = new CornerRadius(0); button.BorderThickness = new Thickness(0, 0, 0, 2);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.Click += (_, _) => _select(index);
            _buttons[i] = button; Grid.SetColumn(button, i); Children.Add(button);
        }
        SetVisibleCount(labels.Count);
    }

    internal Button[] Buttons => _buttons;
    internal Button this[int index] => _buttons[index];

    internal void SetVisibleCount(int count)
    {
        count = Math.Clamp(count, 1, _buttons.Length);
        for (int i = 0; i < _buttons.Length; i++)
        {
            bool visible = i < count;
            ColumnDefinitions[i].Width = visible ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            _buttons[i].IsVisible = visible;
        }
    }

    internal void Select(int index)
    {
        if ((uint)index >= (uint)_buttons.Length || !_buttons[index].IsVisible) return;
        for (int i = 0; i < _buttons.Length; i++)
        {
            var button = _buttons[i]; bool active = i == index;
            button.Background = EditorTheme.PanelBg;
            button.Foreground = active ? EditorTheme.Accent : EditorTheme.TextSub;
            button.BorderBrush = active ? EditorTheme.Accent : EditorTheme.Border;
            button.Resources["ButtonBackgroundPointerOver"] = EditorTheme.Hover;
            button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
            button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        }
    }
}