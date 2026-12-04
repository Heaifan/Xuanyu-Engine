namespace XuanYu.Editor.Xyv;

public readonly record struct XyvNavigatorMap(double Scale, XyvPoint Origin)
{
    public static XyvNavigatorMap Fit(XyvBounds area, double width, double height)
    {
        double w = area.Right - area.Left, h = area.Bottom - area.Top;
        double scale = Math.Min(width / w, height / h);
        return new(scale, new((width - w * scale) / 2 - area.Left * scale,
            (height - h * scale) / 2 - area.Top * scale));
    }
    public XyvPoint ToScreen(XyvPoint point) => new(point.X * Scale + Origin.X, point.Y * Scale + Origin.Y);
    public XyvPoint ToDocument(XyvPoint point) => new((point.X - Origin.X) / Scale, (point.Y - Origin.Y) / Scale);
}