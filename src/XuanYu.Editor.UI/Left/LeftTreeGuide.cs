using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Left;

internal sealed class LeftTreeGuide : Control
{
    private const double Indent = EditorContainerStyles.TreeIndent;
    private static readonly Pen Line = new(EditorTheme.Border, 1);
    private readonly bool[] _continuations;
    private readonly int _depth;
    private readonly bool _isLast;

    public LeftTreeGuide(int depth, bool[] continuations, bool isLast,
        bool isLeaf = false)
    {
        _depth = depth;
        _continuations = continuations;
        _isLast = isLast;
        // 叶节点省下的箭头列宽补入引导线，保证图标每层只移动 5 DIP。
        Width = depth * Indent + 12 + (isLeaf ? 12 : 0);
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        IsHitTestVisible = false;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double height = Bounds.Height, middle = Math.Floor(height / 2) + 0.5;
        for (int i = 0; i < _continuations.Length; i++)
        {
            if (!_continuations[i]) continue;
            double x = i * Indent + 8.5;
            context.DrawLine(Line, new Point(x, 0), new Point(x, height));
        }
        if (_depth == 0) return;
        double elbow = (_depth - 1) * Indent + 8.5;
        context.DrawLine(Line, new Point(elbow, 0),
            new Point(elbow, _isLast ? middle : height));
        context.DrawLine(Line, new Point(elbow, middle), new Point(Bounds.Width, middle));
    }
}