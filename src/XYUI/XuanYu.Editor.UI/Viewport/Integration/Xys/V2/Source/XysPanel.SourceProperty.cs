using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control SourcePropertyRow(string key, Control row)
    {
        var border = new Border { Child = row, Tag = "source.property/" + key,
            Background = key == _sourcePropertyKey ? EditorTheme.AccentSoft : Brushes.Transparent };
        void Locate()
        {
            if (_draft || _sourceIndex is not { } index) return;
            string[]? owner = HasIndependentAsset ? ["definition"] : index.Item(["properties"], _resource);
            if (owner is null) return;
            _sourcePropertyKey = key; PaintSourceProperty();
            if (index.Find([..owner, key]) is { } range) RevealSourceRange(range);
        }
        border.AddHandler(InputElement.PointerPressedEvent, (_, _) => Locate(), RoutingStrategies.Tunnel);
        border.AddHandler(InputElement.GotFocusEvent, (_, _) => Locate(), RoutingStrategies.Bubble);
        return border;
    }
    private void PaintSourceProperty(bool scroll = false)
    {
        if (_section != "properties") return;
        foreach (var row in _rows.GetVisualDescendants().OfType<Border>().Where(b => b.Tag is string tag && tag.StartsWith("source.property/", StringComparison.Ordinal)))
        {
            bool selected = Equals(row.Tag, "source.property/" + _sourcePropertyKey);
            row.Background = selected ? EditorTheme.AccentSoft : Brushes.Transparent;
            if (selected && scroll) Dispatcher.UIThread.Post(() => row.BringIntoView(), DispatcherPriority.Loaded);
        }
    }
}