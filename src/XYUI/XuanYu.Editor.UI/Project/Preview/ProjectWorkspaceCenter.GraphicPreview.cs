using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control GraphicPreview(ProjectFileNode node, ProjectPreviewKind kind)
    {
        var panel = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 8, ClipToBounds = true };
        if (kind == ProjectPreviewKind.Vector)
        {
            var resources = _wb.Project.Resources!;
            string category = "普通 SVG";
            if (resources.Graphics.Contains(node.Path))
            {
                string relative = Path.GetRelativePath(Path.Combine(resources.Project.RootPath, "Graphics"), node.Path);
                category = relative.Split(Path.DirectorySeparatorChar)[0] switch
                { "Elements" => "元素库", "Composites" => "组合库", _ => "图形库" };
            }
            panel.Children.Add(PreviewStats(("资源格式", "SVG"), ("资源分类", category), ("预览方式", "矢量")));
            var visual = ReadVisual(node, 640);
            var section = PreviewSection("图形预览 · 适应窗口", visual is null ?
                PreviewNote("当前 SVG 无可绘制内容，或超过现有 1 MiB 图形预览上限。") :
                new Border { Child = visual, ClipToBounds = true });
            Grid.SetRow(section, 1); panel.Children.Add(section);
            AddGraphicSource(panel, node);
        }
        else
        {
            using var stream = File.OpenRead(node.Path);
            var bitmap = new Bitmap(stream); _images.Add(bitmap);
            string format = Path.GetExtension(node.Name).TrimStart('.').ToUpperInvariant();
            panel.Children.Add(PreviewStats(("格式", format), ("尺寸", $"{bitmap.PixelSize.Width} × {bitmap.PixelSize.Height}"),
                ("透明通道", format == "PNG" ? "未检测" : "不支持")));
            var canvas = new Grid { ClipToBounds = true };
            canvas.Children.Add(new ProjectPreviewChecker());
            canvas.Children.Add(new Image { Source = bitmap, Stretch = Stretch.Uniform, Margin = new Thickness(12) });
            var section = PreviewSection("图像预览 · 适应窗口", canvas);
            Grid.SetRow(section, 1); panel.Children.Add(section);
        }
        return panel;
    }

    private void AddGraphicSource(Grid panel, ProjectFileNode node)
    {
        panel.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        panel.RowDefinitions.Add(new RowDefinition(new GridLength(0)));
        var source = new ScrollViewer { Content = PreviewCode("SVG 源码 · 只读", ProjectPreviewData.ReadText(node.Path), xml: true),
            IsVisible = false };
        var toggle = new Button { Content = "展开 SVG 源码", HorizontalAlignment = HorizontalAlignment.Stretch };
        EditorControlStyles.ApplyButton(toggle);
        toggle.HorizontalAlignment = HorizontalAlignment.Stretch;
        toggle.Click += (_, _) =>
        {
            bool expanded = !source.IsVisible;
            panel.RowDefinitions[1].Height = new GridLength(2, GridUnitType.Star);
            panel.RowDefinitions[3].Height = expanded ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            source.IsVisible = expanded;
            toggle.Content = expanded ? "收起 SVG 源码" : "展开 SVG 源码";
        };
        Grid.SetRow(toggle, 2); panel.Children.Add(toggle);
        Grid.SetRow(source, 3); panel.Children.Add(source);
    }
}