using Avalonia;
using Avalonia.Media;
using AvaloniaEdit.Rendering;

namespace XuanYu.Editor.UI;

internal sealed class EditorIndentGuides : IBackgroundRenderer
{
    public KnownLayer Layer => KnownLayer.Background;

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (!textView.VisualLinesValid) return;
        var pen = new Pen(EditorTheme.Border, 0.6);
        foreach (var line in textView.VisualLines)
        {
            var documentLine = line.FirstDocumentLine;
            var text = textView.Document.GetText(documentLine.Offset, documentLine.Length);
            int spaces = 0;
            while (spaces < text.Length && text[spaces] == ' ') spaces++;
            if (spaces < 2) continue;
            var first = line.TextLines[0];
            var top = line.GetTextLineVisualYPosition(first, VisualYPosition.LineTop) - textView.VerticalOffset;
            var bottom = line.GetTextLineVisualYPosition(line.TextLines[^1], VisualYPosition.LineBottom) - textView.VerticalOffset;
            for (int offset = 0; offset < spaces; offset += 2)
            {
                var column = line.GetVisualColumn(offset);
                var x = line.GetTextLineVisualXPosition(first, column) - textView.HorizontalOffset;
                if (x < 0 || x > textView.Bounds.Width) continue;
                drawingContext.DrawLine(pen, new Point(x, top), new Point(x, bottom));
            }
        }
    }
}
