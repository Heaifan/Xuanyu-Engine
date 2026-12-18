using System.Xml.Linq;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string ImportGraphicFile(string source, string? selectedDirectory = null)
    {
        string file = Path.GetFullPath(source);
        if (!Path.GetExtension(file).Equals(".svg", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择 SVG 文件。", nameof(source));
        if (Graphics.Contains(file)) { Register(file); return file; }
        var root = XyvDocument.ReadAssetRoot(file);
        if (root.Name != XName.Get("svg", "http://www.w3.org/2000/svg"))
            throw new InvalidDataException("文件不是 SVG 文档。");
        if (XyvDocument.ReadReferences(root).Length != 0 || (string?)root.Attribute("data-xya-symbol") == "composite")
            throw new InvalidOperationException("外部引用组合需要连同依赖资源导入，请使用追加旧库。");
        EnsureGraphicsRoots();
        string elements = Path.Combine(Graphics.DirectoryPath, VectorAssetLibrary.Elements);
        string parent = selectedDirectory is not null && Inside(elements, selectedDirectory) ? selectedDirectory : elements;
        string target = Destination(parent, Path.GetFileName(file));
        if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(File.ReadAllBytes(file)))
        { Register(target); return target; }
        return ImportFile(file, parent);
    }

    public string ImportLooseJson(string source, string directory)
    {
        string file = Path.GetFullPath(source);
        if (Inside(Project.RootPath, file)) { Register(file); return file; }
        return ImportFile(file, directory);
    }
}