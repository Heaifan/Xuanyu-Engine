using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private Task RenameResourceAsync(ProjectFileNode? target)
    {
        RequireFileManager(); var resources = RequireResources(); var node = OperationNodes(target).Single();
        string extension = node.IsDirectory ? "" : Path.GetExtension(node.Name);
        string stem = node.IsDirectory ? node.Name : Path.GetFileNameWithoutExtension(node.Name);
        var name = new TextBox { Text = stem };
        Control input = name;
        if (extension.Length > 0)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
            var suffix = new TextBlock { Text = extension, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(suffix, 1);
            row.Children.Add(name); row.Children.Add(suffix);
            input = row;
        }
        ShowPrompt("重命名", node.IsDirectory ? "修改目录名称。" : "修改文件名称，保留原扩展名及资源 GUID。", input, "确定", () =>
        {
            RequireFileManager();
            ApplyFileOperation(resources, () =>
            {
                string value = (name.Text ?? "").Trim();
                if (value.Length == 0) throw new ArgumentException("请输入资源名称。");
                string next = value + extension;
                return next == node.Name ? node.Path : resources.Rename(node.Path, next);
            });
        });
        return Task.CompletedTask;
    }
}