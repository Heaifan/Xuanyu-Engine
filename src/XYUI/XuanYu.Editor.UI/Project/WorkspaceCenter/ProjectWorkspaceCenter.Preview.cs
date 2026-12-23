using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control FileView(ProjectFileNode root, ProjectFileNode node)
    {
        var panel = new StackPanel { Spacing = 12 };
        var kind = ProjectPreviewData.Kind(node);
        var subtitle = Detail("");
        string type = kind == ProjectPreviewKind.Terrain ? "地形地图" : ProjectResourceTypes.Label(node.Kind);
        panel.Children.Add(Breadcrumb(root, node));
        panel.Children.Add(PreviewHeader(node, subtitle));
        Control body;
        try
        {
            body = node.Kind == ProjectResourceKind.XyrWorkflow ? PreviewCode("机制 JSON 源码", ProjectPreviewData.ReadText(node.Path)) :
                node.Kind == ProjectResourceKind.XylCompositeModel ? XylCompositePreview(node) :
                node.Kind == ProjectResourceKind.XylModel ? XylModelPreview(node) : kind switch
            {
                ProjectPreviewKind.Object => XylObjectPreview(node),
                ProjectPreviewKind.Json or ProjectPreviewKind.Scene or ProjectPreviewKind.Manifest => StructuredPreview(node, kind, ref type),
                ProjectPreviewKind.Vector or ProjectPreviewKind.Image => GraphicPreview(node, kind),
                ProjectPreviewKind.Text => TextPreview(node),
                _ => MetadataPreview(root, node, kind)
            };
        }
        catch (Exception error)
        {
            _wb.Log.Write($"[XYA/预览] {node.Name}：{error.Message}");
            body = PreviewSection("预览失败", Detail(error.Message));
        }
        subtitle.Text = $"{type} · {SizeText(node.Bytes)} · 只读预览";
        if (kind is ProjectPreviewKind.Vector or ProjectPreviewKind.Image)
        {
            var layout = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 12, ClipToBounds = true };
            layout.Children.Add(panel);
            Grid.SetRow(body, 1); layout.Children.Add(body);
            return layout;
        }
        panel.Children.Add(body);
        return panel;
    }

    private Control Thumbnail(ProjectFileNode node, int width, int height)
    {
        Control? visual = null;
        string? failure = null;
        if (!node.IsDirectory)
        {
            try { visual = ReadVisual(node, width); }
            catch (Exception error)
            {
                failure = error.Message;
                _wb.Log.Write($"[XYA/预览] {node.Name}：{failure}");
            }
        }
        visual ??= node.IsDirectory ? LeftSvgIcon.CreateBoundFolder(_wb.Project.Resources!.ResolveFolderBinding(node.Path), 32) : LeftSvgIcon.Create(LeftSvgIcon.ForFileName(node.Name), 32);
        var border = new Border { Width = width, Height = height, Background = EditorTheme.PanelHeaderBg,
            CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(4), Child = visual };
        if (failure is not null) ToolTip.SetTip(border, $"{node.Name}：{failure}");
        return border;
    }

    private Control? ReadVisual(ProjectFileNode node, int width)
    {
        string extension = Path.GetExtension(node.Path).ToLowerInvariant();
        if (extension is ".png" or ".jpg" or ".jpeg")
        {
            using var stream = File.OpenRead(node.Path);
            var bitmap = Bitmap.DecodeToWidth(stream, width);
            _images.Add(bitmap);
            return new Image { Source = bitmap, Stretch = Stretch.Uniform };
        }
        if (extension == ".svg" && node.Bytes <= 1048576 && _wb.Project.Resources is { } resources)
        {
            var root = resources.ReadVectorPreview(node.Path);
            if (XyvNativeScene.Compile(root) is XyvNativeScene scene && scene.HasDrawable)
                return new XyvThumbnail(scene);
        }
        return null;
    }
}