using System.Xml.Linq;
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
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Breadcrumb(root, node));
        panel.Children.Add(Heading(node.Name, 21));
        panel.Children.Add(Detail($"{Path.GetRelativePath(root.Path, node.Path)} · {SizeText(node.Bytes)}"));
        panel.Children.Add(Thumbnail(node, 320, 200));
        string extension = Path.GetExtension(node.Path).ToLowerInvariant();
        if (extension is ".svg" or ".json" or ".xyproject" or ".txt" or ".md" or ".xml" or ".xyscene" or ".asset-id")
        {
            try
            {
                using var reader = File.OpenText(node.Path);
                char[] buffer = new char[32769];
                int count = reader.ReadBlock(buffer, 0, buffer.Length);
                string text = new(buffer, 0, Math.Min(count, 32768));
                panel.Children.Add(new TextBox { Text = text, IsReadOnly = true, AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap, MinHeight = 140, MaxHeight = 360, FontFamily = new FontFamily("Microsoft YaHei UI") });
                if (count > 32768) panel.Children.Add(Detail("仅预览前 32768 个字符。"));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            { panel.Children.Add(Detail($"无法读取文件：{error.Message}")); }
        }
        else if (extension is not (".png" or ".jpg" or ".jpeg")) panel.Children.Add(Detail("此文件类型尚无专业预览。"));
        return panel;
    }

    private Control Thumbnail(ProjectFileNode node, int width, int height)
    {
        Control? visual = null;
        if (!node.IsDirectory)
        {
            try { visual = ReadVisual(node, width); }
            catch (Exception error)
            { _wb.Log.Write($"[XYA/预览] {node.Name}：{error.Message}"); }
        }
        visual ??= LeftSvgIcon.Create(node.IsDirectory ? "Nodes/folder" : LeftSvgIcon.ForFileName(node.Name), 32);
        return new Border { Width = width, Height = height, Background = EditorTheme.PanelHeaderBg,
            CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(4), Child = visual };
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
        if (extension == ".svg" && node.Bytes <= 1048576)
        {
            var root = XElement.Load(node.Path);
            // 引用解析仍由 XYV 负责；含引用的 SVG 不显示可能不完整的几何。
            if (root.DescendantsAndSelf().Any(element => element.Name.LocalName == "use" ||
                element.Attributes().Any(attribute => attribute.Name.LocalName.Contains("ref", StringComparison.OrdinalIgnoreCase)))) return null;
            if (XyvNativeScene.Compile(root) is XyvNativeScene scene && scene.HasDrawable)
                return new XyvThumbnail(scene);
        }
        return null;
    }
}