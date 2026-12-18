namespace XuanYu.Editor.Xyv;

public readonly record struct XyvPoint(double X, double Y);

public sealed class XyvCamera2D
{
    private double _width, _height;
    public XyvPoint Center { get; private set; }
    public double Scale { get; private set; } = 1;

    public void Resize(double width, double height) => (_width, _height) = (width, height);

    public XyvPoint ToScreen(XyvPoint p) => new(
        (p.X - Center.X) * Scale + _width / 2,
        (p.Y - Center.Y) * Scale + _height / 2);

    public XyvPoint ToDocument(XyvPoint p) => new(
        (p.X - _width / 2) / Scale + Center.X,
        (p.Y - _height / 2) / Scale + Center.Y);

    public void Pan(double dx, double dy) => Center = new(Center.X - dx / Scale, Center.Y - dy / Scale);

    public void ZoomAt(XyvPoint screen, double factor)
    {
        var anchor = ToDocument(screen);
        Scale = Math.Clamp(Scale * factor, 0.000001, 1000000);
        var moved = ToDocument(screen);
        Center = new(Center.X + anchor.X - moved.X, Center.Y + anchor.Y - moved.Y);
    }

    public void ResetScale() => ZoomAt(new(_width / 2, _height / 2), 1 / Scale);

    public void Fit(double x, double y, double width, double height)
    {
        Center = new(x + width / 2, y + height / 2);
        Scale = Math.Clamp(Math.Min(Math.Max(1, _width - 48) / width,
            Math.Max(1, _height - 48) / height), 0.000001, 1000000);
    }

    public void Constrain(XyvBounds bounds, double minimumScale)
    {
        Scale = Math.Max(Scale, minimumScale);
        Center = new(Math.Clamp(Center.X, bounds.Left, bounds.Right),
            Math.Clamp(Center.Y, bounds.Top, bounds.Bottom));
    }

    public double MajorGridStep
    {
        get
        {
            double power = Math.Pow(10, Math.Floor(Math.Log10(60 / Scale)));
            double step = 60 / Scale / power;
            return power * (step <= 1 ? 1 : step <= 2 ? 2 : step <= 5 ? 5 : 10);
        }
    }
}