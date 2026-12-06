using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceInspector
{
    private void AddGraphicDetails(ProjectFileNode node)
    {
        var resources = _wb.Project.Resources!;
        var library = resources.Graphics;
        if (node.Kind != ProjectResourceKind.Vector || !library.Contains(node.Path)) return;
        string folder = library.FolderOf(node.Path);
        var group = new RightPropertyGroup("图形资产");
        group.AddText("类别", VectorAssetLibrary.FolderKind(folder) switch
        {
            SymbolDocumentKind.Primitive => "单一符号",
            SymbolDocumentKind.Composite => "复合符号",
            _ => "未分类图形"
        });
        group.AddText("资源目录", VectorAssetLibrary.FolderLabel(folder));
        try
        {
            Guid? id = resources.ReadIdentity(node.Path);
            group.AddText("当前场景引用", id is Guid value ? (_wb.Scene.UsesManagedAsset(value) ? "存在" : "未发现") : "未登记");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { group.AddText("身份读取", error.Message); }
        if (!_wb.IsSimulating)
        {
            var open = new Button { Content = "打开 XYV 编辑", Margin = new Thickness(8, 3),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
            EditorControlStyles.ApplyButton(open);
            open.Click += (_, _) => _commands.OpenGraphicInTool(node);
            group.AddControl(open);
        }
        _body.Children.Add(group);
    }
}