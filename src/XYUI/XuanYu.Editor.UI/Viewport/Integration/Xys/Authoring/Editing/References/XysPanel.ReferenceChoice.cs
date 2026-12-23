using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private sealed record ReferenceChoice(string Name, string? Detail);

    private ComboBox ReferenceChoiceBox((string Id, string Label)[] entries, int selected, string? createLabel = null)
    {
        var duplicate = entries.GroupBy(e => e.Label, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var choices = entries.Select((e, i) => new ReferenceChoice(e.Label, duplicate.Contains(e.Label)
            ? ReferenceChoiceDetail(e.Id, i) : null)).ToList();
        if (createLabel is not null) choices.Add(new(createLabel, null));
        var choice = new ComboBox { ItemsSource = choices, SelectedIndex = selected,
            ItemTemplate = new FuncDataTemplate<ReferenceChoice>((item, _) => ReferenceChoiceRow(item)) };
        EditorSelectionStyles.ApplyCombo(choice);
        choice.MinWidth = 250;
        choice.Height = double.NaN;
        return choice;
    }

    private string ReferenceChoiceDetail(string id, int index)
    {
        if (HasIndependentAsset && _independentPaths.TryGetValue(id, out var path))
            return _browserCatalog is { } catalog ? Path.GetRelativePath(catalog.Root.Path, path) : path;
        return $"项目内选项 {index + 1}";
    }

    private static Control ReferenceChoiceRow(ReferenceChoice? item)
    {
        var row = new StackPanel { Spacing = 2 };
        if (item is null) return row;
        row.Children.Add(new TextBlock { Text = item.Name, TextWrapping = TextWrapping.Wrap });
        if (item.Detail is not null)
            row.Children.Add(new TextBlock { Text = item.Detail, FontSize = 11,
                Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap });
        return row;
    }
}