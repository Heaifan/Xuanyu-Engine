using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;

namespace XuanYu.Editor.UI;

internal sealed class EditorFoldPlaceholder(FoldingManager manager) : VisualLineElementGenerator
{
    public override int GetFirstInterestedOffset(int startOffset) =>
        manager.GetNextFoldedFoldingStart(startOffset);

    public override VisualLineElement ConstructElement(int offset)
    {
        var section = manager.GetFoldingsContaining(offset)
            .Where(x => x.IsFolded && x.EndOffset > offset)
            .OrderByDescending(x => x.EndOffset).FirstOrDefault();
        if (section is null) return null!;
        int end = section.EndOffset;
        while (true)
        {
            int next = manager.GetFoldingsContaining(end).Where(x => x.IsFolded)
                .Select(x => x.EndOffset).DefaultIfEmpty(end).Max();
            if (next <= end) break;
            end = next;
        }
        return new Placeholder(section, end - offset);
    }

    private sealed class Placeholder(FoldingSection section, int length)
        : FormattedTextElement(string.IsNullOrEmpty(section.Title) ? " … " : " " + section.Title + " ", length)
    {
        public override TextRun CreateTextRun(int startVisualColumn, ITextRunConstructionContext context)
        {
            TextRunProperties.SetForegroundBrush(EditorTheme.TextSub);
            base.CreateTextRun(startVisualColumn, context);
            return new RoundedRun(this, TextRunProperties);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            section.IsFolded = false;
            e.Handled = true;
        }
    }

    private sealed class RoundedRun(FormattedTextElement element, TextRunProperties properties)
        : FormattedTextRun(element, properties)
    {
        public override void Draw(DrawingContext drawingContext, Point origin)
        {
            var bounds = new Rect(origin.X, origin.Y + 1, Size.Width, Math.Max(0, Size.Height - 2));
            drawingContext.DrawRectangle(EditorTheme.Pressed, null, bounds, 4, 4);
            base.Draw(drawingContext, origin);
        }
    }
}
