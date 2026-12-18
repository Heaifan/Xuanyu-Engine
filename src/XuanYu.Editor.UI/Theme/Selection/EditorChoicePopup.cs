using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed record EditorChoiceOption(string Label, string? Detail, Action Select, bool IsCommand = false);

internal sealed class EditorChoicePopup
{
    private readonly Flyout _flyout = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
    private readonly ListBox _list = new() { MaxHeight = EditorSelectionStyles.DropDownHeight };
    private readonly TextBox _search = new() { PlaceholderText = "搜索名称…" };
    private readonly IReadOnlyList<EditorChoiceOption> _options;
    private readonly string? _current;
    private readonly string _emptyHint;
    private readonly Control _anchor;
    private readonly TextBlock _empty = new() { Margin = new Thickness(8, 4), Foreground = EditorTheme.TextSub };

    internal static void Show(Control anchor, IReadOnlyList<EditorChoiceOption> options, string? current, string emptyHint)
        => new EditorChoicePopup(anchor, options, current, emptyHint).Open();

    private EditorChoicePopup(Control anchor, IReadOnlyList<EditorChoiceOption> options, string? current, string emptyHint)
    {
        _anchor = anchor; _options = options; _current = current; _emptyHint = emptyHint;
    }

    private void Open()
    {
        var body = new StackPanel { Width = Math.Max(80, _anchor.Bounds.Width - 12), Spacing = 4 };
        if (_options.Count > 8) body.Children.Add(_search);
        body.Children.Add(_list); body.Children.Add(_empty);
        _search.TextChanged += (_, _) => Refresh();
        _search.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Down || _list.Items.Count == 0) return;
            _list.Focus(); if (_list.SelectedIndex < 0) _list.SelectedIndex = 0; e.Handled = true;
        };
        _list.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || _list.SelectedItem is not ListBoxItem { Tag: EditorChoiceOption option }) return;
            e.Handled = true; Choose(option);
        };
        Refresh(); _flyout.Content = body;
        _anchor.DetachedFromVisualTree += OnDetached;
        _flyout.Closed += (_, _) => _anchor.DetachedFromVisualTree -= OnDetached;
        _flyout.ShowAt(_anchor);
    }

    private void OnDetached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e) => _flyout.Hide();

    private void Refresh()
    {
        _list.Items.Clear();
        string query = _search.Text?.Trim() ?? "";
        foreach (var option in _options.Where(o => o.IsCommand || o.Label.Contains(query, StringComparison.OrdinalIgnoreCase)))
        {
            var item = CreateItem(option);
            _list.Items.Add(item);
            if (!option.IsCommand && option.Label == _current) _list.SelectedItem = item;
        }
        _empty.IsVisible = _list.Items.Count == 0;
        _empty.Text = query.Length == 0 ? _emptyHint : "没有匹配项";
        _list.IsVisible = !_empty.IsVisible;
    }

    private ListBoxItem CreateItem(EditorChoiceOption option)
    {
        bool current = !option.IsCommand && option.Label == _current;
        var label = new TextBlock { Text = option.Label, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };
        var row = new Grid { ColumnDefinitions = new("*,16") };
        row.Children.Add(label);
        if (current)
        {
            var check = new PathIcon { Data = Geometry.Parse("M0 4 L2 2 L5 5 L10 0 L12 2 L5 9 Z"),
                Width = 12, Height = 12, Foreground = EditorTheme.Accent };
            Grid.SetColumn(check, 1); row.Children.Add(check);
        }
        var item = new ListBoxItem { Content = row, Tag = option, MinHeight = EditorSelectionStyles.ItemHeight,
            Padding = new Thickness(8, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        if (option.Detail is not null) ToolTip.SetTip(item, option.Detail);
        item.Tapped += (_, e) => { e.Handled = true; Choose(option); };
        return item;
    }

    private void Choose(EditorChoiceOption option)
    {
        _flyout.Hide(); option.Select();
    }
}