using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private static string LegacyGraphicsRoot => VectorAssetLibrary.ForProject(Environment.CurrentDirectory).DirectoryPath;

    private Task AppendStarterAsync()
    {
        var resources = RequireResources();
        ShowPrompt("追加初始化资源", "补齐默认场景、平面地形，并复制现有引擎图形库（包括自制符号）。\n已存在文件不覆盖；原图形库不修改；已存在 GUID 不重复导入。", null, "追加", () =>
            ApplyFileOperation(resources, () =>
            {
                int count = resources.AppendStarterResources(Directory.Exists(LegacyGraphicsRoot) ? LegacyGraphicsRoot : null);
                _wb.Log.Write($"[XYA/初始化] 追加图形 {count} 项；原库：{LegacyGraphicsRoot}");
                return null;
            }));
        return Task.CompletedTask;
    }
}