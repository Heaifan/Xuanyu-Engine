using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private sealed class XylAssetLoader(ProjectResources resources)
    {
        public ProjectReferenceReport Report { get; } = resources.InspectReferences();
        private readonly Dictionary<Guid, IXylExecutableModel> _loaded = [];
        private readonly HashSet<Guid> _active = [];

        public IXylExecutableModel? Load(Guid id)
        {
            if (_loaded.TryGetValue(id, out var model)) return model;
            string? path = Report.Find(id);
            if (path is null) return null;
            path = resources.ResourcePath(path);
            Enter(id);
            try
            {
                model = ReadModel(path);
                _loaded.Add(id, model);
                return model;
            }
            finally { _active.Remove(id); }
        }

        public XylCompiledCompositeModel CompileComposite(XylCompositeDefinition definition, Guid? id = null)
        {
            if (id is not Guid root) return XylCompiledCompositeModel.Compile(definition, Load);
            Enter(root);
            try { return XylCompiledCompositeModel.Compile(definition, Load); }
            finally { _active.Remove(root); }
        }

        public XylCompiledMathModel CompileMath(XylMathModelDefinition definition, Guid? id = null)
        {
            if (id is not Guid root) return XylCompiledMathModel.Compile(definition, Load);
            Enter(root);
            try { return XylCompiledMathModel.Compile(definition, Load); }
            finally { _active.Remove(root); }
        }

        public void ValidateDraft(XylCompositeDefinition definition, Guid? id)
        {
            if (id is not Guid root) { XylCompiledCompositeModel.ValidateDraft(definition, Load); return; }
            Enter(root);
            try { XylCompiledCompositeModel.ValidateDraft(definition, Load); }
            finally { _active.Remove(root); }
        }

        private IXylExecutableModel ReadModel(string path)
        {
            var kind = ProjectResourceTypes.Classify(Path.GetFileName(path), false);
            return kind switch
            {
                ProjectResourceKind.XylModel => ReadMathOrLegacy(File.ReadAllText(path)),
                ProjectResourceKind.XylCompositeModel => XylCompositeJson.Deserialize(File.ReadAllText(path), Load),
                _ => throw new XylModelException($"引用目标不是 XYL 模型：{path}")
            };
        }

        private IXylExecutableModel ReadMathOrLegacy(string source)
        {
            var definition = XylMathModelJson.ReadIfUnified(source);
            return definition is null ? XylModelJson.Deserialize(source) : XylCompiledMathModel.Compile(definition, Load);
        }

        private void Enter(Guid id)
        {
            if (!_active.Add(id)) throw new XylModelException($"模型资产循环引用：{id:D}");
        }
    }
}