using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    private string ProjectSymbolPath(string path)
    {
        if (_projectAssets is not { } resources || _managedAssets.Contains(path)) return path;
        if (!Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("二维资产必须为 SVG 文件。", nameof(path));
        byte[] bytes = File.ReadAllBytes(path);
        if (XyvDocument.ReadReferences(XyvDocument.ReadAssetRoot(path)).Any())
            throw new InvalidOperationException("请先通过 XYA 导入外部组合及其引用的资产。");
        resources.EnsureGraphicsRoots();
        string folder = Path.Combine(_managedAssets.DirectoryPath, VectorAssetLibrary.Elements);
        string stem = Path.GetFileNameWithoutExtension(path);
        for (int i = 1; ; i++)
        {
            string target = Path.Combine(folder, stem + (i == 1 ? "" : $"-{i}") + ".svg");
            if (File.Exists(target))
            {
                if (File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes)) return target;
                continue;
            }
            using var content = new MemoryStream(bytes);
            resources.CreateVectorFile(target, content);
            return target;
        }
    }
}