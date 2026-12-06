using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class ProjectPreviewChecker : Control
{
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var rect = new Rect(Bounds.Size);
        using var clip = context.PushClip(rect);
        context.FillRectangle(EditorTheme.PanelBg, rect);
        const int cell = 16;
        for (int y = 0; y * cell < rect.Height; y++)
            for (int x = 0; x * cell < rect.Width; x++)
                if ((x + y) % 2 == 0)
                    context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(x * cell, y * cell, cell, cell));
    }
}