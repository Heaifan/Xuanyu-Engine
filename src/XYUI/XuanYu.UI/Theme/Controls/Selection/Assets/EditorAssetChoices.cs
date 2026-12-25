using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorAssetChoices
{
    private sealed record Entry(string Name, string? Path)
    {
        public override string ToString() => Name;
    }

    public static ComboBox Create(IEnumerable<(string Name, string? Path)> assets)
    {
        var entries = assets.Select(a => new Entry(a.Name, a.Path)).ToArray();
        var combo = new ComboBox { ItemsSource = entries, SelectedIndex = entries.Length == 0 ? -1 : 0 };
        EditorSelectionStyles.ApplyCombo(combo);
        combo.ItemTemplate = new FuncDataTemplate<Entry>((entry, _) =>
        {
            var label = new TextBlock { Text = entry!.Name, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTip.SetTip(label, entry.Path);
            var detail = new TextBlock { Text = entry.Path, FontSize = 10,
                Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = false };
            var text = new StackPanel { Spacing = 2, Margin = new Thickness(0, 2), Children = { label, detail } };
            var icon = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M2 1 H10 L14 5 V15 H2 Z M10 1 V5 H14 M5 8 H11 M5 11 H11"),
                Width = 14, Height = 14, Stroke = EditorTheme.TextSub, StrokeThickness = 1.3,
                StrokeLineCap = PenLineCap.Round, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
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
