namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void ApplyObjectCopy(Guid id, string source) => EditObjectMaterial(id, document =>
    {
        document.ApplySource(source);
        if (document.Objects.Count != 1 || document.Objects.Single().Id != id)
            throw new InvalidOperationException("实验对象副本必须保留唯一原对象 GUID。");
    });
}