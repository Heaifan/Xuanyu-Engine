using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorAssetChoices
{
    private sealed record Entry(string Name, string? Path, bool IsCommand)
    {
        public override string ToString() => Name;
    }

    public static ComboBox Create(IEnumerable<(string Name, string? Path)> assets, string? createLabel = null)
    {
        var items = assets.Select(a => new Entry(a.Name, a.Path, false));
        var entries = (createLabel is null ? items : items.Append(new Entry(createLabel, null, true))).ToArray();
        var combo = new ComboBox { ItemsSource = entries, SelectedIndex = entries.Length == 0 ? -1 : 0 };
        EditorSelectionStyles.ApplyCombo(combo);
        combo.ItemTemplate = new FuncDataTemplate<Entry>((entry, _) =>
        {
            var label = new TextBlock { Text = entry!.Name, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTip.SetTip(label, entry.Path);
            var detail = new TextBlock { Text = entry.Path, FontSize = 10,
                Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = false };
            var text = new StackPanel { Spacing = 2, Margin = new Thickness(0, 2), Children = { label, detail } };
            var icon = EditorIconGlyphs.Create(entry.IsCommand ? EditorIconPaths.Add : EditorIconPaths.File, 14, EditorTheme.TextSub, 1.3);
            var row = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 6, Children = { icon, text } };
            Grid.SetColumn(text, 1);
            ToolTip.SetTip(row, entry.Path ?? entry.Name);
            row.AttachedToVisualTree += (_, _) => detail.IsVisible = entry.Path is not null && row.FindAncestorOfType<ComboBoxItem>() is not null;
            return row;
        });
        void RefreshTip() => ToolTip.SetTip(combo, (combo.SelectedItem as Entry)?.Path);
        combo.SelectionChanged += (_, _) => RefreshTip();
        RefreshTip();
        return combo;
    }
}
