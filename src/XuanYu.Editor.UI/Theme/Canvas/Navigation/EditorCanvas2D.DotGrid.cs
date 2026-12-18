using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorCanvas2D
{
    private const double DotGridStep = 16;
    private static readonly IBrush DotGridBrush = new SolidColorBrush(Color.Parse("#D1D8E2"));
    private void DrawDotGrid(DrawingContext context, Rect plot)
    {
        double step = DotGridStep * _camera.Scale;
        while (step < 12) step *= 2;
        var origin = ToScreen(new Point(0, 0));
        double x = origin.X - Math.Floor(origin.X / step) * step;
        double y = origin.Y - Math.Floor(origin.Y / step) * step;
        for (double py = y; py < plot.Height; py += step)
            for (double px = x; px < plot.Width; px += step)
                context.DrawEllipse(DotGridBrush, null, new Rect(px - 0.65, py - 0.65, 1.3, 1.3));
    }

    // Panel.Render 已密封；将网格绘制放在节点层下方的普通 Control。
    private sealed class GridDrawing(EditorCanvas2D owner) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
            var plot = new Rect(Bounds.Size);
            using (context.PushClip(plot))
            {
                if (owner.DotGrid) owner.DrawDotGrid(context, plot);
                else EditorCanvasGrid.Draw(context, plot, owner._camera);
            }
        }
    }
}