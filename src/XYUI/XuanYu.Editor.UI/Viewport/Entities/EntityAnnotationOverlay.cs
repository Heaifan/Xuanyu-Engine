using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI;

internal sealed class EntityAnnotationOverlay : Control
{
    private static readonly IBrush LabelBackground = new SolidColorBrush(Color.FromArgb(180, 24, 32, 42));
    private static readonly Pen LinkShadow = new(new SolidColorBrush(Color.FromArgb(180, 24, 32, 42)), 2.5, DashStyle.Dash);
    private static readonly Pen LinkPen = new(Brushes.White, 1, DashStyle.Dash);
    private static readonly Typeface Font = new("Microsoft YaHei UI");
    private IReadOnlyList<EntityOverlayNode> _nodes = [];
    private uint _width, _height;
    private bool _names, _links;

    public EntityAnnotationOverlay() { IsHitTestVisible = false; ClipToBounds = true; }

    public void SetFrame(IReadOnlyList<EntityOverlayNode> nodes, uint width, uint height, bool names, bool links)
    {
        _nodes = nodes; _width = width; _height = height; _names = names; _links = links;
        IsVisible = names || links;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_width == 0 || _height == 0 || _nodes.Count == 0) return;
        double sx = Bounds.Width / _width, sy = Bounds.Height / _height;
        if (_links)
        {
            var byId = _nodes.ToDictionary(node => node.Id);
            foreach (var node in _nodes)
            {
                if (node.Parent is not Guid id || !byId.TryGetValue(id, out var parent)) continue;
                var from = new Point(node.Center.X * sx, node.Center.Y * sy);
                var to = new Point(parent.Center.X * sx, parent.Center.Y * sy);
                context.DrawLine(LinkShadow, from, to);
                context.DrawLine(LinkPen, from, to);
            }
        }
        if (!_names) return;
        foreach (var node in _nodes)
        {
            if (node.Name is not { } name) continue;
            var text = new FormattedText(name, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Font, 12, Brushes.White);
            double x = node.Center.X * sx - text.Width / 2;
            double y = node.LabelY * sy + 4;
            context.DrawRectangle(LabelBackground, null, new Rect(x - 3, y - 1, text.Width + 6, text.Height + 2));
            context.DrawText(text, new Point(x, y));
        }
    }
}