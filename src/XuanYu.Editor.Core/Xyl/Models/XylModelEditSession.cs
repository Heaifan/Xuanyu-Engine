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
        if (model is not XylCompiledModel basic)
            throw new InvalidOperationException("请选择旧版基础模型资产。");
        Open(id, basic);
    }

    public void Open(Guid id, XylCompiledModel basic)
    {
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