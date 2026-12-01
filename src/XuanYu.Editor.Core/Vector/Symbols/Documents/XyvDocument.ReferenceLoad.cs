using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private sealed class ReferenceLoad(VectorAssetLibrary library, HashSet<Guid> active)
    {
        private readonly Dictionary<Guid,(string Path,XElement Root)> _resolved = [];
        public (string Path,XElement Root) Read(Guid id)
        {
            if (!active.Add(id)) throw new InvalidOperationException($"复合符号存在循环引用：{id}");
            try
            {
                if (_resolved.TryGetValue(id,out var cached)) return cached;
                string path = library.Find(id) ?? throw new InvalidDataException($"引用资产不存在：{id}");
                var root = library.ReadSource(id,path);
                if (root.Name != Ns+"svg") throw new InvalidDataException("引用部件必须是 SVG。");
                ResolveReferences(root,this);
                return _resolved[id] = (path,root);
            }
            finally { active.Remove(id); }
        }
    }
}