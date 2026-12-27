using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceInspector
{
    private void AddFileTimes(ProjectFileNode node)
    {
        var group = new RightPropertyGroup("文件时间");
        try
        {
            var file = new FileInfo(node.Path);
            if (!file.Exists) { AddBody(Note("文件已不存在，请刷新。")); return; }
            group.AddText("创建", file.CreationTime.ToString("yyyy-MM-dd HH:mm:ss"));
            group.AddText("修改", file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
            AddBody(group);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { AddBody(Note(error.Message)); }
    }
}
