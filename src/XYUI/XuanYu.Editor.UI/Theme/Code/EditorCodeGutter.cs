using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed class EditorCodeGutter : Control
{
    private readonly TextBox _editor;
    private int[] _starts = [0];

    public EditorCodeGutter(TextBox editor)
    {
        _editor = editor;
        ClipToBounds = true;
        IsHitTestVisible = false;
        RefreshLines();
        editor.TextChanged += (_, _) => RefreshLines();
        editor.LayoutUpdated += (_, _) => InvalidateVisual();
        editor.AddHandler(ScrollViewer.ScrollChangedEvent, (_, _) => InvalidateVisual(),
            RoutingStrategies.Bubble, true);
        editor.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.FontSizeProperty) RefreshLines();
            else if (e.Property == TextBox.CaretIndexProperty) InvalidateVisual();
        };
    }

    private void RefreshLines()
    {
        string text = _editor.Text ?? "";
        var starts = new List<int> { 0 };
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            if (text[i] is '\r' or '\n') starts.Add(i + 1);
        }
        _starts = starts.ToArray();
        Width = EditorCodeStyles.GutterWidth(_starts.Length) * _editor.FontSize / EditorCodeStyles.FontSize;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(Bounds.Size));
        context.DrawLine(new Pen(EditorTheme.Border, 1), new Point(Bounds.Width - .5, 0),
            new Point(Bounds.Width - .5, Bounds.Height));
        var presenter = _editor.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault();
        if (presenter is null || presenter.TranslatePoint(new Point(0, 0), this) is not { } origin) return;
        int number = 0;
        double y = origin.Y;
        foreach (var line in presenter.TextLayout.TextLines)
        {
            int index = line.FirstTextSourceIndex;
            while (number < _starts.Length && _starts[number] < index) number++;
            if (number >= _starts.Length || y >= Bounds.Height) break;
            // 只绘制逻辑行首；文本自动折行仍属于原行。
            if (_starts[number] == index && y + line.Height > 0)
                DrawNumber(context, number, y, line.Height);
            y += line.Height;
        }
    }

    private void DrawNumber(DrawingContext context, int index, double y, double height)
    {
        bool current = _editor.CaretIndex >= _starts[index] &&
            (index + 1 == _starts.Length || _editor.CaretIndex < _starts[index + 1]);
        if (current) context.FillRectangle(EditorTheme.AccentSoft, new Rect(0, y, Bounds.Width - 1, height));
        var text = new FormattedText(EditorCodeStyles.Number(index + 1), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface(EditorCodeStyles.Font), EditorCodeStyles.NumberSize * _editor.FontSize / EditorCodeStyles.FontSize,
            current ? EditorTheme.TextMain : EditorTheme.TextSub);
        context.DrawText(text, new Point(Bounds.Width - 5 - text.Width, y + (height - text.Height) / 2));
    }
}