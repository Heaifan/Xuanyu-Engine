using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace XuanYu.Editor.UI;

internal sealed class XyvAvaloniaProbeWindow : Window
{
    private readonly TextBlock _report = new() { TextWrapping = TextWrapping.Wrap, Text = "本窗口通过正式 SVG 解释器和文档绘制。" };

    public XyvAvaloniaProbeWindow()
    {
        Title = "XYV · 正式 SVG 绘制回归验证";
        Width = 870; Height = 650;
        Background = EditorTheme.WindowBg;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var samples = new WrapPanel { ItemWidth = 258, ItemHeight = 150 };
        for (int i = 0; i < XyvAvaloniaProbeDrawing.Names.Length; i++)
        {
            var tile = new StackPanel { Margin = new Thickness(4), Spacing = 2 };
            tile.Children.Add(WorkspacePanelHeader.CreateLabel($"{i + 1:00} · {XyvAvaloniaProbeDrawing.Names[i]}"));
            tile.Children.Add(new Border { Background = Brushes.White, BorderBrush = EditorTheme.Border,
                BorderThickness = new Thickness(1), Child = new Sample(i) });
            samples.Children.Add(tile);
        }
        var export = new Button { Content = "导出 PNG 与耗时报告" };
        TopToolRow.StyleButton(export);
        export.Click += async (_, _) => await ExportAsync(export);
        var footer = new StackPanel { Spacing = 5, Margin = new Thickness(8), Children = { export, _report } };
        var root = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        root.Children.Add(new ScrollViewer { Content = samples });
        Content = root;
    }

    private async Task ExportAsync(Button button)
    {
        button.IsEnabled = false;
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = "选择 E 盘验证输出目录", AllowMultiple = false });
            if (folders.Count == 0) return;
            string folder = folders[0].TryGetLocalPath() ?? throw new IOException("需要本地文件夹。");
            string target = Path.Combine(folder, $"XYV-CAA-{DateTime.Now:yyyyMMdd-HHmmss-fff}");
            Directory.CreateDirectory(target);
            _report.Text = XyvAvaloniaProbeExport.Run(target);
        }
        catch (Exception error) { _report.Text = error.ToString(); }
        finally { button.IsEnabled = true; }
    }

    private sealed class Sample(int index) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(XyvAvaloniaProbeDrawing.Width, XyvAvaloniaProbeDrawing.Height);
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            using var clip = context.PushClip(new Rect(0, 0, XyvAvaloniaProbeDrawing.Width, XyvAvaloniaProbeDrawing.Height));
            try { XyvAvaloniaProbeDrawing.Draw(context, index); }
            catch (Exception error)
            {
                var message = new FormattedText(error.GetType().Name, System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(EditorFontStyles.Ui), 12, Brushes.IndianRed);
                context.DrawText(message, new Point(8, 8));
            }
        }
    }
}