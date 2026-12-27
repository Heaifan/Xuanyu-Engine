using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Border _navigatorOverlay = null!;

    private Control BuildCanvasViewport()
    {
        var host = new Grid { ClipToBounds = true, Children = { _canvas } };
        var map = new XyvNavigator(_canvas) { Height = 92, Margin = new Thickness(EditorSpacing.Xs) };
        var header = new Grid { ColumnDefinitions = new("*,Auto,Auto"), Background = EditorTheme.PanelHeaderBg };
        Place(header, WorkspacePanelHeader.CreateLabel("导航窗"), 0);
        var fit = new Button { Content = "适合" }; StyleButton(fit);
        ToolTip.SetTip(fit, "适合当前画布");
        fit.Click += (_, _) => { if (_animationMode) _canvas.FitAnimationPage(); else _canvas.FitAll(); };
        var fold = new Button { Content = EditorIconGlyphs.Create(EditorIconPaths.Minus, 12, EditorTheme.TextSub) }; StyleButton(fold);
        EditorToolStyles.TrackGlyph(fold);
        ToolTip.SetTip(fold, "展开 / 收起导航窗");
        fold.Click += (_, _) => { map.IsVisible = !map.IsVisible; fold.Content = EditorIconGlyphs.Create(map.IsVisible ? EditorIconPaths.Minus : EditorIconPaths.Add, 12, EditorTheme.TextSub); };
        foreach (var button in new[] { fit, fold }) { button.Height = 22; button.Padding = new Thickness(EditorSpacing.Xs,0); }
        Place(header, fit, 0, 1); Place(header, fold, 0, 2);
        var panel = new StackPanel { Children = { header, map } };
        var overlay = _navigatorOverlay = new Border { Width = 158, Child = panel, Margin = new Thickness(EditorSpacing.Md),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius };
        host.Children.Add(overlay);
        host.SizeChanged += (_, _) => overlay.IsVisible = host.Bounds.Width >= 230 && host.Bounds.Height >= 160;
        return host;
    }
}