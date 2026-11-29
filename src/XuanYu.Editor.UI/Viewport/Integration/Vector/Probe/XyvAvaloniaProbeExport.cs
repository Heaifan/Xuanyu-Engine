using System.Diagnostics;
using Avalonia;
using Avalonia.Media.Imaging;

namespace XuanYu.Editor.UI;

internal static class XyvAvaloniaProbeExport
{
    public static string Run(string folder)
    {
        List<string> report = [$"Avalonia: {typeof(RenderTargetBitmap).Assembly.GetName().Version}",
            $"OS: {Environment.OSVersion}; .NET: {Environment.Version}",
            "计时范围：解析 SVG、创建位图、绘制、结束绘制；不含 PNG 编码。预热一次，随后五次。"];
        try { XyvAvaloniaProbeDrawing.VerifyDocument(); report.Add("正式 SVG 文档交互：PASS"); }
        catch (Exception error) { report.Add($"正式 SVG 文档交互：FAIL {error}"); }
        int ok = 0, failed = 0;
        foreach (int scale in new[] { 1, 2, 4 })
            for (int i = 0; i < XyvAvaloniaProbeDrawing.Names.Length; i++)
            {
                string name = $"{i + 1:00}-{scale}x";
                try { report.Add(Measure(folder, name, i, scale)); ok++; }
                catch (Exception error) { report.Add($"{name} FAIL {error}"); failed++; }
            }
        report.Add($"导出：{ok} 成功，{failed} 失败；像素正确性需另行核验。");
        File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
        return $"{folder}\n{report[^1]}";
    }

    private static string Measure(string folder, string name, int index, int scale)
    {
        using (var warm = Render(index, scale)) { }
        double[] times = new double[5];
        for (int i = 0; i < times.Length; i++)
        {
            var watch = Stopwatch.StartNew();
            using var bitmap = Render(index, scale);
            watch.Stop(); times[i] = watch.Elapsed.TotalMilliseconds;
            if (i == times.Length - 1) bitmap.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
        }
        return $"{name} OK {times.Min():F2}/{times.Average():F2}/{times.Max():F2} ms (min/avg/max)";
    }

    private static RenderTargetBitmap Render(int index, int scale)
    {
        var bitmap = new RenderTargetBitmap(new PixelSize(XyvAvaloniaProbeDrawing.Width * scale,
            XyvAvaloniaProbeDrawing.Height * scale), new Vector(96, 96));
        try
        {
            using var context = bitmap.CreateDrawingContext();
            using var transform = context.PushTransform(new Matrix(scale, 0, 0, scale, 0, 0));
            XyvAvaloniaProbeDrawing.Draw(context, index);
            return bitmap;
        }
        catch { bitmap.Dispose(); throw; }
    }
}