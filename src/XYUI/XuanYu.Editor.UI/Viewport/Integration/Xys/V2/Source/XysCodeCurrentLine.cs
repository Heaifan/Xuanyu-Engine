using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed class XysCodeCurrentLine : Control
{
    private readonly TextBox _editor;
    public XysCodeCurrentLine(TextBox editor)
    {
        _editor = editor; IsHitTestVisible = false; ClipToBounds = true;
        editor.TextChanged += (_, _) => InvalidateVisual();
        editor.LayoutUpdated += (_, _) => InvalidateVisual();
        editor.AddHandler(ScrollViewer.ScrollChangedEvent, (_, _) => InvalidateVisual(), RoutingStrategies.Bubble, true);
        editor.PropertyChanged += (_, e) =>
        { if (e.Property == TextBox.CaretIndexProperty) InvalidateVisual(); };
    }
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var presenter = _editor.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault();
        if (presenter is null || presenter.TranslatePoint(new Point(0,0), this) is not { } origin) return;
        var lines = presenter.TextLayout.TextLines.ToArray(); double y = origin.Y;
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            int next = i + 1 < lines.Length ? lines[i+1].FirstTextSourceIndex : int.MaxValue;
            if (_editor.CaretIndex >= line.FirstTextSourceIndex && _editor.CaretIndex < next)
            {
                if (y + line.Height > 0 && y < Bounds.Height)
                    context.FillRectangle(EditorTheme.AccentSoft, new Rect(0,y,Math.Max(0,Bounds.Width - EditorContainerStyles.ScrollBarSize),line.Height));
                return;
            }
            y += line.Height;
        }
    }
}