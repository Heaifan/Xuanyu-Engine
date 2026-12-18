using System.Collections.ObjectModel;
using XuanYu.Runtime;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private void RegisterXyrXysFields(XyrWorkflowRegistry registry, Action<string>? reportError, bool required)
    {
        var components = new Dictionary<string, XysComponent>(StringComparer.Ordinal);
        var duplicates = new HashSet<string>(StringComparer.Ordinal);
        foreach (string path in EntityPackageFiles())
        {
            XysPackage package;
            try { package = ReadEntityPackage(path); }
            catch (Exception error) when (reportError is not null && ReferenceReadError(error))
            { reportError($"XYS 字段未注册：{path}：{error.Message}"); continue; }
            foreach (var pair in package.Components)
            {
                if (duplicates.Contains(pair.Key)) continue;
                if (components.TryAdd(pair.Key, pair.Value)) continue;
                components.Remove(pair.Key); duplicates.Add(pair.Key);
                reportError?.Invoke($"XYS 组件 ID 重复，不能绑定：{pair.Key}。请统一工程组件定义。");
            }
        }
        if (required || components.Count > 0)
            XyrXysFieldInstructions.Register(registry, new ReadOnlyDictionary<string, XysComponent>(components));
    }
}