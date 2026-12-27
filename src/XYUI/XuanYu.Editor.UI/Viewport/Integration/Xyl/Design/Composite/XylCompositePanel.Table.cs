using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private readonly List<(string[] Path, Border Row)> _selectionRows = [];
    private Dictionary<Guid, IXylExecutableModel> _models = [];
    private void RebuildRows()
    {
        _rows.Children.Clear(); _selectionRows.Clear();
        var assets = Definition.Steps.Where(s => s.InlineFormula is null).Select(s => s.ModelId).Distinct()
            .ToDictionary(id => id, id => ResourcesOfModel.LoadXylModel(id));
        _models = Definition.Steps.ToDictionary(s => s.Id, s => s.ResolveModel(id => assets[id]));
        var info = new StackPanel { Spacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Md) };
        info.Children.Add(Selectable(["name"], new TextBlock { Text = Definition.Name, FontWeight = FontWeight.SemiBold }));
        info.Children.Add(Selectable(["description"], new TextBlock { Text = Definition.Description, TextWrapping = TextWrapping.Wrap }));
        _rows.Children.Add(Section("模型信息", Button("编辑", EditInfo), info));
        BuildParameters(); BuildSteps(); BuildOutputs();
    }
    private static Border Section(string title, Control? action, Control body)
    {
        var head = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs) };
        head.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        if (action is not null) Place(head, 1, 0, action);
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius,
            Child = new StackPanel { Children = { new Border { Background = EditorTheme.PanelHeaderBg, Child = head }, body } } };
    }
    private Border Selectable(string[] path, Control content)
    {
        var row = new Border { Child = content, Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = EditorTheme.Border };
        row.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        { if (e.GetCurrentPoint(row).Properties.IsLeftButtonPressed) Reveal(path); }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        _selectionRows.Add((path, row)); return row;
    }
    private void PaintSelection(string[] path, bool scroll)
    {
        var selected = _selectionRows.Where(r => path.Length >= r.Path.Length && path.Take(r.Path.Length).SequenceEqual(r.Path))
            .OrderByDescending(r => r.Path.Length).FirstOrDefault().Row;
        if (selected is null && path.Length >= 2)
            selected = _selectionRows.FirstOrDefault(r => r.Path.Length >= 2 && r.Path.Take(2).SequenceEqual(path.Take(2))).Row;
        foreach (var (_, row) in _selectionRows) row.Background = ReferenceEquals(selected, row) ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
        if (scroll && selected is not null) Dispatcher.UIThread.Post(() => selected.BringIntoView(), DispatcherPriority.Loaded);
    }
    private static Control Row(string text, params Control[] controls)
    {
        var grid = new Grid { ColumnDefinitions = new(string.Join(",", new[] { "*" }.Concat(controls.Select(_ => "Auto")))), ColumnSpacing = EditorSpacing.Xs };
        grid.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        for (int i = 0; i < controls.Length; i++) Place(grid, i + 1, 0, controls[i]);
        return grid;
    }
}