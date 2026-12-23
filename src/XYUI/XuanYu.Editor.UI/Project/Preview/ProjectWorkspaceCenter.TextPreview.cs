using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control PreviewCode(string title, ProjectPreviewText source)
    {
        var editor = new TextBox { Text = source.Text, IsReadOnly = true, AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap };
        var code = EditorCodeStyles.Wrap(editor);
        editor.FontFamily = new FontFamily("Cascadia Mono, Consolas, DejaVu Sans Mono, Microsoft YaHei");
        ScrollViewer.SetHorizontalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        code.Height = Math.Clamp((source.Text.Count(c => c == '\n') + 1) * EditorCodeStyles.LineHeight + 12, 70, 360);
        var hint = Detail(source.Truncated ? "仅展示前 32768 个字符" : "只读 · 可选择复制");
        hint.VerticalAlignment = VerticalAlignment.Center;
        var toolbar = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(8, 4) };
        toolbar.Children.Add(hint);
        var copy = PreviewCopyButton("复制预览", source.Text);
        Grid.SetColumn(copy, 1); toolbar.Children.Add(copy);
        return PreviewSection(title, new StackPanel { Children = { toolbar, code } });
    }

    private Control TextPreview(ProjectFileNode node)
    {
        var source = ProjectPreviewData.ReadText(node.Path);
        string format = Path.GetExtension(node.Name).ToLowerInvariant() switch
        { ".md" => "Markdown", ".xml" => "XML", ".txt" => "TXT", _ => "文本" };
        return new StackPanel { Spacing = 12, Children = {
            PreviewStats(("格式", format), ("读取编码", source.EncodingName), ("预览状态", "只读")),
            PreviewCode("文件内容 · 只读", source), PreviewNote("展示原始文本，不执行文件内容；编码为读取器采用的编码。") } };
    }

    private static Control MetadataPreview(ProjectFileNode root, ProjectFileNode node, ProjectPreviewKind kind)
    {
        bool terrain = kind == ProjectPreviewKind.Terrain;
        string type = terrain ? "地形地图" : ProjectResourceTypes.Label(node.Kind);
        string ext = PreviewValue(Path.GetExtension(node.Name));
        var info = PreviewTable("*,3*", ["字段", "内容"], new string[][]
        {
            ["文件名称", node.Name], ["文件类型", type], ["文件格式", ext],
            ["项目位置", Path.GetRelativePath(root.Path, node.Path)], ["文件大小", $"{node.Bytes:N0} B"],
            ["修改时间", File.GetLastWriteTime(node.Path).ToString("yyyy-MM-dd HH:mm:ss")]
        });
        var panel = new StackPanel { Spacing = 12 };
        if (terrain) panel.Children.Add(PreviewStats(("资源格式", ext), ("文件大小", SizeText(node.Bytes)), ("预览状态", "信息摘要")));
        panel.Children.Add(PreviewSection(terrain ? "地图文件信息" : "文件信息", info));
        panel.Children.Add(PreviewSection(terrain ? "暂未接入地形画面预览" : "此格式尚未接入专业预览",
            PreviewNote(terrain ? "仅展示可靠文件信息，不加载地形网格或伪造高度图。" :
                "文件仍可由 XYA 管理、复制、移动和导出；不尝试将未知格式作为文本读取。")));
        if (terrain) panel.Children.Add(PreviewNote("通过地形工作域查看和编辑地形；XYA 负责管理文件。"));
        return panel;
    }
}