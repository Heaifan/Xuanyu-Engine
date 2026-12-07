using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public void ValidateXylCompositeDraft(XylCompositeDefinition definition, Guid? id = null) =>
        new XylAssetLoader(this).ValidateDraft(definition, id);

    public XylCompiledCompositeModel CompileXylComposite(XylCompositeDefinition definition, Guid? id = null) =>
        new XylAssetLoader(this).CompileComposite(definition, id);
}