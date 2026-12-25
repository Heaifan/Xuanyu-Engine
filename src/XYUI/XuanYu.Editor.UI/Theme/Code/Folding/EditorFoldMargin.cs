using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;

namespace XuanYu.Editor.UI;

internal sealed class EditorFoldMargin(FoldingManager manager) : AbstractMargin
{
    protected override Size MeasureOverride(Size availableSize) => new(18, 0);

    private IEnumerable<(FoldingSection Section, double Y)> Markers()
    {
        if (TextView is null || !TextView.VisualLinesValid) yield break;
        foreach (var line in TextView.VisualLines)
        {
            var section = manager.GetNextFolding(line.FirstDocumentLine.Offset);
            if (section is null || section.StartOffset > line.LastDocumentLine.EndOffset) continue;
            var column = line.GetVisualColumn(section.StartOffset - line.FirstDocumentLine.Offset);
            var y = line.GetTextLineVisualYPosition(line.GetTextLine(column), VisualYPosition.TextMiddle);
            yield return (section, y - TextView.VerticalOffset);
        }
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var pen = new Pen(EditorTheme.TextSub, 1.4);
        foreach (var (section, y) in Markers())
        {
            var x = Bounds.Width / 2;
            var a = section.IsFolded ? new Point(x - 2, y - 4) : new Point(x - 4, y - 2);
            var b = section.IsFolded ? new Point(x + 2, y) : new Point(x, y + 2);
            var c = section.IsFolded ? new Point(x - 2, y + 4) : new Point(x + 4, y - 2);
            context.DrawLine(pen, a, b);
            context.DrawLine(pen, b, c);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var y = e.GetPosition(this).Y;
        foreach (var (section, center) in Markers())
        {
            if (Math.Abs(y - center) > 7) continue;
            section.IsFolded = !section.IsFolded;
            e.Handled = true;
            InvalidateVisual();
            break;
        }
    }
}
