using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private ComboBox ReferenceChoiceBox((string Id, string Label)[] entries, int selected, string? createLabel = null)
    {
        var duplicate = entries.GroupBy(e => e.Label, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var choices = entries.Select((e, i) => (Name: e.Label, Path: duplicate.Contains(e.Label)
            ? ReferenceChoiceDetail(e.Id, i) : null)).ToList();
        if (createLabel is not null) choices.Add((createLabel, null));
        var choice = EditorAssetChoices.Create(choices);
        choice.SelectedIndex = selected;
        return choice;
    }

    private string ReferenceChoiceDetail(string id, int index)
    {
        if (HasIndependentAsset && _independentPaths.TryGetValue(id, out var path))
            return _browserCatalog is { } catalog ? Path.GetRelativePath(catalog.Root.Path, path) : path;
        return $"项目内选项 {index + 1}";
    }

}
