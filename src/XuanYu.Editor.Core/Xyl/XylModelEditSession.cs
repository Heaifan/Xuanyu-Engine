using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed class XylModelEditSession
{
    public XylEditDocument Document { get; private set; } = new();
    public Guid? AssetId { get; private set; }
    private string _baseline = XylModelJson.Serialize(XylCompiledModel.Compile(XylEditDocument.Blank()));
    public bool IsDirty => Document.Source != _baseline;

    public void New(XylModelDefinition definition)
    {
        var next = new XylEditDocument();
        next.Reset(definition);
        Document = next;
        AssetId = null;
        _baseline = XylModelJson.Serialize(XylCompiledModel.Compile(XylEditDocument.Blank()));
    }

    public void Open(ProjectResources resources, string path)
    {
        var (id, model) = resources.OpenXylModel(path);
        if (model is XylCompiledMathModel)
            throw new InvalidOperationException("统一数学模型的编辑界面尚未接入，当前仅支持资产加载和计算。");
        if (model is not XylCompiledModel basic)
            throw new InvalidOperationException("请选择基础模型资产。");
        var next = new XylEditDocument();
        next.Reset(basic.Definition);
        Document = next;
        AssetId = id;
        _baseline = Document.Source;
    }

    public string Save(ProjectResources resources, string? name = null)
    {
        if (AssetId is Guid id && name is null)
        {
            string path = resources.UpdateXylModel(id, Document.Model.Definition);
            _baseline = Document.Source;
            return path;
        }
        string created = resources.CreateXylModel(name ?? Document.Model.Definition.Name, Document.Model.Definition);
        AssetId = resources.ReadIdentity(created)!.Value;
        _baseline = Document.Source;
        return created;
    }
}