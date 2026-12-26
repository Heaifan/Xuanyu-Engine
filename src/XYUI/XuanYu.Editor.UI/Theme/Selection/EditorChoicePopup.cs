using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed record EditorChoiceOption(string Label, string? Detail, Action Select, bool IsCommand = false, string IconPath = EditorIconPaths.File);

internal sealed partial class EditorChoicePopup
{
    private readonly Flyout _flyout = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
    private readonly ListBox _list = new() { MaxHeight = EditorSelectionStyles.DropDownHeight };
    private readonly TextBox _search = new() { PlaceholderText = "搜索名称、详情…" };
    private readonly IReadOnlyList<EditorChoiceOption> _options;
    private readonly string? _current;
    private readonly string _emptyHint;
    private readonly Control _anchor;
    private readonly TextBlock _count = new() { Foreground = EditorTheme.TextSub, FontSize = 10 };
    private readonly TextBlock _empty = new() { Margin = new Thickness(8, 4), Foreground = EditorTheme.TextSub };

    internal static void Show(Control anchor, IReadOnlyList<EditorChoiceOption> options, string? current, string emptyHint)
        => new EditorChoicePopup(anchor, options, current, emptyHint).Open();

    private EditorChoicePopup(Control anchor, IReadOnlyList<EditorChoiceOption> options, string? current, string emptyHint)
    {
        _anchor = anchor; _options = options; _current = current; _emptyHint = emptyHint;
    }

    private void Open()
    {
        var body = new StackPanel { Width = 340, Spacing = 8 };
        body.Children.Add(CreateHeader()); body.Children.Add(_search); body.Children.Add(_count);
        body.Children.Add(_list); body.Children.Add(_empty);
        body.Children.Add(new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 6, 0, 0), Child = new TextBlock { Text = "↑ ↓ 选择   Enter 确认   Esc 关闭", FontSize = 10, Foreground = EditorTheme.TextSub } });
        _search.TextChanged += (_, _) => Refresh();
        _search.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && _list.SelectedItem is ListBoxItem { Tag: EditorChoiceOption option })
            { e.Handled = true; Choose(option); return; }
            if (e.Key != Key.Down || _list.Items.Count == 0) return;
            _list.Focus(); if (_list.SelectedIndex < 0) _list.SelectedIndex = 0; e.Handled = true;
        };
        _list.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || _list.SelectedItem is not ListBoxItem { Tag: EditorChoiceOption option }) return;
            e.Handled = true; Choose(option);
        };
        Refresh(); _flyout.Content = body;
        body.AttachedToVisualTree += (_, _) =>
        {
            if (body.FindAncestorOfType<FlyoutPresenter>() is not { } presenter) return;
            presenter.Background = EditorTheme.PanelBg;
            presenter.BorderBrush = EditorTheme.Border;
            presenter.BorderThickness = new Thickness(1);
            presenter.Padding = new Thickness(10);
        };
        _anchor.DetachedFromVisualTree += OnDetached;
        _flyout.Closed += (_, _) => _anchor.DetachedFromVisualTree -= OnDetached;
        _flyout.ShowAt(_anchor);
    }

    private void OnDetached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e) => _flyout.Hide();

    private void Refresh()
    {
        _list.Items.Clear();
        string query = _search.Text?.Trim() ?? "";
        foreach (var option in _options.Where(o => o.IsCommand || o.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            o.Detail?.Contains(query, StringComparison.OrdinalIgnoreCase) == true))
        {
            var item = CreateItem(option);
            _list.Items.Add(item);
            if (!option.IsCommand && option.Label == _current) _list.SelectedItem = item;
        }
        _count.Text = $"可用选项 · {_list.Items.Count} 项";
        _empty.IsVisible = _list.Items.Count == 0;
        _empty.Text = query.Length == 0 ? _emptyHint : "没有匹配项";
        _list.IsVisible = !_empty.IsVisible;
        if (_list.SelectedIndex < 0 && _list.Items.Count > 0) _list.SelectedIndex = 0;
    }

    private void Choose(EditorChoiceOption option)
    {
        _flyout.Hide(); option.Select();
    }
}