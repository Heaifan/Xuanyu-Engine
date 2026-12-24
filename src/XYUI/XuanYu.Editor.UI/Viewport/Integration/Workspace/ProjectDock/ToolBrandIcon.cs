using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class ToolBrandIcon(int index) : Control
{
    private static readonly Geometry Frame = Geometry.Parse("M60 4 L116 36.5 L104 43.6 L60 18 L16 43.6 L4 36.5 Z M4 46 L17 53.5 C30 69 31 84 17 99 L55 121 L55 131 L4 102 C19 84 19 65 4 46 Z M116 46 L103 53.5 C90 69 89 84 103 99 L65 121 L65 131 L116 102 C101 84 101 65 116 46 Z");
    private static readonly Geometry[] Marks = [
        Geometry.Parse("M37 49 C45 67 53 90 60 90 C67 90 75 67 83 49"),
        Geometry.Parse("M34 53L60 39 86 53 60 67Z M34 68L60 82 86 68 M34 83L60 97 86 83"),
        Geometry.Parse("M51 40H69V58H51Z M33 79H49V95H33Z M71 79H87V95H71Z M60 58V68H41V79 M60 68H79V79"),
        Geometry.Parse("M81 43 H39 L64 68 L39 93 H81"),
        Geometry.Parse("M44 40 H76 V53 H44 Z M60 53 V59 M60 59 L75 71 L60 83 L45 71 Z M60 83 V90 M44 90 H76 V103 H44 Z")];
    private static readonly IBrush[] Colors = [new SolidColorBrush(Color.Parse("#CE462C")),
        new SolidColorBrush(Color.Parse("#BA8B36")), new SolidColorBrush(Color.Parse("#258B66")),
        new SolidColorBrush(Color.Parse("#2868B2")), new SolidColorBrush(Color.Parse("#8260AC"))];

    internal static IBrush FolderColor(XuanYu.Editor.Xya.FolderSystem? system) => Colors[system switch
    {
        XuanYu.Editor.Xya.FolderSystem.Xyv => 0, XuanYu.Editor.Xya.FolderSystem.Xys => 2,
        XuanYu.Editor.Xya.FolderSystem.Xyl => 3, XuanYu.Editor.Xya.FolderSystem.Xyr => 4, _ => 1
    }];

    internal static Control Row(string name)
    {
        int i = name.StartsWith("XYV", StringComparison.Ordinal) ? 0 :
            name.StartsWith("XYA", StringComparison.Ordinal) ? 1 :
            name.StartsWith("XYL", StringComparison.Ordinal) ? 3 :
            name.StartsWith("XYR", StringComparison.Ordinal) ? 4 : 2;
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = {
            new ToolBrandIcon(i) { Width = 20, Height = 22, VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center } } };
    }

    internal static Control Toolbar(string name)
    {
        int i = name.StartsWith("XYV", StringComparison.Ordinal) ? 0 :
            name.StartsWith("XYA", StringComparison.Ordinal) ? 1 :
            name.StartsWith("XYL", StringComparison.Ordinal) ? 3 :
            name.StartsWith("XYR", StringComparison.Ordinal) ? 4 : 2;
        return new StackPanel { Orientation = Orientation.Vertical, Spacing = 1,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Children = {
                new ToolBrandIcon(i) { Width = 20, Height = 22, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = name, FontSize = EditorFontStyles.Body, TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            } };
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double s = Math.Min(Bounds.Width / 120, Bounds.Height / 136);
        if (s <= 0) return;
        using var transform = context.PushTransform(new Matrix(s, 0, 0, s,
            (Bounds.Width - 120*s)/2, (Bounds.Height - 136*s)/2));
        var brush = Colors[index];
        context.DrawGeometry(brush, null, Frame);
        context.DrawGeometry(null, new Pen(brush, index == 3 ? 5 : index == 0 ? 4.5 : 4,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), Marks[index]);
        if (index != 0) return;
        foreach (var point in new Point[] { new(37,49), new(83,49), new(60,90) })
            context.DrawRectangle(brush, null, new Rect(point.X-3.5,point.Y-3.5,7,7), 1, 1);
        context.DrawEllipse(Brushes.White, new Pen(brush,1.5), new Point(48.875,76.25),2.1,2.1);
        context.DrawEllipse(Brushes.White, new Pen(brush,1.5), new Point(71.125,76.25),2.1,2.1);
    }
}